//! C interface for the Windows app. Strings are UTF-8; results are JSON, valid until the session's next call.

use std::ffi::{CStr, CString, c_char};
use std::panic::{AssertUnwindSafe, catch_unwind};

use crate::{Dictation, Engine, Update, translate::Translator};

pub struct CSession {
    d: Dictation<'static>,
    out: CString,
}

/// # Safety: p is null or a NUL-terminated string.
unsafe fn text<'a>(p: *const c_char) -> &'a str {
    if p.is_null() { "" } else { unsafe { CStr::from_ptr(p) }.to_str().unwrap_or("") }
}

/// # Safety: err is null or has n bytes.
unsafe fn fail(e: &str, err: *mut c_char, n: usize) {
    if err.is_null() || n == 0 {
        return;
    }
    let mut k = e.len().min(n - 1);
    while !e.is_char_boundary(k) {
        k -= 1;
    }
    unsafe {
        std::ptr::copy_nonoverlapping(e.as_ptr(), err.cast(), k);
        *err.add(k) = 0;
    }
}

pub(crate) fn json(u: &Update) -> String {
    let mut o = format!("{{\"b\":{},\"c\":", u.back);
    quote(&mut o, &u.commit);
    o.push_str(",\"p\":");
    quote(&mut o, &u.partial);
    o.push_str(if u.changed { ",\"changed\":true}" } else { ",\"changed\":false}" });
    o
}

fn quote(o: &mut String, s: &str) {
    o.push('"');
    for c in s.chars() {
        match c {
            '"' => o.push_str("\\\""),
            '\\' => o.push_str("\\\\"),
            c if (c as u32) < 0x20 => o.push_str(&format!("\\u{:04x}", c as u32)),
            c => o.push(c),
        }
    }
    o.push('"');
}

/// The doubtful words of `shown`: `s` and `e` in UTF-16 units, `o` what `other` has there.
pub(crate) fn doubts(shown: &str, other: &str) -> String {
    let mut o = String::from("[");
    for d in crate::doubt::doubts(shown, other) {
        if o.len() > 1 {
            o.push(',');
        }
        o.push_str(&format!("{{\"s\":{},\"e\":{},\"o\":", d.start, d.end));
        quote(&mut o, &d.other);
        o.push('}');
    }
    o.push(']');
    o
}

/// The same recording by two models: JSON as from `doubts`, to be given back to bn_text_free; null on an internal error.
/// # Safety: both are NUL-terminated.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_doubts(shown: *const c_char, other: *const c_char) -> *mut c_char {
    let (shown, other) = unsafe { (text(shown), text(other)) };
    catch_unwind(|| doubts(shown, other)).ok().and_then(|o| CString::new(o).ok()).map_or(std::ptr::null_mut(), CString::into_raw)
}

/// # Safety: strings are NUL-terminated; err has err_len bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_load(asr: *const c_char, vad: *const c_char, threads: u32, err: *mut c_char, err_len: usize) -> *mut Engine {
    let (asr, vad) = unsafe { (text(asr), text(vad)) };
    match catch_unwind(|| Engine::load(asr, vad, threads as usize)) {
        Ok(Ok(e)) => Box::into_raw(Box::new(e)),
        Ok(Err(e)) => {
            unsafe { fail(&e, err, err_len) };
            std::ptr::null_mut()
        }
        Err(_) => {
            unsafe { fail("internal error while loading the model", err, err_len) };
            std::ptr::null_mut()
        }
    }
}

/// # Safety: e came from bn_load, and all its sessions are freed.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_free(e: *mut Engine) {
    if !e.is_null() {
        drop(unsafe { Box::from_raw(e) });
    }
}

/// `english`: write known English words in Latin letters in Persian speech. `words`: the user's own, one per line:
/// "English = فارسی, فارسی" (or only a word to prefer). "-English" keeps a word of the list in Persian letters. `style`: see `Style::read`.
/// # Safety: e came from bn_load and outlives the session.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_session_new(e: *const Engine, lang: *const c_char, low_cpu: i32, english: i32, words: *const c_char, style: *const c_char, err: *mut c_char, err_len: usize) -> *mut CSession {
    let Some(e) = (unsafe { e.as_ref() }) else {
        unsafe { fail("no model", err, err_len) };
        return std::ptr::null_mut();
    };
    let e: &'static Engine = e;
    match e.dictate(unsafe { text(lang) }, low_cpu != 0, english != 0, unsafe { text(words) }, unsafe { text(style) }) {
        Ok(d) => Box::into_raw(Box::new(CSession { d, out: CString::default() })),
        Err(m) => {
            unsafe { fail(&m, err, err_len) };
            std::ptr::null_mut()
        }
    }
}

