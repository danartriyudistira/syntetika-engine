//! `.syntetika` project container for the standalone visual engine.
//!
//! A project is a ZIP with `.package/manifest.json` and `visuals/composition.json`. The
//! visual app owns the visual section; audio sections are preserved when a `performance`
//! project is opened and saved. See `syntetika-bridge/project/format.md`.

use std::collections::{BTreeMap, HashSet};
use std::fs::{self, File};
use std::io::{Read, Write};
use std::path::{Component, Path, PathBuf};

use serde_json::{Value, json};
use sha2::{Digest, Sha256};
use uuid::Uuid;
use zip::write::SimpleFileOptions;
use zip::{CompressionMethod, ZipArchive, ZipWriter};

use openvj_core::Composition;

pub const EXTENSION: &str = "syntetika";
const MANIFEST: &str = ".package/manifest.json";
const COMPOSITION: &str = "visuals/composition.json";
const LAYOUT: &str = "visuals/layout.json";
const MEDIA_PREFIX: &str = "visuals/media/";

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum ProjectKind {
    Visual,
    Performance,
}

impl ProjectKind {
    pub fn as_str(self) -> &'static str {
        match self {
            Self::Visual => "visual",
            Self::Performance => "performance",
        }
    }
}

/// The bits the visual app must keep when it saves a project.
#[derive(Debug)]
pub struct ProjectState {
    pub manifest: Value,
    pub layout: Option<Value>,
    pub kind: ProjectKind,
    /// Where `visuals/media` was extracted for the current session.
    pub media_cache: Option<PathBuf>,
    /// The `.syntetika` this state came from, if any.
    pub source: Option<PathBuf>,
}

pub fn is_project(path: &Path) -> bool {
    path.extension().is_some_and(|e| e.eq_ignore_ascii_case(EXTENSION))
}

pub fn new_state() -> ProjectState {
    let id = Uuid::new_v4().to_string();
    ProjectState {
        manifest: json!({
            "format": "syntetika-project",
            "formatVersion": 2,
            "kind": "visual",
            "createdBy": { "app": "syntetika-visual", "version": env!("CARGO_PKG_VERSION") },
            "savedAt": now_iso(),
            "ids": { "visual": id },
            "compatibility": { "minReader": 2 }
        }),
        layout: None,
        kind: ProjectKind::Visual,
        media_cache: None,
        source: None,
    }
}

/// Loads a visual or performance project. Audio-only projects are refused.
pub fn load(path: &Path) -> Result<(Composition, ProjectState), String> {
    let file = File::open(path).map_err(|e| format!("can't open {}: {e}", path.display()))?;
    let mut zip = ZipArchive::new(file).map_err(|e| format!("not a .syntetika zip: {e}"))?;
    let names: HashSet<String> = zip.file_names().map(str::to_owned).collect();

    let manifest_text =
        read_text(&mut zip, MANIFEST).ok_or_else(|| "the project has no .package/manifest.json".to_string())?;
    let manifest: Value = serde_json::from_str(&manifest_text).map_err(|e| format!("bad manifest: {e}"))?;
    let kind = project_kind(&manifest, &names)?;

    let composition_text =
        read_text(&mut zip, COMPOSITION).ok_or_else(|| "the project has no visuals/composition.json".to_string())?;
    let cache = media_cache_dir(path);
    if cache.exists() {
        fs::remove_dir_all(&cache).map_err(|e| format!("can't clear media cache {}: {e}", cache.display()))?;
    }
    fs::create_dir_all(&cache).map_err(|e| format!("can't create media cache {}: {e}", cache.display()))?;
    extract_media(&mut zip, &cache)?;

    let mut value: Value = serde_json::from_str(&composition_text).map_err(|e| format!("bad composition: {e}"))?;
    let media_dir = cache.to_string_lossy().to_string();
    crate::viz::paths_absolute(&mut value, &media_dir);
    let comp = Composition::from_json(&value.to_string())?;

    let layout = read_text(&mut zip, LAYOUT).and_then(|s| serde_json::from_str::<Value>(&s).ok());

    Ok((comp, ProjectState { manifest, layout, kind, media_cache: Some(cache), source: Some(path.to_owned()) }))
}

