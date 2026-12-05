//! Where user content lives: effects, MilkDrop presets, saved presets and playlists.
//!
//! The default is `~/Documents/openVJ`, openVJ's historical location. A front end that
//! ships under another name calls [`set_user_root`] once at startup so its content stays
//! separate from a stock openVJ install and from the combined product.

use std::path::PathBuf;
use std::sync::OnceLock;

static USER_ROOT: OnceLock<PathBuf> = OnceLock::new();

/// Overrides the user content root. Call once, before any folder is scanned.
pub fn set_user_root(dir: PathBuf) {
    let _ = USER_ROOT.set(dir);
}

/// The user content root: the one set with [`set_user_root`], else `~/Documents/openVJ`.
pub fn user_root() -> Option<PathBuf> {
    if let Some(dir) = USER_ROOT.get() {
        return Some(dir.clone());
    }
    let home = std::env::var_os("HOME").or_else(|| std::env::var_os("USERPROFILE"))?;
    Some(PathBuf::from(home).join("Documents").join("openVJ"))
}
