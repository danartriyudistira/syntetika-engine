//! openVJ: an open-source, layer-based VJ mixer.

mod app;
mod browser;
#[cfg(windows)]
mod dialog_watch;
#[cfg(not(windows))]
mod dialog_watch {
    pub struct Watcher;
    impl Watcher {
        pub fn start() -> Self {
            Self
        }
    }
}
mod discover;
mod finder_drop;
mod history;
mod hotkey;
mod html_shader;
mod identity;
mod library;
mod link;
mod mapping;
mod media_browser;
mod midi;
mod milk_pack;
mod nota_bridge;
mod nota_tap;
mod player;
mod prefs;
mod project;
mod shadertoy_import;
mod share_out;
#[cfg(all(target_os = "windows", feature = "spout"))]
mod spout_out;
mod synth_controls;
mod syphon_out;
mod viz;

use std::cell::{Cell, RefCell};
use std::path::PathBuf;
use std::rc::Rc;
use std::time::Duration;

use anyhow::{Context, Result};
use openvj_core::Composition;
use openvj_render::{Engine, wgpu};
use slint::winit_030::{
    EventResult, WinitWindowAccessor,
    winit::event::{ElementState, WindowEvent},
    winit::keyboard::{Key, NamedKey},
};
use slint::{ComponentHandle, LogicalSize, PhysicalPosition, PhysicalSize, Timer, TimerMode};

use app::{App, recommended_performance_mode};

slint::include_modules!();

/// The output window's windowed frame: content size and position, in physical pixels.
type OutputGeometry = (u32, u32, i32, i32);

/// The output window's frame while it is a normal window (not fullscreen or maximized).
fn output_geometry(out: &OutputWindow) -> Option<OutputGeometry> {
    let size = out.window().size();
    if size.width == 0 || size.height == 0 {
        return None;
    }
    let position = out.window().position();
    Some((size.width, size.height, position.x, position.y))
}

/// Winit resets the window level while toggling native fullscreen; `always-on-top` must be
/// put back explicitly or the output would fall behind other apps after Esc.
fn keep_output_on_top(out: &OutputWindow) {
    let _ = out
        .window()
        .with_winit_window(|w| w.set_window_level(slint::winit_030::winit::window::WindowLevel::AlwaysOnTop));
}

/// Exiting macOS native fullscreen animates for a moment; setting the frame too early is
/// ignored. Restore the windowed output after the transition, and keep maximize→fullscreen
/// suppressed until then so the restored (possibly still zoomed) frame cannot bounce back.
fn restore_output_geometry(
    out: slint::Weak<OutputWindow>,
    geometry: Option<OutputGeometry>,
    restoring: Rc<Cell<bool>>,
) {
    Timer::single_shot(Duration::from_millis(800), move || {
        let Some(out) = out.upgrade() else { return };
        if out.window().is_fullscreen() {
            restoring.set(false); // the user went fullscreen again
            return;
        }
        out.window().set_maximized(false);
        match geometry {
            Some((width, height, x, y)) => {
                out.window().set_size(PhysicalSize::new(width, height));
                out.window().set_position(PhysicalPosition::new(x, y));
            }
            // Never seen windowed (maximized right after opening): use the 480p design size.
            None => out.window().set_size(LogicalSize::new(854.0, 480.0)),
        }
        keep_output_on_top(&out);
        let restoring = Rc::clone(&restoring);
        Timer::single_shot(Duration::from_millis(300), move || restoring.set(false));
    });
}

/// Creates the GPU device shared by the engine and the UI renderer.
fn init_gpu() -> Result<(wgpu::Instance, wgpu::Adapter, wgpu::Device, wgpu::Queue)> {
    let mut descriptor = wgpu::InstanceDescriptor::new_without_display_handle_from_env();
    // Windows: Intel's Vulkan driver (igvk64.dll) access-violates while the first surface is
    // created on some machines, which killed the engine right after startup. DX12 is the
    // safe default there; WGPU_BACKEND still overrides it (e.g. `WGPU_BACKEND=vulkan`).
    #[cfg(target_os = "windows")]
    if std::env::var_os("WGPU_BACKEND").is_none() {
        descriptor.backends = wgpu::Backends::DX12;
    }
    let instance = wgpu::Instance::new(descriptor);
    let options = || wgpu::RequestAdapterOptions {
        power_preference: wgpu::PowerPreference::HighPerformance,
        ..Default::default()
    };
    match pollster::block_on(instance.request_adapter(&options())) {
        Ok(adapter) => open_device(instance, adapter),
        Err(first) => {
            // Some machines (old GPUs, remote sessions, bare VMs) have no Direct3D 12
            // adapter at all: fall back to Vulkan/OpenGL instead of leaving the user with
            // no visuals and only a log line.
            #[cfg(target_os = "windows")]
            if std::env::var_os("WGPU_BACKEND").is_none() {
                eprintln!("openVJ: no Direct3D 12 adapter ({first}); trying Vulkan/OpenGL");
                let mut fallback = wgpu::InstanceDescriptor::new_without_display_handle_from_env();
                fallback.backends = wgpu::Backends::VULKAN | wgpu::Backends::GL;
                let instance = wgpu::Instance::new(fallback);
                if let Ok(adapter) = pollster::block_on(instance.request_adapter(&options())) {
                    return open_device(instance, adapter);
                }
            }
            Err(anyhow::anyhow!("{first}")).context("no GPU adapter found")
        }
    }
}

/// Opens the device on an adapter, with the features and limits the engine relies on.
fn open_device(
    instance: wgpu::Instance,
    adapter: wgpu::Adapter,
) -> Result<(wgpu::Instance, wgpu::Adapter, wgpu::Device, wgpu::Queue)> {
    let info = adapter.get_info();
    eprintln!("openVJ: GPU {} ({:?})", info.name, info.backend);
    let (device, queue) = pollster::block_on(adapter.request_device(&wgpu::DeviceDescriptor {
        label: Some("openVJ"),
        // DXV and HAP frames are uploaded block-compressed when the GPU can sample BC.
        required_features: adapter.features() & wgpu::Features::TEXTURE_COMPRESSION_BC,
        required_limits: wgpu::Limits::downlevel_defaults().using_resolution(adapter.limits()),
        ..Default::default()
    }))
    .context("could not open the GPU device")?;
    Ok((instance, adapter, device, queue))
}

/// Runs `f` with mutable app state, then pushes UI changes.
/// Skips silently if the state is already borrowed (e.g. a modal dialog is open).
fn with_app(
    app: &Rc<RefCell<App>>,
    ui: &slint::Weak<MainWindow>,
    out: &slint::Weak<OutputWindow>,
    f: impl FnOnce(&mut App),
) {
    let (Some(ui), Some(out)) = (ui.upgrade(), out.upgrade()) else { return };
    let Ok(mut app) = app.try_borrow_mut() else { return };
    f(&mut app);
    app.sync(&ui, &out);
}

fn comp_dialog() -> rfd::FileDialog {
    rfd::FileDialog::new()
        .add_filter("Syntetika Visual project", &[crate::project::EXTENSION])
        .add_filter("openVJ composition", &["json"])
        .add_filter("All files", &["*"])
        .set_title("Syntetika Visual project")
}