/// Reads only the container metadata of an existing project, so Save As can preserve the
/// sections the visual app does not own (audio, samples, history) instead of dropping them.
pub fn inspect(path: &Path) -> Result<ProjectState, String> {
    let file = File::open(path).map_err(|e| format!("can't open {}: {e}", path.display()))?;
    let mut zip = ZipArchive::new(file).map_err(|e| format!("not a .syntetika zip: {e}"))?;
    let names: HashSet<String> = zip.file_names().map(str::to_owned).collect();
    let manifest_text =
        read_text(&mut zip, MANIFEST).ok_or_else(|| "the project has no .package/manifest.json".to_string())?;
    let manifest: Value = serde_json::from_str(&manifest_text).map_err(|e| format!("bad manifest: {e}"))?;
    let kind = project_kind(&manifest, &names)?;
    let layout = read_text(&mut zip, LAYOUT).and_then(|s| serde_json::from_str::<Value>(&s).ok());
    Ok(ProjectState { manifest, layout, kind, media_cache: None, source: Some(path.to_owned()) })
}

/// Saves the visual section and preserves every entry the visual app does not own.
pub fn save(path: &Path, comp: &Composition, state: &mut ProjectState) -> Result<(), String> {
    let mut value = serde_json::to_value(comp).map_err(|e| format!("can't serialize composition: {e}"))?;
    let mut media: BTreeMap<String, PathBuf> = BTreeMap::new();
    let mut missing = Vec::new();
    rewrite_media(&mut value, state.media_cache.as_deref(), &mut media, &mut missing);
    if !missing.is_empty() {
        missing.sort();
        missing.dedup();
        return Err(format!("missing media: {}", missing.join(", ")));
    }
    let composition = serde_json::to_string_pretty(&value).map_err(|e| format!("can't serialize composition: {e}"))?;
    let layout = state.layout.clone().unwrap_or_else(|| default_layout(comp));
    let manifest = updated_manifest(state);
    let manifest_text =
        serde_json::to_string_pretty(&manifest).map_err(|e| format!("can't serialize manifest: {e}"))?;

    let parent = path.parent().unwrap_or_else(|| Path::new("."));
    fs::create_dir_all(parent).map_err(|e| format!("can't create {}: {e}", parent.display()))?;
    let file_name = path.file_name().and_then(|n| n.to_str()).unwrap_or("project");
    let tmp = parent.join(format!(".{file_name}.tmp-{}", std::process::id()));
    let _ = fs::remove_file(&tmp);

    let result = (|| -> Result<(), String> {
        let file = File::create(&tmp).map_err(|e| format!("can't create {}: {e}", tmp.display()))?;
        let mut zip = ZipWriter::new(file);
        let options = SimpleFileOptions::default().compression_method(CompressionMethod::Deflated);

        // Keep everything that is not the visual section: audio, samples, history, imports.
        if let Some(source) = &state.source
            && let Ok(source_file) = File::open(source)
            && let Ok(mut source_zip) = ZipArchive::new(source_file)
        {
            for i in 0..source_zip.len() {
                let mut entry = source_zip.by_index(i).map_err(|e| format!("can't read source entry {i}: {e}"))?;
                let Some(name) = entry.enclosed_name() else { continue };
                let name = name.to_string_lossy().replace('\\', "/");
                if owned(&name) {
                    continue;
                }
                zip.start_file(name.as_str(), options).map_err(|e| format!("can't write {name}: {e}"))?;
                std::io::copy(&mut entry, &mut zip).map_err(|e| format!("can't copy {name}: {e}"))?;
            }
        }

        write_text(&mut zip, MANIFEST, &manifest_text, options)?;
        write_text(&mut zip, COMPOSITION, &composition, options)?;
        write_text(&mut zip, LAYOUT, &serde_json::to_string_pretty(&layout).map_err(|e| e.to_string())?, options)?;
        for (name, source) in &media {
            let entry = format!("{MEDIA_PREFIX}{name}");
            zip.start_file(entry.as_str(), options).map_err(|e| format!("can't write {entry}: {e}"))?;
            let mut input = File::open(source).map_err(|e| format!("can't read media {}: {e}", source.display()))?;
            std::io::copy(&mut input, &mut zip).map_err(|e| format!("can't copy media {}: {e}", source.display()))?;
        }
        zip.finish().map_err(|e| format!("can't finish project: {e}"))?;
        Ok(())
    })();

    if let Err(e) = result {
        let _ = fs::remove_file(&tmp);
        return Err(e);
    }
    #[cfg(windows)]
    if path.exists() {
        fs::remove_file(path).map_err(|e| format!("can't replace {}: {e}", path.display()))?;
    }
    fs::rename(&tmp, path).map_err(|e| {
        let _ = fs::remove_file(&tmp);
        format!("can't replace {}: {e}", path.display())
    })?;

    state.manifest = manifest;
    state.layout = Some(layout);
    state.source = Some(path.to_owned());
    Ok(())
}

