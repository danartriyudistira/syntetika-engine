//! Windows keeps the "file already exists, replace?" confirmation of the native Save
//! dialog hidden in some window arrangements (it is created with WS_VISIBLE cleared).
//! While a dialog is open, this watcher makes any hidden dialog owned by our process
//! visible and topmost, so Save can finish instead of looking frozen.

use std::ffi::c_void;
use std::sync::Arc;
use std::sync::atomic::{AtomicBool, Ordering};
use std::thread::{self, JoinHandle};
use std::time::Duration;

type Hwnd = *mut c_void;
type Lparam = isize;

const SW_SHOW: i32 = 5;
const SWP_NOSIZE: u32 = 0x0001;
const SWP_NOMOVE: u32 = 0x0002;
const SWP_SHOWWINDOW: u32 = 0x0040;
const HWND_TOPMOST: Hwnd = -1isize as Hwnd;

#[link(name = "user32")]
unsafe extern "system" {
    fn EnumWindows(cb: unsafe extern "system" fn(Hwnd, Lparam) -> i32, lparam: Lparam) -> i32;
    fn GetWindowThreadProcessId(hwnd: Hwnd, pid: *mut u32) -> u32;
    fn IsWindowVisible(hwnd: Hwnd) -> i32;
    fn GetClassNameW(hwnd: Hwnd, buf: *mut u16, count: i32) -> i32;
    fn ShowWindow(hwnd: Hwnd, cmd: i32) -> i32;
    fn SetWindowPos(hwnd: Hwnd, after: Hwnd, x: i32, y: i32, cx: i32, cy: i32, flags: u32) -> i32;
    fn SetForegroundWindow(hwnd: Hwnd) -> i32;
}

/// Keeps one watcher alive for the duration of a native file dialog.
pub struct Watcher {
    stop: Arc<AtomicBool>,
    thread: Option<JoinHandle<()>>,
}

impl Watcher {
    pub fn start() -> Self {
        let stop = Arc::new(AtomicBool::new(false));
        let running = Arc::clone(&stop);
        let thread = thread::Builder::new()
            .name("file-dialog-watch".into())
            .spawn(move || {
                let pid = std::process::id();
                while !running.load(Ordering::Relaxed) {
                    unsafe { reveal_hidden_dialogs(pid) };
                    thread::sleep(Duration::from_millis(80));
                }
            })
            .ok();
        Self { stop, thread }
    }
}

impl Drop for Watcher {
    fn drop(&mut self) {
        self.stop.store(true, Ordering::Relaxed);
        if let Some(thread) = self.thread.take() {
            let _ = thread.join();
        }
    }
}

unsafe fn reveal_hidden_dialogs(pid: u32) {
    unsafe {
        EnumWindows(reveal_one, pid as Lparam);
    }
}

unsafe extern "system" fn reveal_one(hwnd: Hwnd, lparam: Lparam) -> i32 {
    unsafe {
        let mut owner = 0u32;
        GetWindowThreadProcessId(hwnd, &mut owner);
        if owner != lparam as u32 || IsWindowVisible(hwnd) != 0 {
            return 1;
        }
        // Common dialogs and their confirmations are #32770. Other hidden windows of this
        // process (the output and mapping windows) have custom classes and are left alone.
        let mut class = [0u16; 64];
        let n = GetClassNameW(hwnd, class.as_mut_ptr(), class.len() as i32);
        if n <= 0 {
            return 1;
        }
        let class = String::from_utf16_lossy(&class[..n as usize]);
        if class != "#32770" {
            return 1;
        }
        ShowWindow(hwnd, SW_SHOW);
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
        SetForegroundWindow(hwnd);
        1
    }
}