/// # Safety: s came from bn_session_new; pcm has n floats. Null on an internal error (free the session then).
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_session_push(s: *mut CSession, pcm: *const f32, n: usize) -> *const c_char {
    let Some(s) = (unsafe { s.as_mut() }) else { return std::ptr::null() };
    let x: &[f32] = if pcm.is_null() || n == 0 { &[] } else { unsafe { std::slice::from_raw_parts(pcm, n) } };
    give(s, |d| d.push(x))
}

/// # Safety: s came from bn_session_new.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_session_finish(s: *mut CSession) -> *const c_char {
    let Some(s) = (unsafe { s.as_mut() }) else { return std::ptr::null() };
    give(s, |d| d.finish())
}

fn give(s: &mut CSession, f: impl FnOnce(&mut Dictation<'static>) -> Update) -> *const c_char {
    match catch_unwind(AssertUnwindSafe(|| f(&mut s.d))) {
        Ok(u) => {
            s.out = CString::new(json(&u)).unwrap_or_default();
            s.out.as_ptr()
        }
        Err(_) => std::ptr::null(),
    }
}

/// # Safety: s came from bn_session_new.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_session_free(s: *mut CSession) {
    if !s.is_null() {
        drop(unsafe { Box::from_raw(s) });
    }
}

/// The English words the app knows by itself: lines "English <tab> spellings with commas". Never to be freed.
#[unsafe(no_mangle)]
pub extern "C" fn bn_english_list() -> *const c_char {
    static LIST: std::sync::OnceLock<CString> = std::sync::OnceLock::new();
    LIST.get_or_init(|| CString::new(crate::english::lines()).unwrap_or_default()).as_ptr()
}

/// Ask Windows for full speed while recording (1) or let it decide (0).
#[cfg(windows)]
#[unsafe(no_mangle)]
pub extern "C" fn bn_full_speed(on: i32) -> i32 {
    crate::power::full_speed(on != 0) as i32
}

/// One direction of translation, from the files `<pair>.model`, `.lex` and `.spm`.
/// # Safety: strings are NUL-terminated; err has err_len bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_translator_load(model: *const c_char, lexicon: *const c_char, pieces: *const c_char, to_persian: i32, err: *mut c_char, err_len: usize) -> *mut Translator {
    let files = unsafe { [text(model), text(lexicon), text(pieces)] };
    let load = || {
        let read = |f: &str| std::fs::read(f).map_err(|e| e.to_string());
        Translator::read(&read(files[0])?, &read(files[1])?, &read(files[2])?, to_persian != 0)
    };
    match catch_unwind(load).unwrap_or_else(|_| Err("translation model".into())) {
        Ok(t) => Box::into_raw(Box::new(t)),
        Err(e) => {
            unsafe { fail(&e, err, err_len) };
            std::ptr::null_mut()
        }
    }
}

/// The translation, to be given back to bn_text_free; null on an internal error.
/// # Safety: t came from bn_translator_load, s is NUL-terminated.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_translate(t: *const Translator, s: *const c_char, threads: u32) -> *mut c_char {
    let Some(t) = (unsafe { t.as_ref() }) else { return std::ptr::null_mut() };
    let s = unsafe { text(s) };
    catch_unwind(AssertUnwindSafe(|| t.text(s, threads.max(1) as usize))).ok().and_then(|o| CString::new(o).ok()).map_or(std::ptr::null_mut(), CString::into_raw)
}

/// # Safety: p came from bn_translate or bn_doubts.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_text_free(p: *mut c_char) {
    if !p.is_null() {
        drop(unsafe { CString::from_raw(p) });
    }
}

/// # Safety: t came from bn_translator_load and is not in use.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn bn_translator_free(t: *mut Translator) {
    if !t.is_null() {
        drop(unsafe { Box::from_raw(t) });
    }
}