fn project_kind(manifest: &Value, names: &HashSet<String>) -> Result<ProjectKind, String> {
    if let Some(kind) = manifest.get("kind").and_then(Value::as_str) {
        return match kind {
            "visual" => Ok(ProjectKind::Visual),
            "performance" => Ok(ProjectKind::Performance),
            "audio" => Err("this is an audio-only project; the visual engine can't open it".to_string()),
            other => Err(format!("unknown project kind '{other}'")),
        };
    }
    // Version 1 had no kind: infer it from the sections.
    let audio = names.contains("project.json");
    let visual = names.contains(COMPOSITION);
    match (audio, visual) {
        (true, true) => Ok(ProjectKind::Performance),
        (false, true) => Ok(ProjectKind::Visual),
        (true, false) => Err("this is an audio-only project; the visual engine can't open it".to_string()),
        (false, false) => Err("the project has neither an audio nor a visual section".to_string()),
    }
}

fn updated_manifest(state: &ProjectState) -> Value {
    let mut manifest = state.manifest.clone();
    if !manifest.is_object() {
        manifest = json!({});
    }
    let obj = manifest.as_object_mut().expect("object");
    obj.insert("format".into(), json!("syntetika-project"));
    obj.insert("formatVersion".into(), json!(2));
    obj.insert("kind".into(), json!(state.kind.as_str()));
    obj.insert("createdBy".into(), json!({ "app": "syntetika-visual", "version": env!("CARGO_PKG_VERSION") }));
    obj.insert("savedAt".into(), json!(now_iso()));
    obj.insert("compatibility".into(), json!({ "minReader": 2 }));
    let ids = obj.entry("ids").or_insert_with(|| json!({}));
    if !ids.is_object() {
        *ids = json!({});
    }
    let ids = ids.as_object_mut().expect("ids object");
    if state.kind == ProjectKind::Visual {
        ids.entry("visual").or_insert_with(|| json!(Uuid::new_v4().to_string()));
    } else {
        ids.entry("visual").or_insert_with(|| json!(Uuid::new_v4().to_string()));
        ids.entry("audio").or_insert_with(|| json!(Uuid::new_v4().to_string()));
        ids.entry("performance").or_insert_with(|| json!(Uuid::new_v4().to_string()));
    }
    manifest
}

fn default_layout(comp: &Composition) -> Value {
    let decks: Vec<Value> = if comp.decks.is_empty() {
        vec![json!({ "name": "Deck 1", "scenes": comp.columns.len() })]
    } else {
        comp.decks.iter().map(|d| json!({ "name": d.name, "scenes": d.columns.len() })).collect()
    };
    json!({ "t": "layout", "v": 2, "decks": decks, "tracks": [] })
}

fn owned(name: &str) -> bool {
    name == MANIFEST || name == COMPOSITION || name == LAYOUT || name.starts_with(MEDIA_PREFIX)
}

fn read_text(zip: &mut ZipArchive<File>, name: &str) -> Option<String> {
    let mut entry = zip.by_name(name).ok()?;
    let mut text = String::new();
    entry.read_to_string(&mut text).ok()?;
    Some(text)
}

fn write_text(zip: &mut ZipWriter<File>, name: &str, text: &str, options: SimpleFileOptions) -> Result<(), String> {
    zip.start_file(name, options).map_err(|e| format!("can't write {name}: {e}"))?;
    zip.write_all(text.as_bytes()).map_err(|e| format!("can't write {name}: {e}"))
}

