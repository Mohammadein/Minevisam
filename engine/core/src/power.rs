//! Windows moves a process with no window in front to the slow cores after a few seconds, which makes live text lag.
//! Dictation runs while another app is in front, so ask for full speed as long as it lasts.

#[repr(C)]
struct Throttling {
    version: u32,
    control: u32,
    state: u32,
}

#[link(name = "kernel32")]
unsafe extern "system" {
    fn GetCurrentProcess() -> isize;
    fn SetProcessInformation(process: isize, class: i32, info: *const Throttling, size: u32) -> i32;
}

const PROCESS_POWER_THROTTLING: i32 = 4;
const EXECUTION_SPEED: u32 = 1;

/// `on`: never throttle this process; off: Windows decides again.
pub fn full_speed(on: bool) -> bool {
    let t = Throttling { version: 1, control: if on { EXECUTION_SPEED } else { 0 }, state: 0 };
    unsafe { SetProcessInformation(GetCurrentProcess(), PROCESS_POWER_THROTTLING, &t, size_of::<Throttling>() as u32) != 0 }
}