/// The folder projects are kept in. Starting here avoids the Windows shell's Downloads
/// folder, which can sit on "Working on it..." forever when a thumbnail handler hangs.
fn project_dir(app: &Rc<RefCell<App>>) -> Option<PathBuf> {
    if let Some(dir) = app.try_borrow().ok().and_then(|a| a.file()).and_then(|p| p.parent().map(PathBuf::from))
        && !dir.file_name().is_some_and(|n| n.eq_ignore_ascii_case("Downloads"))
    {
        return Some(dir);
    }
    let home = std::env::var_os("USERPROFILE").or_else(|| std::env::var_os("HOME")).map(PathBuf::from)?;
    for base in [home.join("Documents"), home.join("OneDrive").join("Documents")] {
        let dir = base.join("Syntetika Projects");
        if dir.is_dir() {
            return Some(dir);
        }
    }
    let dir = home.join("Documents").join("Syntetika Projects");
    let _ = std::fs::create_dir_all(&dir);
    Some(dir)
}

fn playlist_dialog() -> rfd::FileDialog {
    rfd::FileDialog::new().add_filter("openVJ playlist", &[openvj_core::PLAYLIST_EXTENSION])
}

/// Opens Syntetika projects, openVJ compositions and Resolume ones.
fn open_dialog() -> rfd::FileDialog {
    rfd::FileDialog::new()
        // Keep this first: some Windows file dialogs remember the previous filter and
        // otherwise hide a perfectly valid .syntetika file until its name is typed.
        .add_filter("All files", &["*"])
        .add_filter("Syntetika project", &[crate::project::EXTENSION])
        .add_filter("All projects and compositions", &[crate::project::EXTENSION, "json", "avc"])
        .add_filter("openVJ composition", &["json"])
        .add_filter("Resolume composition", &["avc"])
        .set_title("Open project")
}

/// macOS: windows created while this is set get no system title bar. Their content fills the
/// whole window and the close/minimise/zoom buttons sit over the app's own top bar, as in openDJ.
/// Only the main window uses it; the output and mapping windows keep their normal frame.
#[cfg(target_os = "macos")]
mod titlebar {
    use std::cell::Cell;

    use slint::winit_030::winit::platform::macos::WindowAttributesExtMacOS;
    use slint::winit_030::winit::window::WindowAttributes;

    /// Width the window buttons take on the left of the top bar.
    pub const INSET: f32 = 70.0;

    thread_local! {
        static HIDE: Cell<bool> = const { Cell::new(false) };
    }

    pub fn hook(attrs: WindowAttributes) -> WindowAttributes {
        if !HIDE.get() {
            return attrs;
        }
        attrs.with_titlebar_transparent(true).with_title_hidden(true).with_fullsize_content_view(true)
    }

    /// Runs `create` with the title bar hidden for the windows it makes.
    pub fn hidden<T>(create: impl FnOnce() -> T) -> T {
        HIDE.set(true);
        let made = create();
        HIDE.set(false);
        made
    }
}