fn extract_media(zip: &mut ZipArchive<File>, cache: &Path) -> Result<(), String> {
    for i in 0..zip.len() {
        let mut entry = zip.by_index(i).map_err(|e| format!("can't read entry {i}: {e}"))?;
        if !entry.is_file() {
            continue;
        }
        let Some(name) = entry.enclosed_name() else { continue };
        if !name.starts_with(MEDIA_PREFIX) {
            continue;
        }
        let Some(rel) = name.strip_prefix(MEDIA_PREFIX).ok() else { continue };
        if rel.as_os_str().is_empty() || !rel.components().all(|c| matches!(c, Component::Normal(_))) {
            continue;
        }
        let out = cache.join(rel);
        if let Some(parent) = out.parent() {
            fs::create_dir_all(parent).map_err(|e| format!("can't create {}: {e}", parent.display()))?;
        }
        let mut file = File::create(&out).map_err(|e| format!("can't write {}: {e}", out.display()))?;
        std::io::copy(&mut entry, &mut file).map_err(|e| format!("can't copy {}: {e}", out.display()))?;
    }
    Ok(())
}

fn rewrite_media(
    value: &mut Value,
    cache: Option<&Path>,
    media: &mut BTreeMap<String, PathBuf>,
    missing: &mut Vec<String>,
) {
    match value {
        Value::Object(map) => {
            for (key, child) in map.iter_mut() {
                if key == "path" {
                    if let Value::String(path) = child {
                        rewrite_path(path, cache, media, missing);
                    }
                } else {
                    rewrite_media(child, cache, media, missing);
                }
            }
        }
        Value::Array(items) => {
            for child in items {
                rewrite_media(child, cache, media, missing);
            }
        }
        _ => {}
    }
}

fn rewrite_path(
    path: &mut String,
    cache: Option<&Path>,
    media: &mut BTreeMap<String, PathBuf>,
    missing: &mut Vec<String>,
) {
    let source = if let Some(rest) = path.strip_prefix("media/") {
        cache.map(|dir| dir.join(rest))
    } else {
        Some(PathBuf::from(&*path))
    };
    let Some(source) = source else {
        missing.push(path.clone());
        return;
    };
    if !source.is_file() {
        missing.push(path.clone());
        return;
    }
    let Ok(hash) = sha256_file(&source) else {
        missing.push(path.clone());
        return;
    };
    let ext = source
        .extension()
        .and_then(|e| e.to_str())
        .map(|e| e.to_ascii_lowercase())
        .unwrap_or_else(|| "bin".to_string());
    let name = format!("{hash}.{ext}");
    media.entry(name.clone()).or_insert_with(|| source.clone());
    *path = format!("media/{name}");
}

fn sha256_file(path: &Path) -> Result<String, String> {
    let mut file = File::open(path).map_err(|e| e.to_string())?;
    let mut digest = Sha256::new();
    let mut buffer = [0u8; 64 * 1024];
    loop {
        let read = file.read(&mut buffer).map_err(|e| e.to_string())?;
        if read == 0 {
            break;
        }
        digest.update(&buffer[..read]);
    }
    Ok(hex::encode(digest.finalize()))
}

fn media_cache_dir(project: &Path) -> PathBuf {
    let key = sha256_bytes(project.to_string_lossy().as_bytes());
    cache_root().join(format!("media-{}", &key[..16]))
}

fn sha256_bytes(bytes: &[u8]) -> String {
    let mut digest = Sha256::new();
    digest.update(bytes);
    hex::encode(digest.finalize())
}

fn cache_root() -> PathBuf {
    crate::identity::cache_dir()
        .map(|dir| dir.join("media-cache"))
        .unwrap_or_else(|| std::env::temp_dir().join("syntetika-visual-media"))
}

fn now_iso() -> String {
    chrono::Local::now().to_rfc3339_opts(chrono::SecondsFormat::Secs, true)
}

#[cfg(test)]
mod tests {
    use super::*;
    use openvj_core::{ClipSource, GeneratorKind, LaunchQuantize, PlaybackDirection};

