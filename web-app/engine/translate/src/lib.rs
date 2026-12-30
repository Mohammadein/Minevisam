//! The translation of the apps for the browser, over plain WebAssembly calls. A file of its own: only who translates
//! downloads it, and the speech engine stays as it is.

#[path = "../../../../engine/core/src/pieces.rs"]
mod pieces;
#[path = "../../../../engine/core/src/translate.rs"]
mod translate;

use translate::Translator;

/// n bytes, 16-byte aligned.
#[unsafe(no_mangle)]
pub extern "C" fn mv_alloc(n: usize) -> *mut u8 {
    // SAFETY: the layout has a nonzero size.
    unsafe { std::alloc::alloc(core::alloc::Layout::from_size_align(n.max(1), 16).unwrap()) }
}

/// # Safety: p came from mv_alloc(n).
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_free(p: *mut u8, n: usize) {
    unsafe { std::alloc::dealloc(p, core::alloc::Layout::from_size_align(n.max(1), 16).unwrap()) }
}

/// The last answer; one thread.
static mut TEXT: String = String::new();

fn say(s: String) {
    unsafe { *(&raw mut TEXT) = s }
}

/// The translation, or why the last mt_load gave null.
#[unsafe(no_mangle)]
pub extern "C" fn mt_text() -> *const u8 {
    unsafe { (&*(&raw const TEXT)).as_ptr() }
}

#[unsafe(no_mangle)]
pub extern "C" fn mt_text_len() -> usize {
    unsafe { (&*(&raw const TEXT)).len() }
}

/// One direction. The bytes can be freed afterwards.
/// # Safety: all three are filled buffers of that length.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mt_load(model: *const u8, model_n: usize, lex: *const u8, lex_n: usize, spm: *const u8, spm_n: usize, to_persian: i32) -> *mut Translator {
    let b = |p, n| unsafe { std::slice::from_raw_parts(p, n) };
    match Translator::read(b(model, model_n), b(lex, lex_n), b(spm, spm_n), to_persian != 0) {
        Ok(t) => Box::into_raw(Box::new(t)),
        Err(e) => {
            say(e);
            std::ptr::null_mut()
        }
    }
}

/// UTF-8; lines stay lines. The answer is at mt_text.
/// # Safety: t came from mt_load; s has n bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mt_translate(t: *const Translator, s: *const u8, n: usize) {
    let s = String::from_utf8_lossy(unsafe { std::slice::from_raw_parts(s, n) });
    say(unsafe { &*t }.text(&s, 1));
}

/// # Safety: t came from mt_load and is not used again.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mt_end(t: *mut Translator) {
    drop(unsafe { Box::from_raw(t) });
}