fn main() -> Result<()> {
    let (instance, adapter, device, queue) = init_gpu()?;
    // Auto performance: classified from the adapter before the GPU is handed to the UI.
    let auto_mode = recommended_performance_mode(&adapter.get_info());
    let selector = slint::BackendSelector::new();
    #[cfg(target_os = "macos")]
    let selector = selector.with_winit_window_attributes_hook(titlebar::hook);
    selector
        .require_wgpu_30(slint::wgpu_30::WGPUConfiguration::Manual {
            instance,
            adapter,
            device: device.clone(),
            queue: queue.clone(),
        })
        .select()
        .context("could not start the UI on this GPU")?;

    // Standalone builds keep user content under their own name; the product keeps openVJ's.
    if let Some(dir) = identity::documents_dir() {
        openvj_core::paths::set_user_root(dir);
    }

    // ISF effects from ~/Documents/openVJ/Effects and the standard ISF folders, reloaded on change.
    openvj_core::effect_folders::watch(openvj_core::effect_folders::default_dirs(), openvj_render::check_effect);
    openvj_core::milkdrop::watch(openvj_core::milkdrop::default_dirs());

    // `openvj [composition.json | composition.avc | media folder]`
    let arg = std::env::args_os().nth(1).map(PathBuf::from);
    let comp = Composition::demo();
    let engine = Engine::new(device, queue, comp.width, comp.height);
    let app = Rc::new(RefCell::new(App::new(engine, comp, auto_mode)));
    // Debug aid: force a composition size at startup. `OPENVJ_RESOLUTION_TEST=1920x1080`.
    if let Ok(spec) = std::env::var("OPENVJ_RESOLUTION_TEST")
        && let Some((w, h)) = spec.split_once('x')
        && let (Ok(w), Ok(h)) = (w.parse::<u32>(), h.parse::<u32>())
    {
        app.borrow_mut().set_resolution(w, h);
    }
    // Debug aid: import a local HTML shader at startup. `OPENVJ_HTML_TEST=path/to/index.html`.
    if let Ok(spec) = std::env::var("OPENVJ_HTML_TEST") {
        match crate::html_shader::install(std::path::Path::new(&spec)) {
            Ok(shader) => {
                openvj_core::effect_folders::rescan_now();
                let loaded = app.borrow_mut().assign_isf_generator_at(0, 0, &shader.id);
                eprintln!("openVJ: HTML test {} ({} inputs) loaded={loaded}", shader.name, shader.inputs);
            }
            Err(e) => eprintln!("openVJ: HTML test failed: {e}"),
        }
    }
    // Syntetika Engine: follow Nota's transport when OPENVJ_NOTA points at its bridge.
    if let Ok(addr) = std::env::var("OPENVJ_NOTA") {
        app.borrow_mut().set_nota_bridge(nota_bridge::NotaBridge::connect(&addr));
    }
    let fps_target = app.borrow().fps_target();

    #[cfg(target_os = "macos")]
    let ui = titlebar::hidden(MainWindow::new)?;
    #[cfg(not(target_os = "macos"))]
    let ui = MainWindow::new()?;
    #[cfg(target_os = "macos")]
    ui.set_titlebar_inset(titlebar::INSET);
    let hosted = app.borrow().hosted_by_nota();
    ui.set_hosted(hosted);
    {
        let app_switch = app.clone();
        let w = ui.as_weak();
        ui.on_switch_nota(move || {
            eprintln!("openVJ: NOTA switch button");
            let Some(ui) = w.upgrade() else { return };
            ui.window().set_fullscreen(false);
            let _ = ui.hide();
            if let Ok(mut a) = app_switch.try_borrow_mut() {
                a.ui_shown(false);
            }
        });
        let app_play = app.clone();
        ui.on_nota_play(move || {
            if let Ok(a) = app_play.try_borrow() {
                a.nota_transport("play");
            }
        });
        let app_stop = app.clone();
        ui.on_nota_stop(move || {
            if let Ok(a) = app_stop.try_borrow() {
                a.nota_transport("stop");
            }
        });
        let app_sync = app.clone();
        ui.on_nota_sync(move || {
            if let Ok(mut a) = app_sync.try_borrow_mut() {
                a.nota_sync();
            }
        });
    }
    {
        let w = ui.as_weak();
        ui.on_toggle_maximized(move || {
            if let Some(ui) = w.upgrade() {
                let window = ui.window();
                window.set_maximized(!window.is_maximized());
            }
        });
    }
    let out = OutputWindow::new()?;
    // Open in the layout used last time (Mixer the first time).
    // OPENVJ_LAYOUT=n opens layout n (0 Mixer, 1 Player, 2 Synthesis, 3 Discover), for screenshots.
    ui.set_layout(std::env::var("OPENVJ_LAYOUT").ok().and_then(|v| v.parse().ok()).unwrap_or_else(prefs::layout));
    {
        let mut a = app.borrow_mut();
        a.attach(&ui);
        match &arg {
            Some(p) if p.is_dir() => a.set_browser_dir(p.clone()),
            Some(p) => a.open(p),
            None => {}
        }
        if !arg.as_ref().is_some_and(|p| p.is_file()) {
            // Start the demo with its first column playing and its first clip selected.
            a.column_clicked(0);
            a.cell_right_clicked(0, 0);
            a.status_message("Demo loaded. Click a clip to launch it, or a column header to launch the whole column.");
        }
        a.layout_changed(ui.get_layout());
        a.sync(&ui, &out);
    }

    let (w, o) = (ui.as_weak(), out.as_weak());
    macro_rules! on {
        ($setter:ident, |$app:ident $(, $arg:ident : $ty:ty)*| $body:expr) => {{
            let (app, w, o) = (app.clone(), w.clone(), o.clone());
            ui.$setter(move |$($arg: $ty),*| with_app(&app, &w, &o, |$app| $body));
        }};
    }

    on!(on_cell_clicked, |a, l: i32, c: i32| a.cell_clicked(l as usize, c as usize));
    on!(on_cell_pressed, |a, l: i32, c: i32| a.cell_pressed(l as usize, c as usize));
    on!(on_cell_released, |a, l: i32, c: i32| a.cell_released(l as usize, c as usize));
    on!(on_cell_right_clicked, |a, l: i32, c: i32| a.cell_right_clicked(l as usize, c as usize));
    on!(on_cell_previewed, |a, l: i32, c: i32| a.cell_previewed(l as usize, c as usize));
    on!(on_preview_selected, |a| a.preview_selected());
    on!(on_preview_play_toggled, |a| a.preview_play_toggle());
    on!(on_preview_restart, |a| a.preview_restart());
    on!(on_preview_scrub, |a, v: f32| a.preview_scrub(v));
    on!(on_preview_follow_clicked, |a| a.preview_follow());
    on!(on_column_clicked, |a, c: i32| a.column_clicked(c as usize));
    on!(on_layer_selected, |a, l: i32| a.select_layer(l));
    on!(on_layer_opacity, |a, l: i32, v: f32| a.layer_opacity(l, v));
    on!(on_layer_blend, |a, l: i32, m: i32| a.layer_blend(l, m));
    on!(on_layer_bypass, |a, l: i32| a.layer_bypass(l));
    on!(on_layer_solo, |a, l: i32| a.layer_solo(l));
    on!(on_layer_clear, |a, l: i32| a.layer_clear(l));
    on!(on_clear_all, |a| a.clear_all());
    on!(on_add_layer, |a| a.add_layer());
    on!(on_add_column, |a| a.add_column());
    on!(on_deck_clicked, |a, i: i32| a.deck_clicked(i.max(0) as usize));
    on!(on_deck_add, |a| a.deck_add());
    on!(on_deck_renamed, |a, i: i32, t: slint::SharedString| a.deck_renamed(i.max(0) as usize, &t));
    on!(on_deck_remove, |a, i: i32| a.deck_remove(i.max(0) as usize));
    on!(on_remove_layer, |a| a.remove_layer());
    on!(on_tap, |a| a.tap());
    on!(on_nudge_bpm, |a, d: f32| a.nudge_bpm(d));
    on!(on_master_changed, |a, v: f32| a.master(v));
    on!(on_new_comp, |a| a.new_composition());
    on!(on_clear_mapping, |a| a.clear_mapping());
    on!(on_toggle_test_card, |a| a.toggle_test_card());
    on!(on_resolution_apply, |a, w: slint::SharedString, h: slint::SharedString| {
        match (w.trim().parse::<u32>(), h.trim().parse::<u32>()) {
            (Ok(w), Ok(h)) => a.set_resolution(w, h),
            _ => a.status_message("Resolution must be width x height, for example 1920 x 1080"),
        }
    });
    on!(on_set_fixed_output, |a, fixed: bool| a.set_fixed_output(fixed));
    on!(on_input_clicked, |a, i: i32| a.input_clicked(i as usize));
    on!(on_input_double_clicked, |a, i: i32| a.input_double_clicked(i as usize));
    on!(on_refresh_inputs, |a| a.refresh_inputs());
    on!(on_file_clicked, |a, i: i32| a.file_clicked(i as usize));
    on!(on_file_double_clicked, |a, i: i32| a.file_double_clicked(i as usize));
    on!(on_browser_up, |a| a.browser_up());
    on!(on_param_set, |a, s: i32, o: i32, i: i32, v: f32| a.param_set(s, o, i as usize, v));
    on!(on_param_mod, |a, s: i32, o: i32, i: i32, m: i32| a.param_mod(s, o, i as usize, m.max(0) as usize));
    on!(on_param_mod_amount, |a, s: i32, o: i32, i: i32, v: f32| a.param_mod_amount(s, o, i as usize, v));
    on!(on_param_mod_tempo, |a, s: i32, o: i32, i: i32, r: i32| a.param_mod_tempo(s, o, i as usize, r));
    on!(on_open_effects_folder, |a| a.open_effects_folder());

    // Local HTML shader: extract the embedded Shadertoy GLSL + sliders, write a native ISF
    // generator, and put it in the selected slot (or the first empty one).
    {
        let app = app.clone();
        ui.on_import_html(move || {
            let Some(path) = rfd::FileDialog::new()
                .add_filter("HTML shader", &["html", "htm"])
                .set_title("Import local HTML shader")
                .pick_file()
            else {
                return;
            };
            match crate::html_shader::install(&path) {
                Ok(shader) => {
                    openvj_core::effect_folders::rescan_now();
                    if let Ok(mut a) = app.try_borrow_mut() {
                        a.status_message(&format!("Compiling {} ({} controls)…", shader.name, shader.inputs));
                    }
                    let app_compile = app.clone();
                    // Let the status paint before the first GPU compile; heavy shaders can
                    // take a while to build their pipeline.
                    slint::Timer::single_shot(Duration::from_millis(150), move || {
                        let loaded = app_compile
                            .try_borrow_mut()
                            .map(|mut a| a.assign_isf_generator(&shader.id))
                            .unwrap_or(false);
                        let msg = if loaded {
                            format!("Imported {} ({} controls) and loaded it", shader.name, shader.inputs)
                        } else {
                            format!("Imported {} ({} controls) into Sources", shader.name, shader.inputs)
                        };
                        if let Ok(mut a) = app_compile.try_borrow_mut() {
                            a.status_message(&msg);
                        }
                        eprintln!(
                            "openVJ: HTML shader {} -> {} ({} inputs)",
                            shader.name,
                            shader.path.display(),
                            shader.inputs
                        );
                    });
                }
                Err(e) => {
                    eprintln!("openVJ: HTML shader import failed: {e}");
                    if let Ok(mut a) = app.try_borrow_mut() {
                        a.status_message(&format!("HTML shader: {e}"));
                    }
                }
            }
        });
    }

    // Drag and drop from the browser and library (ui/drag.slint).
    {
        let g = ui.global::<Drag>();
        g.on_payload(slint::DataTransfer::from);
        macro_rules! dropped {
            ($setter:ident, |$app:ident, $item:ident $(, $arg:ident : $ty:ty)*| $body:expr) => {{
                let (app, w, o) = (app.clone(), w.clone(), o.clone());
                g.$setter(move |$item: slint::SharedString $(, $arg: $ty)*| {
                    // The drag source may be rebuilt by the sync below and miss its
                    // drag-finished, so the drag ends here too.
                    if let Some(ui) = w.upgrade() {
                        ui.global::<Drag>().invoke_end();
                    }
                    with_app(&app, &w, &o, |$app| $body)
                });
            }};
        }
        dropped!(on_dropped_on_slot, |a, item, l: i32, c: i32, copy: bool| a.drop_on_slot(
            &item,
            l.max(0) as usize,
            c.max(0) as usize,
            copy
        ));
        dropped!(on_dropped_on_layer, |a, item, l: i32, copy: bool| a.drop_on_layer(&item, l.max(0) as usize, copy));
        dropped!(on_dropped_on_chain, |a, item, scope: i32| a.drop_on_chain(&item, scope));
    }

    // Files dragged in from the Finder.
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        finder_drop::install(&ui, move |files| with_app(&app, &w, &o, |a| a.set_finder_files(files)));
    }

    // The library grid (ui/library.slint).
    {
        let g = ui.global::<Lib>();
        macro_rules! lib {
            ($setter:ident, |$app:ident $(, $arg:ident : $ty:ty)*| $body:expr) => {{
                let (app, w, o) = (app.clone(), w.clone(), o.clone());
                g.$setter(move |$($arg: $ty),*| with_app(&app, &w, &o, |$app| $body));
            }};
        }
        lib!(on_tile_clicked, |a, i: i32| a.lib_tile_clicked(i));
        lib!(on_tile_double_clicked, |a, i: i32| a.lib_tile_double_clicked(i));
        lib!(on_chip_clicked, |a, i: i32| a.lib_chip_clicked(i));
        lib!(on_rows_shown, |a, first: i32, last: i32| a.lib_rows_shown(first, last));
        lib!(on_set_intensity, |a, n: i32| a.lib_set_intensity(n));
        lib!(on_toggle_favorite, |a| a.lib_toggle_favorite());
        lib!(on_set_kept, |a, kept: bool| a.lib_set_kept(kept));
        lib!(on_set_unwanted, |a, unwanted: bool| a.lib_set_unwanted(unwanted));
        lib!(on_place, |a| a.lib_place());
        lib!(on_effect_add, |a, to: i32| a.lib_effect_add(to));
        lib!(on_use_preview_thumbnail, |a| a.lib_use_preview_thumbnail());
        lib!(on_done, |a| a.library_done());
        lib!(on_toggle_expanded, |a| a.lib_toggle_expanded());
        lib!(on_side_clicked, |a, i: i32| a.lib_side_clicked(i));
        lib!(on_add_tag, |a, t: slint::SharedString| a.lib_add_tag(&t));
        lib!(on_remove_tag, |a, i: i32| a.lib_remove_tag(i));
        lib!(on_add_to_crate, |a, t: slint::SharedString| a.lib_add_to_crate(&t));
        lib!(on_remove_from_crate, |a, i: i32| a.lib_remove_from_crate(i));
        lib!(on_add_to_playlist, |a| a.lib_add_to_playlist());
        let (app2, w2, o2) = (app.clone(), w.clone(), o.clone());
        g.on_key(move |text| {
            let mut handled = false;
            with_app(&app2, &w2, &o2, |a| handled = a.lib_key(&text));
            handled
        });
        let (app2, w2, o2) = (app.clone(), w.clone(), o.clone());
        g.on_filters_changed(move || {
            let Some(ui) = w2.upgrade() else { return };
            let g = ui.global::<Lib>();
            let (search, kind, intensity, reactive) =
                (g.get_search(), g.get_kind(), g.get_intensity(), g.get_reactive());
            let tab = ui.get_browser_tab();
            with_app(&app2, &w2, &o2, |a| a.lib_filters_changed(&search, kind, intensity, reactive, tab));
        });
    }

    on!(on_layout_changed, |a, i: i32| {
        prefs::set_layout(i);
        a.layout_changed(i);
    });

    // The Discover layout (ui/discover.slint).
    {
        let g = ui.global::<Disc>();
        macro_rules! disc {
            ($setter:ident, |$app:ident $(, $arg:ident : $ty:ty)*| $body:expr) => {{
                let (app, w, o) = (app.clone(), w.clone(), o.clone());
                g.$setter(move |$($arg: $ty),*| with_app(&app, &w, &o, |$app| $body));
            }};
        }
        disc!(on_pack_clicked, |a, i: i32| a.disc_pack_clicked(i));
        disc!(on_order_picked, |a, i: i32| a.disc_order_picked(i));
        disc!(on_param_set, |a, i: i32, v: f32| a.disc_param_set(i, v));
        disc!(on_lock_toggled, |a, i: i32| a.disc_lock_toggled(i));
        disc!(on_randomize, |a| a.disc_randomize());
        disc!(on_undo, |a| a.disc_undo());
        disc!(on_reset, |a| a.disc_reset());
        disc!(on_set_intensity, |a, n: i32| a.disc_set_intensity(n));
        disc!(on_add_tag, |a, t: slint::SharedString| a.disc_add_tag(&t));
        disc!(on_remove_tag, |a, i: i32| a.disc_remove_tag(i));
        disc!(on_crate_clicked, |a, i: i32| a.disc_crate_clicked(i));
        disc!(on_add_crate, |a, t: slint::SharedString| a.disc_add_crate(&t));
        disc!(on_decide, |a, i: i32| a.disc_decide(i));
        disc!(on_add_to_playlist, |a| a.disc_add_to_playlist());
        disc!(on_jump, |a, i: i32| a.disc_jump(i));
        let (app2, w2, o2) = (app.clone(), w.clone(), o.clone());
        g.on_key(move |text| {
            let mut handled = false;
            with_app(&app2, &w2, &o2, |a| handled = a.disc_key(&text));
            handled
        });
    }

    // MIDI map mode (MidiLearn in ui/state.slint).
    {
        let g = ui.global::<MidiLearn>();
        macro_rules! learn {
            ($setter:ident, |$app:ident $(, $arg:ident : $ty:ty)*| $body:expr) => {{
                let (app, w, o) = (app.clone(), w.clone(), o.clone());
                g.$setter(move |$($arg: $ty),*| with_app(&app, &w, &o, |$app| $body));
            }};
        }
        learn!(on_toggle, |a| a.learn_toggle());
        learn!(on_pick, |a, id: slint::SharedString| a.learn_pick(&id));
        learn!(on_forget, |a| a.learn_forget());
        learn!(on_behaviour_picked, |a, i: i32| a.learn_behaviour(i));
        learn!(on_range, |a, min: f32, max: f32| a.learn_range(min, max));
        // Evaluated while drawing, so never while the app is borrowed for an update.
        let app2 = app.clone();
        g.on_mappable(move |id, _| app2.try_borrow().is_ok_and(|a| a.learn_target(&id).is_some()));
        let app2 = app.clone();
        g.on_label(move |id, _| app2.try_borrow().map(|a| a.learn_label(&id).into()).unwrap_or_default());
    }

    // The MilkDrop community pack (ui/milkpack.slint): asked once on first launch.
    {
        let g = ui.global::<MilkPack>();
        let folder = openvj_core::milkdrop::user_dir().map(|d| browser::short_path(&d, 60)).unwrap_or_default();
        g.set_folder(folder.into());
        g.set_installed(milk_pack::installed());
        let w2 = w.clone();
        g.on_download(move || {
            let Some(ui) = w2.upgrade() else { return };
            prefs::set_flag(milk_pack::ASKED_FLAG, true);
            ui.global::<MilkPack>().set_busy(true);
            milk_pack::start(|| {});
        });
        g.on_declined(|| prefs::set_flag(milk_pack::ASKED_FLAG, true));
        let app2 = app.clone();
        g.on_open_folder(move || {
            if let Ok(mut a) = app2.try_borrow_mut() {
                a.open_milk_folder();
            }
        });
        if milk_pack::should_ask() {
            g.set_open(true);
        }
    }

    // Import from Shadertoy (ui/shadertoy.slint).
    {
        let g = ui.global::<Shadertoy>();
        g.set_api_key(shadertoy_import::api_key().into());
        let w2 = w.clone();
        g.on_key_edited(move |key| {
            let Some(ui) = w2.upgrade() else { return };
            ui.global::<Shadertoy>().set_api_key(key.clone());
            if let Err(e) = shadertoy_import::set_api_key(&key) {
                eprintln!("openVJ: {e}");
            }
        });
        g.on_open_link(|url| {
            if let Err(e) = shadertoy_import::open_url(&url) {
                eprintln!("openVJ: couldn't open {url}: {e}");
            }
        });
        let w2 = w.clone();
        g.on_import(move || {
            let Some(ui) = w2.upgrade() else { return };
            let g = ui.global::<Shadertoy>();
            if g.get_busy() {
                return;
            }
            g.set_busy(true);
            g.set_message("".into());
            let request = shadertoy_import::Request { link: g.get_link().into(), code: g.get_code().into() };
            let w3 = w2.clone();
            shadertoy_import::start(request, move || {
                let _ = w3.upgrade_in_event_loop(|ui| ui.global::<Shadertoy>().invoke_finished());
            });
        });
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        g.on_finished(move || {
            let (Some(ui), Some(out)) = (w.upgrade(), o.upgrade()) else { return };
            let Ok(mut a) = app.try_borrow_mut() else { return };
            a.shadertoy_finished(&ui);
            a.sync(&ui, &out);
        });
    }

    on!(on_open_milk_folder, |a| a.open_milk_folder());
    on!(on_effect_toggle, |a, s: i32, i: i32| a.effect_toggle(s, i.max(0) as usize));
    on!(on_effect_remove, |a, s: i32, i: i32| a.effect_remove(s, i.max(0) as usize));
    on!(on_effect_move, |a, s: i32, i: i32, d: i32| a.effect_move(s, i.max(0) as usize, d));
    on!(on_audio_toggle, |a| a.audio_toggle());
    on!(on_audio_pick, |a, i: i32| a.audio_pick(i.max(0) as usize));
    on!(on_link_toggle, |a| a.link_toggle());
    on!(on_clock_toggle, |a| a.clock_toggle());
    on!(on_syphon_toggle, |a| a.syphon_toggle());
    on!(on_midi_toggle, |a| a.midi_toggle());
    on!(on_midi_clear, |a| a.midi_clear());
    on!(on_clip_renamed, |a, t: slint::SharedString| a.clip_renamed(&t));
    on!(on_clip_remove, |a| a.clip_remove());
    on!(on_clip_restart, |a| a.clip_restart());
    on!(on_clip_pause_toggled, |a| a.clip_pause_toggle());
    on!(on_clip_direction_picked, |a, i: i32| a.clip_direction(i.max(0) as usize));
    on!(on_clip_launch_snap_picked, |a, i: i32| a.clip_launch_snap(i.max(0) as usize));
    on!(on_comp_launch_snap_picked, |a, i: i32| a.comp_launch_snap(i.max(0) as usize));
    on!(on_layer_renamed, |a, t: slint::SharedString| a.layer_renamed(&t));
    on!(on_clip_play_mode_picked, |a, i: i32| a.clip_play_mode(i.max(0) as usize));
    on!(on_clip_autopilot_picked, |a, i: i32| a.clip_autopilot(i.max(0) as usize));
    on!(on_clip_router_input_picked, |a, i: i32| a.clip_router_input(i.max(0) as usize));
    on!(on_clip_trigger_picked, |a, i: i32| a.clip_trigger(i.max(0) as usize));
    on!(on_clip_synced_picked, |a, b: bool| a.clip_synced(b));
    on!(on_layer_side_picked, |a, i: i32| a.layer_side(i.max(0) as usize));
    on!(on_layer_group_picked, |a, i: i32| a.layer_group(i.max(0) as usize));
    on!(on_group_renamed, |a, t: slint::SharedString| a.group_renamed(&t));
    on!(on_group_blend, |a, i: i32| a.group_blend(i));
    on!(on_group_bypass_toggled, |a| a.group_bypass());
    on!(on_group_solo_toggled, |a| a.group_solo());
    on!(on_group_ungroup, |a| a.group_ungroup());
    on!(on_crossfade_curve_picked, |a, i: i32| a.crossfade_curve(i.max(0) as usize));

    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_key(move |text| {
            let mut handled = false;
            with_app(&app, &w, &o, |a| handled = a.key(&text));
            handled
        });
    }

    // File dialogs run their own modal loop, so never hold the app borrow across them.
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_import_mapping(move || {
            let dialog = rfd::FileDialog::new()
                .add_filter("Resolume Advanced Output preset", &["xml"])
                .set_title("Import a Resolume Advanced Output preset");
            if let Some(path) = dialog.pick_file() {
                with_app(&app, &w, &o, |a| a.import_mapping(&path));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        // Own the native dialog to the editor window. Without this Windows can create the
        // file dialog (and its replace confirmation) behind other apps, which looks frozen.
        let parent = ui.window().window_handle();
        ui.on_open_comp(move || {
            let mut dialog = open_dialog().set_parent(&parent);
            if let Some(dir) = project_dir(&app) {
                dialog = dialog.set_directory(dir);
            }
            let _watch = dialog_watch::Watcher::start();
            if let Some(path) = dialog.pick_file() {
                with_app(&app, &w, &o, |a| a.open(&path));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        let parent = ui.window().window_handle();
        ui.on_save_comp(move || {
            let current = app.try_borrow().ok().and_then(|a| a.file());
            let path = current.or_else(|| {
                let mut dialog = comp_dialog().set_parent(&parent);
                if let Some(dir) = project_dir(&app) {
                    dialog = dialog.set_directory(dir);
                }
                let _watch = dialog_watch::Watcher::start();
                dialog.set_file_name("project.syntetika").save_file()
            });
            if let Some(path) = path {
                with_app(&app, &w, &o, |a| a.save(&path));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        let parent = ui.window().window_handle();
        ui.on_save_comp_as(move || {
            let current = app.try_borrow().ok().and_then(|a| a.file());
            let dir = project_dir(&app);
            let name = current
                .as_ref()
                .and_then(|p| p.file_name().and_then(|n| n.to_str()))
                .unwrap_or("project.syntetika")
                .to_owned();
            let mut dialog = comp_dialog().set_parent(&parent);
            if let Some(dir) = dir {
                dialog = dialog.set_directory(dir);
            }
            let _watch = dialog_watch::Watcher::start();
            if let Some(path) = dialog.set_file_name(name).save_file() {
                with_app(&app, &w, &o, |a| a.save(&path));
            }
        });
    }
    // Synthesis layout.
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_synth_focus(move |l| with_app(&app, &w, &o, |a| a.synth_focus(l as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_synth_group(move |scope, owner, op| with_app(&app, &w, &o, |a| a.synth_group(scope, owner, op)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_synth_row(move |row, op| with_app(&app, &w, &o, |a| a.synth_row(row, op)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_synth_touch(move |scope, owner| with_app(&app, &w, &o, |a| a.synth_touch(scope, owner)));
    }
    // Synthesis media overlay and browser.
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_overlay_pick(move |i| with_app(&app, &w, &o, |a| a.overlay_pick(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_overlay_clear(move || with_app(&app, &w, &o, |a| a.overlay_clear()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_overlay_transport(move |op| with_app(&app, &w, &o, |a| a.overlay_transport(op)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_overlay_scrub(move |at| with_app(&app, &w, &o, |a| a.overlay_scrub(at)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_overlay_play_mode_picked(move |i| with_app(&app, &w, &o, |a| a.overlay_play_mode(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_overlay_blend_picked(move |i| with_app(&app, &w, &o, |a| a.overlay_blend(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_media_chip_picked(move |i| with_app(&app, &w, &o, |a| a.media_chip(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_media_lock(move || with_app(&app, &w, &o, |a| a.media_lock()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_media_refresh(move || with_app(&app, &w, &o, |a| a.media_refresh()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_media_remove_folder(move |i| with_app(&app, &w, &o, |a| a.media_remove_folder(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_media_add_folder(move || {
            if let Some(dir) = rfd::FileDialog::new().set_title("Add a media folder").pick_folder() {
                with_app(&app, &w, &o, |a| a.media_add_folder(dir));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_macro_toggle(move |m, scope, owner, index| {
            with_app(&app, &w, &o, |a| a.macro_toggle(m as usize, scope, owner, index as usize))
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_macro_clear(move |m| with_app(&app, &w, &o, |a| a.macro_clear(m as usize)));
    }
    // Player layout.
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_automix_toggle(move || with_app(&app, &w, &o, |a| a.automix_toggle()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_automix_next(move || with_app(&app, &w, &o, |a| a.automix_next()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_add_selected(move || with_app(&app, &w, &o, |a| a.playlist_add_selected()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_clip_to_playlist(move || with_app(&app, &w, &o, |a| a.playlist_add_selected()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_remove(move |i| with_app(&app, &w, &o, |a| a.playlist_remove(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_move(move |from, to| with_app(&app, &w, &o, |a| a.playlist_move(from as usize, to)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_play_for(move |i, k| with_app(&app, &w, &o, |a| a.playlist_play_for(i as usize, k as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_length_picked(move |i| with_app(&app, &w, &o, |a| a.playlist_length(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_style_picked(move |i| with_app(&app, &w, &o, |a| a.playlist_style(i as usize)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_shuffle_toggled(move || with_app(&app, &w, &o, |a| a.playlist_shuffle()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_repeat_toggled(move || with_app(&app, &w, &o, |a| a.playlist_repeat()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_new(move || with_app(&app, &w, &o, |a| a.playlist_new()));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_open(move || {
            if let Some(path) = playlist_dialog().set_title("Open playlist").pick_file() {
                with_app(&app, &w, &o, |a| a.playlist_open(&path));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_playlist_save(move || {
            let name = app.try_borrow().map(|a| a.playlist_name()).unwrap_or_default();
            let path = playlist_dialog()
                .set_title("Save playlist as")
                .set_file_name(format!("{name}.{}", openvj_core::PLAYLIST_EXTENSION))
                .save_file();
            if let Some(path) = path {
                with_app(&app, &w, &o, |a| a.playlist_save(&path));
            }
        });
    }
    {
        let g = ui.global::<Pl>();
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        let (app2, w2, o2) = (app.clone(), w.clone(), o.clone());
        let (app3, w3, o3) = (app.clone(), w.clone(), o.clone());
        let (app4, w4, o4) = (app.clone(), w.clone(), o.clone());
        g.on_pick(move |i| with_app(&app, &w, &o, |a| a.playlist_pick(i.max(0) as usize)));
        g.on_prev(move || with_app(&app2, &w2, &o2, |a| a.automix_prev()));
        g.on_jump(move |i| with_app(&app3, &w3, &o3, |a| a.automix_jump(i.max(0) as usize)));
        g.on_hovered(move |i| with_app(&app4, &w4, &o4, |a| a.playlist_hover(i)));
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_relink_media(move || {
            if let Some(dir) = rfd::FileDialog::new().set_title("Folder with the missing media").pick_folder() {
                with_app(&app, &w, &o, |a| a.relink_media(&dir));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_midi_import(move || {
            let mut dialog = rfd::FileDialog::new()
                .add_filter("Resolume MIDI preset", &["xml"])
                .set_title("Import Resolume MIDI preset");
            if let Some(dir) = openvj_resolume::midi_preset_dirs().into_iter().find(|d| d.is_dir()) {
                dialog = dialog.set_directory(dir);
            }
            if let Some(path) = dialog.pick_file() {
                with_app(&app, &w, &o, |a| a.midi_import(&path));
            }
        });
    }
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        ui.on_browser_choose_folder(move || {
            if let Some(dir) = rfd::FileDialog::new().set_title("Media folder").pick_folder() {
                with_app(&app, &w, &o, |a| a.set_browser_dir(dir));
            }
        });
    }

    // Output window.
    let show_output = {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        move |show: bool, fullscreen: Option<bool>| {
            let Some(out) = o.upgrade() else { return };
            if show {
                let _ = out.show();
                if let Some(fs) = fullscreen {
                    out.window().set_fullscreen(fs);
                }
            } else {
                out.window().set_fullscreen(false);
                let _ = out.hide();
            }
            with_app(&app, &w, &o, |a| a.output_shown(show));
        }
    };
    {
        let (app, show) = (app.clone(), show_output.clone());
        ui.on_toggle_output(move || {
            let open = app.try_borrow().map(|a| a.output_open).unwrap_or(false);
            show(!open, None);
        });
    }
    {
        let show = show_output.clone();
        ui.on_fullscreen_output(move || show(true, Some(true)));
    }
    {
        let show = show_output.clone();
        ui.global::<Pl>().on_fullscreen(move || show(true, Some(true)));
    }
    {
        let o = o.clone();
        out.on_toggle_fullscreen(move || {
            if let Some(out) = o.upgrade() {
                let fs = out.window().is_fullscreen();
                out.window().set_fullscreen(!fs);
            }
        });
    }
    {
        let o = o.clone();
        out.on_exit_fullscreen(move || {
            if let Some(out) = o.upgrade() {
                out.window().set_fullscreen(false);
            }
        });
    }
    {
        let show = show_output.clone();
        out.window().on_close_requested(move || {
            show(false, None);
            slint::CloseRequestResponse::KeepWindowShown
        });
    }
    // The output window has no focusable control, so Slint's FocusScope may never see a key
    // (notably after entering native fullscreen). Handle Esc/F at the window itself.
    {
        let o = o.clone();
        out.window().on_winit_window_event(move |_window, event| {
            let WindowEvent::KeyboardInput { event, .. } = event else { return EventResult::Propagate };
            if event.state != ElementState::Pressed {
                return EventResult::Propagate;
            }
            let Some(out) = o.upgrade() else { return EventResult::Propagate };
            let fullscreen = out.window().is_fullscreen();
            match &event.logical_key {
                Key::Named(NamedKey::Escape) => {
                    if fullscreen {
                        out.window().set_fullscreen(false);
                    }
                    EventResult::PreventDefault
                }
                Key::Character(ch) if ch.as_str().eq_ignore_ascii_case("f") => {
                    out.window().set_fullscreen(!fullscreen);
                    EventResult::PreventDefault
                }
                _ => EventResult::Propagate,
            }
        });
    }
    // Emergency escape: Ctrl+Alt+Shift+Esc hides the output even when it owns the screen.
    hotkey::install();
    let _panic_timer = Timer::default();
    {
        let show = show_output.clone();
        _panic_timer.start(TimerMode::Repeated, Duration::from_millis(150), move || {
            if hotkey::take_request() {
                eprintln!("openVJ: emergency hotkey: output hidden");
                show(false, None);
            }
        });
    }
    // Output mapping window.
    let mw = MappingWindow::new()?;
    {
        app.borrow_mut().attach_mapping(&mw);
        let show_mapping = {
            let (app, w, o, m) = (app.clone(), w.clone(), o.clone(), mw.as_weak());
            move |show: bool| {
                let Some(m) = m.upgrade() else { return };
                let _ = if show { m.show() } else { m.hide() };
                with_app(&app, &w, &o, |a| a.mapping_shown(show));
            }
        };
        {
            let show = show_mapping.clone();
            ui.on_open_mapping(move || show(true));
        }
        {
            let show = show_mapping.clone();
            mw.on_done(move || show(false));
        }
        {
            let show = show_mapping.clone();
            mw.window().on_close_requested(move || {
                show(false);
                slint::CloseRequestResponse::KeepWindowShown
            });
        }
        macro_rules! map_on {
            ($setter:ident, |$app:ident $(, $arg:ident : $ty:ty)*| $body:expr) => {{
                let (app, w, o) = (app.clone(), w.clone(), o.clone());
                mw.$setter(move |$($arg: $ty),*| with_app(&app, &w, &o, |$app| $body));
            }};
        }
        map_on!(on_stage_picked, |a, s: i32| a.map_stage(s));
        map_on!(on_layer_picked, |a, i: i32| a.map_layer_picked(i));
        map_on!(on_canvas_pressed, |a, x: f32, y: f32| a.map_pressed(x, y));
        map_on!(on_canvas_dragged, |a, x: f32, y: f32| a.map_dragged(x, y));
        map_on!(on_canvas_released, |a| a.map_released());
        map_on!(on_nudge, |a, x: f32, y: f32| a.map_nudge(x, y));
        map_on!(on_next_corner, |a| a.map_next_corner());
        map_on!(on_corner_edited, |a, c: i32, axis: i32, t: slint::SharedString| a.map_corner_edited(c, axis, &t));
        map_on!(on_reset_selected, |a| a.map_reset());
        map_on!(on_grid_size, |a, c: i32, r: i32| a.map_grid_size(c, r));
        map_on!(on_point_mode, |a, b: bool| a.map_point_mode(b));
        map_on!(on_add_slice, |a| a.map_add_slice());
        map_on!(on_remove_selected, |a| a.map_remove());
        map_on!(on_add_mask, |a| a.map_add_mask());
        map_on!(on_renamed, |a, t: slint::SharedString| a.map_rename(&t));
        map_on!(on_move_layer, |a, d: i32| a.map_move(d));
        map_on!(on_add_point, |a| a.map_add_point());
        map_on!(on_toggle_invert, |a| a.map_toggle_invert());
        map_on!(on_layer_toggled, |a, i: i32| a.map_layer_toggled(i));
        map_on!(on_toggle_test_card, |a| a.toggle_test_card());
        map_on!(on_toggle_outlines, |a| a.map_toggle_outlines());
        map_on!(on_toggle_soft_edge, |a| a.map_toggle_soft_edge());
        map_on!(on_soft_edge_changed, |a, c: i32, v: f32| a.map_soft_edge(c, v));
        map_on!(on_screen_picked, |a, i: i32| a.map_screen_picked(i));
        map_on!(on_screen_toggled, |a, i: i32| a.map_screen_toggled(i));
        map_on!(on_add_screen, |a| a.map_add_screen());
        map_on!(on_remove_screen, |a| a.map_remove_screen());
        map_on!(on_screen_renamed, |a, t: slint::SharedString| a.map_rename_screen(&t));
        map_on!(on_display_picked, |a, i: i32| a.map_display_picked(i));
        map_on!(on_color_changed, |a, slice: bool, c: i32, v: f32| a.map_color(slice, c, v));
        {
            let (app, w, o) = (app.clone(), w.clone(), o.clone());
            mw.on_import_preset(move || {
                let dialog = rfd::FileDialog::new()
                    .add_filter("Resolume Advanced Output preset", &["xml"])
                    .set_title("Import a Resolume Advanced Output preset");
                if let Some(path) = dialog.pick_file() {
                    with_app(&app, &w, &o, |a| a.import_mapping(&path));
                }
            });
        }
    }

    {
        let (app, w) = (app.clone(), ui.as_weak());
        ui.window().on_close_requested(move || {
            eprintln!("openVJ: editor close requested");
            // Hosted by Nota the engine is the visual backend: closing the editor hides it, and
            // Nota's View ▸ OpenVJ brings it back. Hand-started openVJ still quits.
            let hosted = app.try_borrow().map(|a| a.hosted_by_nota()).unwrap_or(false);
            if hosted {
                if let Some(ui) = w.upgrade() {
                    ui.window().set_fullscreen(false);
                    let _ = ui.hide();
                }
                if let Ok(mut a) = app.try_borrow_mut() {
                    a.ui_shown(false);
                }
                return slint::CloseRequestResponse::KeepWindowShown;
            }
            let _ = slint::quit_event_loop();
            slint::CloseRequestResponse::HideWindow
        });
    }

    // Render loop.
    let timer = Rc::new(Timer::default());
    {
        let (app, w, o) = (app.clone(), w.clone(), o.clone());
        let ticker = Rc::clone(&timer);
        let fps_target = Rc::clone(&fps_target);
        let snapshot = std::env::var_os("OPENVJ_SNAPSHOT").map(PathBuf::from);
        let mut frame_count = 0u32;
        let mut interval_ms = 16u64;
        let mut screen_outputs = app::ScreenOutputs::default();
        let output_fullscreen_was = Rc::new(Cell::new(false));
        let output_maximize_requested = Rc::new(Cell::new(false));
        let output_restoring = Rc::new(Cell::new(false));
        let output_saved_geometry: Rc<Cell<Option<OutputGeometry>>> = Rc::new(Cell::new(None));
        let output_fullscreen_was_cb = Rc::clone(&output_fullscreen_was);
        let output_maximize_requested_cb = Rc::clone(&output_maximize_requested);
        let output_restoring_cb = Rc::clone(&output_restoring);
        let output_saved_geometry_cb = Rc::clone(&output_saved_geometry);
        timer.start(TimerMode::Repeated, Duration::from_millis(16), move || {
            let (Some(ui), Some(out)) = (w.upgrade(), o.upgrade()) else { return };
            let mut visible = false;
            if let Ok(mut a) = app.try_borrow_mut() {
                visible = a.frame(&ui, &out);
                a.sync_screen_outputs(&ui, &out, &mut screen_outputs);
            }
            // The output window's maximize button (green zoom / double-click) means fullscreen.
            // Remember the windowed frame instead, so Esc or F can restore it after macOS'
            // native fullscreen animation.
            let window = out.window();
            let fullscreen = window.is_fullscreen();
            if output_fullscreen_was_cb.get() && !fullscreen && !output_maximize_requested_cb.get() {
                eprintln!("openVJ: output fullscreen off");
                keep_output_on_top(&out);
                output_restoring_cb.set(true);
                restore_output_geometry(o.clone(), output_saved_geometry_cb.get(), Rc::clone(&output_restoring_cb));
            }
            output_fullscreen_was_cb.set(fullscreen);
            if fullscreen {
                output_maximize_requested_cb.set(false);
            } else if !output_restoring_cb.get() && window.is_maximized() {
                if !output_maximize_requested_cb.get() {
                    eprintln!("openVJ: output maximize -> fullscreen");
                    output_maximize_requested_cb.set(true);
                }
                window.set_fullscreen(true);
            } else if !output_restoring_cb.get() && !window.is_maximized() {
                if let Some(frame) = output_geometry(&out) {
                    output_saved_geometry_cb.set(Some(frame));
                }
            }
            // Nothing on screen (editor and output hidden, no Syphon receiver): 10 fps is
            // plenty for the clock and the bridge. A shown window uses the chosen profile.
            let want = if visible { (1000 / fps_target.get().max(15)) as u64 } else { 100 };
            if want != interval_ms {
                ticker.set_interval(Duration::from_millis(want));
                interval_ms = want;
            }
            frame_count += 1;
            // Debug aid: OPENVJ_SNAPSHOT=out.png saves a screenshot of the window after ~2 s and quits.
            if let Some(path) = snapshot.as_ref().filter(|_| frame_count == 120) {
                match ui.window().take_snapshot() {
                    Ok(buf) => {
                        let (w, h) = (buf.width(), buf.height());
                        if let Err(e) = openvj_media::save_png(path, w, h, buf.as_bytes().to_vec()) {
                            eprintln!("openVJ: snapshot failed: {e:#}");
                        }
                    }
                    Err(e) => eprintln!("openVJ: snapshot failed: {e}"),
                }
                let _ = slint::quit_event_loop();
            }
        });
    }

    // Debug aid: force the adaptive render scale, to check the resize path without a slow
    // generator. `OPENVJ_SCALE_TEST=0.25`.
    if let Ok(scale) = std::env::var("OPENVJ_SCALE_TEST")
        && let Ok(scale) = scale.parse::<f32>()
    {
        let app = app.clone();
        Timer::single_shot(Duration::from_secs(10), move || {
            if let Ok(mut a) = app.try_borrow_mut() {
                eprintln!("openVJ: test render scale {scale}");
                a.test_render_scale(scale);
            }
        });
    }

    // Debug aid: simulate a video drop in openVJ's grid (the audio pairing handshake) without
    // the mouse. `OPENVJ_PAIR_TEST=layer:col=/path/to/clip.mp4`.
    if let Ok(spec) = std::env::var("OPENVJ_PAIR_TEST")
        && let Some((cell, path)) = spec.split_once('=')
        && let Some((layer, col)) = cell.split_once(':')
        && let (Ok(layer), Ok(col)) = (layer.parse::<usize>(), col.parse::<usize>())
    {
        let path = path.to_owned();
        let app = app.clone();
        Timer::single_shot(Duration::from_secs(14), move || {
            if let Ok(mut a) = app.try_borrow_mut() {
                eprintln!("openVJ: test pair {layer}:{col} {path}");
                a.test_place_user(layer, col, std::path::Path::new(&path));
            }
        });
    }

    // Debug aid: simulate an openVJ clip click (the reverse Nota launch) without the mouse.
    if let Ok(spec) = std::env::var("OPENVJ_CLICK_TEST")
        && let Some((layer, col)) = spec.split_once(':')
        && let (Ok(layer), Ok(col)) = (layer.parse::<usize>(), col.parse::<usize>())
    {
        let app = app.clone();
        Timer::single_shot(Duration::from_secs(12), move || {
            if let Ok(mut a) = app.try_borrow_mut() {
                eprintln!("openVJ: test click {layer}:{col}");
                a.cell_clicked(layer, col);
            }
        });
    }

    // Nota starts the engine as a background visual backend: its editor window stays hidden
    // until View ▸ OpenVJ asks for it. Running openVJ by hand still shows the editor.
    let ui_hidden = std::env::var_os("SYNTETIKA_UI_HIDDEN").is_some() && std::env::var_os("OPENVJ_SNAPSHOT").is_none();
    if !ui_hidden {
        ui.show()?;
        app.borrow_mut().ui_shown(true);
        ui.invoke_focus_keys();
    }
    // Debug aid: open a settings page for screenshots. `OPENVJ_SETTINGS_TEST=2`.
    if let Ok(page) = std::env::var("OPENVJ_SETTINGS_TEST")
        && let Ok(page) = page.parse::<i32>()
    {
        ui.set_settings_open(true);
        ui.set_settings_page(page);
    }
    if ui_hidden {
        // Hosted engine: the editor is hidden and the output window may be the only visible
        // one. Closing it must hide the picture, not end the daemon (Slint's default loop
        // exits when no window is visible), or Nota would restart the engine and reload an
        // older composition — losing visual edits that were not saved yet.
        slint::run_event_loop_until_quit()?;
    } else {
        slint::run_event_loop()?;
    }
    app.borrow_mut().library.save_now();
    Ok(())
}