    #[test]
    fn clip_transport_survives_project_roundtrip() {
        let dir = std::env::temp_dir().join(format!("syntetika-clip-transport-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        fs::create_dir_all(&dir).unwrap();
        let mut comp = Composition::new(64, 36, 1, 1);
        comp.set_clip(0, 0, ClipSource::Generator { kind: GeneratorKind::Plasma }).unwrap();
        comp.launch_quantize = LaunchQuantize::Bar1;
        let clip = comp.clip_mut(0, 0).unwrap();
        clip.direction = PlaybackDirection::Reverse;
        clip.quantize = Some(LaunchQuantize::Beat1);
        clip.opacity = 0.4;
        clip.in_point = Some(0.5);
        clip.out_point = Some(3.0);
        clip.cue_point = Some(1.0);
        let project = dir.join("transport.syntetika");
        let mut state = new_state();
        save(&project, &comp, &mut state).unwrap();
        let (loaded, _) = load(&project).unwrap();
        let clip = loaded.clip(0, 0).unwrap();
        assert_eq!(loaded.launch_quantize, LaunchQuantize::Bar1);
        assert_eq!(clip.direction, PlaybackDirection::Reverse);
        assert_eq!(clip.quantize, Some(LaunchQuantize::Beat1));
        assert!((clip.opacity - 0.4).abs() < 1e-6);
        assert_eq!((clip.in_point, clip.out_point, clip.cue_point), (Some(0.5), Some(3.0), Some(1.0)));
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn saving_over_an_existing_project_replaces_it() {
        let dir = std::env::temp_dir().join(format!("syntetika-replace-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        fs::create_dir_all(&dir).unwrap();
        let project = dir.join("replace.syntetika");
        let mut comp = Composition::new(64, 36, 1, 1);
        comp.set_clip(0, 0, ClipSource::Generator { kind: GeneratorKind::Plasma }).unwrap();
        let mut state = new_state();
        save(&project, &comp, &mut state).unwrap();
        comp.name = "Replaced".into();
        comp.clip_mut(0, 0).unwrap().opacity = 0.25;
        save(&project, &comp, &mut state).unwrap();
        let (loaded, _) = load(&project).unwrap();
        assert_eq!(loaded.name, "Replaced");
        assert!((loaded.clip(0, 0).unwrap().opacity - 0.25).abs() < 1e-6);
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn visual_project_roundtrip_copies_media() {
        let dir = std::env::temp_dir().join(format!("syntetika-visual-project-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        fs::create_dir_all(&dir).unwrap();
        let image = dir.join("poster.png");
        fs::write(&image, b"not really a png").unwrap();

        let mut comp = Composition::default();
        comp.set_clip(0, 0, ClipSource::Image { path: image.clone() }).unwrap();

        let project = dir.join("test.syntetika");
        let mut state = new_state();
        save(&project, &comp, &mut state).unwrap();
        assert!(project.is_file());

        let file = File::open(&project).unwrap();
        let mut zip = ZipArchive::new(file).unwrap();
        assert!(zip.by_name(MANIFEST).is_ok());
        assert!(zip.by_name(COMPOSITION).is_ok());
        assert!(zip.by_name(MEDIA_PREFIX).is_err());
        assert!(zip.file_names().any(|n| n.starts_with(MEDIA_PREFIX)));

        let (loaded, state) = load(&project).unwrap();
        assert_eq!(state.kind, ProjectKind::Visual);
        let clip = loaded.clip(0, 0).unwrap();
        match &clip.source {
            ClipSource::Image { path } => assert!(path.is_file(), "{}", path.display()),
            other => panic!("unexpected source: {other:?}"),
        }
        let _ = fs::remove_dir_all(&dir);
    }

    fn write_test_zip(path: &Path, entries: &[(&str, &[u8])]) {
        let file = File::create(path).unwrap();
        let mut zip = ZipWriter::new(file);
        let options = SimpleFileOptions::default().compression_method(CompressionMethod::Deflated);
        for (name, bytes) in entries {
            zip.start_file(*name, options).unwrap();
            zip.write_all(bytes).unwrap();
        }
        zip.finish().unwrap();
    }

    fn entry_bytes(path: &Path, name: &str) -> Option<Vec<u8>> {
        let file = File::open(path).unwrap();
        let mut zip = ZipArchive::new(file).unwrap();
        let mut entry = zip.by_name(name).ok()?;
        let mut bytes = Vec::new();
        entry.read_to_end(&mut bytes).unwrap();
        Some(bytes)
    }

    #[test]
    fn performance_project_preserves_audio_section() {
        let dir = std::env::temp_dir().join(format!("syntetika-visual-perf-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        fs::create_dir_all(&dir).unwrap();
        let project = dir.join("show.syntetika");
        let composition = Composition::default().to_json().unwrap();
        let manifest = json!({
            "format": "syntetika-project",
            "formatVersion": 2,
            "kind": "performance",
            "createdBy": { "app": "syntetika-engine", "version": "1.0.0" },
            "ids": { "performance": "p-1", "audio": "a-1", "visual": "v-1" }
        });
        let manifest_text = serde_json::to_string(&manifest).unwrap();
        write_test_zip(
            &project,
            &[
                (MANIFEST, manifest_text.as_bytes()),
                ("project.json", br#"{"tracks":[]}"#.as_slice()),
                ("samples/abc.wav", b"audio-bytes".as_slice()),
                ("imports.json", br#"{"imports":[]}"#.as_slice()),
                (COMPOSITION, composition.as_bytes()),
            ],
        );

        let (comp, mut state) = load(&project).unwrap();
        assert_eq!(state.kind, ProjectKind::Performance);
        assert_eq!(inspect(&project).unwrap().kind, ProjectKind::Performance);
        save(&project, &comp, &mut state).unwrap();

        assert_eq!(entry_bytes(&project, "samples/abc.wav").as_deref(), Some(&b"audio-bytes"[..]));
        assert_eq!(entry_bytes(&project, "project.json").as_deref(), Some(&br#"{"tracks":[]}"#[..]));
        assert!(entry_bytes(&project, "imports.json").is_some());

        let saved: Value =
            serde_json::from_str(&String::from_utf8(entry_bytes(&project, MANIFEST).unwrap()).unwrap()).unwrap();
        assert_eq!(saved["kind"], "performance");
        assert_eq!(saved["ids"]["audio"], "a-1");
        assert_eq!(saved["ids"]["visual"], "v-1");
        assert_eq!(saved["ids"]["performance"], "p-1");
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn audio_only_project_is_refused() {
        let dir = std::env::temp_dir().join(format!("syntetika-visual-audio-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        fs::create_dir_all(&dir).unwrap();
        let project = dir.join("song.syntetika");
        let manifest = json!({
            "format": "syntetika-project",
            "formatVersion": 2,
            "kind": "audio",
            "ids": { "audio": "a-1" }
        });
        let manifest_text = serde_json::to_string(&manifest).unwrap();
        write_test_zip(
            &project,
            &[(MANIFEST, manifest_text.as_bytes()), ("project.json", br#"{"tracks":[]}"#.as_slice())],
        );
        let err = load(&project).unwrap_err();
        assert!(err.contains("audio-only"), "{err}");
        assert!(inspect(&project).is_err());
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn media_is_deduplicated_by_content() {
        let dir = std::env::temp_dir().join(format!("syntetika-visual-dedupe-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        fs::create_dir_all(&dir).unwrap();
        let a = dir.join("a.png");
        let b = dir.join("b.png");
        fs::write(&a, b"same-bytes").unwrap();
        fs::write(&b, b"same-bytes").unwrap();
        let mut comp = Composition::default();
        comp.set_clip(0, 0, ClipSource::Image { path: a }).unwrap();
        comp.set_clip(0, 1, ClipSource::Image { path: b }).unwrap();
        let project = dir.join("dedupe.syntetika");
        let mut state = new_state();
        save(&project, &comp, &mut state).unwrap();
        let file = File::open(&project).unwrap();
        let zip = ZipArchive::new(file).unwrap();
        let media: Vec<_> = zip.file_names().filter(|n| n.starts_with(MEDIA_PREFIX)).collect();
        assert_eq!(media.len(), 1, "{media:?}");
        let _ = fs::remove_dir_all(&dir);
    }
}
