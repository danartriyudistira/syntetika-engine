// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Emergency escape for the projector output. A fullscreen, always-on-top output window can
// cover the desktop; if the host UI is behind it, the normal Esc/F handlers only work while
// that window has focus. This registers a Windows global hotkey (Ctrl+Alt+Shift+Esc) that
// always asks the event loop to hide the output and leave fullscreen.

use std::sync::atomic::{AtomicBool, Ordering};

static REQUESTED: AtomicBool = AtomicBool::new(false);

/// True once after the user pressed the emergency hotkey.
pub fn take_request() -> bool {
    REQUESTED.swap(false, Ordering::SeqCst)
}

#[cfg(target_os = "windows")]
pub fn install() {
    use std::ptr;

    type Hwnd = *mut core::ffi::c_void;

    #[repr(C)]
    struct Point {
        x: i32,
        y: i32,
    }

    #[repr(C)]
    struct Msg {
        hwnd: Hwnd,
        message: u32,
        wparam: usize,
        lparam: isize,
        time: u32,
        pt: Point,
    }

    const MOD_ALT: u32 = 0x0001;
    const MOD_CONTROL: u32 = 0x0002;
    const MOD_SHIFT: u32 = 0x0004;
    const MOD_NOREPEAT: u32 = 0x4000;
    const WM_HOTKEY: u32 = 0x0312;
    const VK_ESCAPE: u32 = 0x1B;
    const VK_F12: u32 = 0x7B;
    const PM_NOREMOVE: u32 = 0x0000;

    unsafe extern "system" {
        fn RegisterHotKey(hwnd: Hwnd, id: i32, modifiers: u32, vk: u32) -> i32;
        fn UnregisterHotKey(hwnd: Hwnd, id: i32) -> i32;
        fn PeekMessageW(msg: *mut Msg, hwnd: Hwnd, min: u32, max: u32, remove: u32) -> i32;
        fn GetMessageW(msg: *mut Msg, hwnd: Hwnd, min: u32, max: u32) -> i32;
    }

    std::thread::spawn(move || unsafe {
        // RegisterHotKey posts to the calling thread's queue; make sure it exists first.
        let mut msg = Msg {
            hwnd: ptr::null_mut(),
            message: 0,
            wparam: 0,
            lparam: 0,
            time: 0,
            pt: Point { x: 0, y: 0 },
        };
        PeekMessageW(&mut msg, ptr::null_mut(), 0, 0, PM_NOREMOVE);

        let id = 0x5359; // "SY"
        let modifiers = MOD_CONTROL | MOD_ALT | MOD_SHIFT | MOD_NOREPEAT;
        let mut key = VK_ESCAPE;
        if RegisterHotKey(ptr::null_mut(), id, modifiers, key) == 0 {
            // Some keyboard tools already own Ctrl+Alt+Shift+Esc; keep a second escape hatch.
            key = VK_F12;
            if RegisterHotKey(ptr::null_mut(), id, modifiers, key) == 0 {
                eprintln!("openVJ: emergency hotkey unavailable (Ctrl+Alt+Shift+Esc/F12 in use)");
                return;
            }
        }
        eprintln!(
            "openVJ: emergency hotkey {} hides the output",
            if key == VK_ESCAPE { "Ctrl+Alt+Shift+Esc" } else { "Ctrl+Alt+Shift+F12" }
        );

        loop {
            let result = GetMessageW(&mut msg, ptr::null_mut(), 0, 0);
            if result <= 0 {
                break;
            }
            if msg.message == WM_HOTKEY && msg.wparam == id as usize {
                REQUESTED.store(true, Ordering::SeqCst);
            }
        }
        UnregisterHotKey(ptr::null_mut(), id);
    });
}

#[cfg(not(target_os = "windows"))]
pub fn install() {}
