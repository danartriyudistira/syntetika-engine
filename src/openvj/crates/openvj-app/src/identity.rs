//! Product identity.
//!
//! A standalone build is **Syntetika Visual** with its own settings, cache and Documents
//! folders. The combined product sets `SYNTETIKA_PRODUCT=1` and keeps the historical
//! "Syntetika Engine" / openVJ locations, so existing installs do not move.

use std::path::PathBuf;

/// True when the combined product hosts this build.
pub fn is_product() -> bool {
    std::env::var_os("SYNTETIKA_PRODUCT")
        .is_some_and(|v| !matches!(v.to_str(), Some("0" | "false" | "no")))
}

/// The name other apps see (Spout, MIDI, macOS bundle).
pub fn app_name() -> &'static str {
    if is_product() { "Syntetika Engine" } else { "Syntetika Visual" }
}

/// Per-user settings folder.
pub fn config_dir() -> Option<PathBuf> {
    let home = std::env::var_os("HOME").map(PathBuf::from);
    if cfg!(target_os = "macos") {
        let base = home.clone()?.join("Library/Application Support");
        Some(base.join(if is_product() { "openVJ" } else { "Syntetika Visual" }))
    } else if cfg!(windows) {
        let base = PathBuf::from(std::env::var_os("APPDATA")?);
        if is_product() {
            Some(base.join("Syntetika Engine").join("visual"))
        } else {
            Some(base.join("Syntetika Visual"))
        }
    } else {
        let base = std::env::var_os("XDG_CONFIG_HOME")
            .map(PathBuf::from)
            .or_else(|| home.map(|h| h.join(".config")))?;
        Some(base.join(if is_product() { "openvj" } else { "syntetika-visual" }))
    }
}

/// Per-machine cache folder (thumbnails, media cache).
pub fn cache_dir() -> Option<PathBuf> {
    let home = std::env::var_os("HOME").map(PathBuf::from);
    if cfg!(target_os = "macos") {
        let base = home.clone()?.join("Library/Caches");
        Some(base.join(if is_product() { "openVJ" } else { "Syntetika Visual" }))
    } else if cfg!(windows) {
        let base = PathBuf::from(std::env::var_os("LOCALAPPDATA")?);
        if is_product() {
            Some(base.join("Syntetika Engine").join("Cache"))
        } else {
            Some(base.join("Syntetika Visual").join("Cache"))
        }
    } else {
        let base = std::env::var_os("XDG_CACHE_HOME")
            .map(PathBuf::from)
            .or_else(|| home.map(|h| h.join(".cache")))?;
        Some(base.join(if is_product() { "openvj" } else { "syntetika-visual" }))
    }
}

/// The user content root (`Effects`, `MilkDrop`, `Presets`, `Playlists`).
/// The product keeps openVJ's `~/Documents/openVJ`.
pub fn documents_dir() -> Option<PathBuf> {
    let home = std::env::var_os("HOME")
        .or_else(|| std::env::var_os("USERPROFILE"))
        .map(PathBuf::from)?;
    Some(home.join("Documents").join(if is_product() { "openVJ" } else { "Syntetika Visual" }))
}
