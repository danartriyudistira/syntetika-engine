// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Local offscreen performance check (not a CI gate). Renders a composition of generator
// layers at a few sizes and waits for the GPU after each frame, so the wall time includes
// real GPU work. Run: cargo run --release -p openvj-render --example bench

use std::time::Instant;

use openvj_core::{ClipSource, Composition, GeneratorKind, ModInputs};
use openvj_render::{Engine, wgpu};

fn engine(w: u32, h: u32) -> Option<(Engine, wgpu::Device)> {
    let instance = wgpu::Instance::new(wgpu::InstanceDescriptor::new_without_display_handle_from_env());
    let adapter = pollster::block_on(instance.request_adapter(&wgpu::RequestAdapterOptions::default())).ok()?;
    let (device, queue) = pollster::block_on(adapter.request_device(&wgpu::DeviceDescriptor {
        required_limits: wgpu::Limits::downlevel_webgl2_defaults().using_resolution(adapter.limits()),
        ..Default::default()
    }))
    .ok()?;
    Some((Engine::new(device.clone(), queue, w, h), device))
}

fn bench(label: &str, w: u32, h: u32, layers: usize, look: bool, preview: bool) {
    let Some((mut e, device)) = engine(w, h) else {
        println!("{label}: no GPU");
        return;
    };
    let mut comp = Composition::new(w, h, layers, 1);
    let kinds = [
        GeneratorKind::Plasma,
        GeneratorKind::Tunnel,
        GeneratorKind::Noise,
        GeneratorKind::Kaleido,
        GeneratorKind::Rings,
        GeneratorKind::Bars,
        GeneratorKind::Gradient,
        GeneratorKind::Checker,
    ];
    let mut first = None;
    for l in 0..layers {
        let id = comp.set_clip(l, 0, ClipSource::Generator { kind: kinds[l % kinds.len()] }).unwrap();
        first.get_or_insert(id);
        if look {
            comp.layers[l].look = openvj_core::default_look();
            comp.layers[l].look.param_mut("brightness").unwrap().value = 1.0;
        }
        comp.trigger(l, 0, 0.0);
    }
    let mut inputs = ModInputs::default();
    inputs.overall.level = 0.5;
    for i in 0..10 {
        e.render(&comp, i as f64 / 60.0, &inputs, if preview { first } else { None });
        let _ = device.poll(wgpu::PollType::wait_indefinitely());
    }
    let n = 120;
    let start = Instant::now();
    let mut cpu = 0.0;
    for i in 0..n {
        inputs.beat = i as f64 / 60.0 * 2.0;
        let t = Instant::now();
        e.render(&comp, (10 + i) as f64 / 60.0, &inputs, if preview { first } else { None });
        cpu += t.elapsed().as_secs_f64();
        let _ = device.poll(wgpu::PollType::wait_indefinitely());
    }
    let ms = start.elapsed().as_secs_f64() * 1000.0 / n as f64;
    println!(
        "{label:30} {ms:7.2} ms/frame  {:6.1} fps  cpu={:5.2} ms gpu={:5.2} ms passes={}",
        1000.0 / ms,
        cpu * 1000.0 / n as f64,
        e.gpu_ms(),
        e.last_pass_count()
    );
}

fn main() {
    bench("720p 1 layer", 1280, 720, 1, false, false);
    bench("720p 8 layers", 1280, 720, 8, false, false);
    bench("720p 8 layers + look", 1280, 720, 8, true, false);
    bench("720p 8 layers + look + preview", 1280, 720, 8, true, true);
    bench("1080p 8 layers", 1920, 1080, 8, false, false);
    bench("1080p 8 layers + look", 1920, 1080, 8, true, false);
    bench("1080p 8 layers + look + preview", 1920, 1080, 8, true, true);
    bench("4K 8 layers + look", 3840, 2160, 8, true, false);
    bench("4K 8 layers + look + preview", 3840, 2160, 8, true, true);
}
