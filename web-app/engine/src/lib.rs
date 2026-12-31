//! The core of the apps for the browser: audio in, text out, over plain WebAssembly calls (no generated glue).
//!
//! The words are written by the apps' own files (engine/core: english, style, text), so the site writes as they do.
//! Only what `engine/core/src/lib.rs` does with files, threads and C strings is done here in the browser's way.

#[path = "../../../engine/core/src/english.rs"]
#[allow(dead_code)]
mod english;
#[path = "../../../engine/core/src/style.rs"]
#[allow(dead_code)]
mod style;
#[path = "../../../engine/core/src/text.rs"]
mod text;

use tinyasr::{DEFAULT_BEAM, Event, Files, Models, Options, Session, Transcription, Word};

const BOOST: f32 = 1.3; // as in engine/core

#[link(wasm_import_module = "env")]
unsafe extern "C" {
    /// performance.now() in seconds.
    safe fn now() -> f64;
}

enum Source {
    Live(Box<Session<'static>>),
    File(Box<Transcription<'static>>),
}

/// One recording.
pub struct Dictation {
    s: Source,
    w: style::Writer,
    partial: String,
    out: String,
}

/// Whole words: the model gives some in parts.
fn heard<'a>(ws: impl Iterator<Item = &'a Word>) -> Vec<String> {
    let mut o: Vec<String> = Vec::new();
    for w in ws {
        let t = text::clean(&w.text);
        match o.last_mut() {
            _ if t.is_empty() => {}
            Some(l) if w.join => l.push_str(&t),
            None if w.join => o.push(format!("{}{t}", style::JOINED)),
            _ => o.extend(t.split_whitespace().map(Into::into)),
        }
    }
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

impl Dictation {
    /// {"b": UTF-16 units to take off the end of the final text, "c": then this follows, "p": what may still change}
    fn write(&mut self, events: Vec<Event>, last: bool) {
        let (mut back, mut add) = (0, Vec::<u16>::new());
        for e in events {
            match e {
                Event::Commit(ws) => {
                    let c = self.w.commit(&heard(ws.iter()));
                    let own = c.back.min(add.len());
                    add.truncate(add.len() - own);
                    back += c.back - own;
                    add.extend(c.add.encode_utf16());
                    self.partial.clear();
                }
                Event::Partial { open, tail } => self.partial = self.w.preview(&heard(open.iter().chain(&tail))),
                Event::Replace(_) | Event::Eou { .. } => {}
            }
        }
        if last {
            self.partial.clear();
        }
        self.out = format!("{{\"b\":{back},\"c\":");
        quote(&mut self.out, &String::from_utf16_lossy(&add));
        self.out.push_str(",\"p\":");
        quote(&mut self.out, &self.partial);
        self.out.push('}');
    }
}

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

static mut ERROR: String = String::new();

/// Why the last mv_load or mv_begin gave null.
#[unsafe(no_mangle)]
pub extern "C" fn mv_error() -> *const u8 {
    unsafe { (&*(&raw const ERROR)).as_ptr() }
}

#[unsafe(no_mangle)]
pub extern "C" fn mv_error_len() -> usize {
    unsafe { (&*(&raw const ERROR)).len() }
}

fn fail(e: &str) {
    // one thread
    unsafe { *(&raw mut ERROR) = e.into() }
}

/// The models, for as long as the page lives. The bytes can be freed afterwards.
/// # Safety: both are filled buffers of that length.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_load(asr: *const u8, asr_n: usize, vad: *const u8, vad_n: usize) -> *const Models {
    let f = unsafe { Files { asr: std::slice::from_raw_parts(asr, asr_n), vad: std::slice::from_raw_parts(vad, vad_n) } };
    match Models::load(f) {
        Ok(m) => Box::leak(Box::new(m)),
        Err(e) => {
            fail(e);
            std::ptr::null()
        }
    }
}

/// `set`: UTF-8, three parts with U+0001 between them: the language, the style (see `Style::read`; also "file" for a
/// finished recording, "low" for less work, "english" for known English words in Latin letters), the user's words.
/// # Safety: m came from mv_load; set has n bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_begin(m: *const Models, set: *const u8, n: usize) -> *mut Dictation {
    let m: &'static Models = unsafe { &*m };
    let set = String::from_utf8_lossy(unsafe { std::slice::from_raw_parts(set, n) });
    let mut parts = set.splitn(3, '\u{1}');
    let (lang, how, words) = (parts.next().unwrap_or(""), parts.next().unwrap_or(""), parts.next().unwrap_or(""));
    let has = |k| how.split(' ').any(|x| x == k);
    let map = english::Map::new(words, has("english") && lang == "fa");
    let style = style::Style::read(how);
    let mut expect = map.spoken();
    if style.marks {
        expect.extend(if lang == "fa" { style::SAY_FA } else { style::SAY_EN });
    }
    let s = if has("file") {
        Transcription::new(m, lang, if has("low") { 1 } else { DEFAULT_BEAM }).map(|mut s| {
            if !expect.is_empty() {
                s.set_context_phrases(&expect, BOOST);
            }
            Source::File(Box::new(s))
        })
    } else {
        Session::new(m, lang, Options { low_cpu: has("low"), clock: Some(Box::new(|| now())), ..Options::default() }).map(|mut s| {
            if !expect.is_empty() {
                s.set_context_phrases(&expect, BOOST);
            }
            Source::Live(Box::new(s))
        })
    };
    match s {
        Ok(s) => Box::into_raw(Box::new(Dictation { s, w: style::Writer::new(style, lang != "fa", map), partial: String::new(), out: String::new() })),
        Err(e) => {
            fail(&e);
            std::ptr::null_mut()
        }
    }
}

/// 16 kHz mono samples in [-1, 1]; `last`: no more will come. The answer is at mv_text.
/// # Safety: d came from mv_begin; pcm has n floats.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_push(d: *mut Dictation, pcm: *const f32, n: usize, last: i32) {
    let d = unsafe { &mut *d };
    let x: &[f32] = if n == 0 { &[] } else { unsafe { std::slice::from_raw_parts(pcm, n) } };
    let ev = match &mut d.s {
        Source::Live(s) => {
            let mut ev = s.push(x);
            if last != 0 {
                ev.extend(s.finish());
            }
            ev
        }
        Source::File(s) => {
            s.push(x);
            if last != 0 {
                s.finish();
            }
            s.by_ref().map(Event::Commit).collect()
        }
    };
    d.write(ev, last != 0);
}

/// # Safety: d came from mv_begin.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_text(d: *const Dictation) -> *const u8 {
    unsafe { (&(*d).out).as_ptr() }
}

/// # Safety: d came from mv_begin.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_text_len(d: *const Dictation) -> usize {
    unsafe { (&(*d).out).len() }
}

/// # Safety: d came from mv_begin and is not used again.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn mv_end(d: *mut Dictation) {
    drop(unsafe { Box::from_raw(d) });
}
