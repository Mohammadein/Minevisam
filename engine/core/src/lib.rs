//! Live dictation on top of TinyASR, as the apps need it: audio in, text out.
//!
//! Every push reports `b` and `c` (take `b` UTF-16 units off the end of the final text, then append `c`) and `p` (text
//! that may still change, replacing the last `p`). The whole text at any time is: the final text + the latest `p`. Both
//! carry their own leading spaces. Line breaks are words of their own: "سلام \n خوبی"; the apps drop the spaces around them.

pub mod doubt;
mod english;
mod pieces;
pub mod translate;
mod ffi;
#[cfg(target_os = "android")]
mod jni;
#[cfg(windows)]
pub mod power;
mod style;
mod text;

use tinyasr::{DEFAULT_BEAM, Event, Models, Options, Session, Transcription, Word};

pub struct Engine {
    // Boxed so that its address is stable; sessions borrow it (see `Dictation`).
    models: Box<Models>,
}

impl Engine {
    pub fn load(asr: &str, vad: &str, threads: usize) -> Result<Engine, String> {
        let mut m = Models::load_file(asr, vad).map_err(String::from)?;
        m.set_threads(threads.max(1));
        Ok(Engine { models: Box::new(m) })
    }

    pub fn langs(&self) -> Vec<&str> {
        self.models.langs()
    }

    /// `style` as in `Style::read`; with "file" in it, the audio is a finished recording: better and faster, but the
    /// text comes a sentence or more at a time, and nothing is partial.
    pub fn dictate(&self, lang: &str, low_cpu: bool, english: bool, words: &str, style: &str) -> Result<Dictation<'_>, String> {
        let mut s = if style.split_whitespace().any(|k| k == "file") {
            Source::File(Box::new(Transcription::new(&self.models, lang, if low_cpu { 1 } else { DEFAULT_BEAM })?))
        } else {
            Source::Live(Box::new(Session::new(&self.models, lang, Options { low_cpu, ..Options::default() })?))
        };
        let map = english::Map::new(words, english && lang == "fa");
        const BOOST: f32 = 1.3; // for the user's own words; more brings in words nobody said
        let style = style::Style::read(style);
        let mut expect = map.spoken();
        if style.marks {
            expect.extend(if lang == "fa" { style::SAY_FA } else { style::SAY_EN });
        }
        if !expect.is_empty() {
            match &mut s {
                Source::Live(s) => s.set_context_phrases(&expect, BOOST),
                Source::File(s) => s.set_context_phrases(&expect, BOOST),
            }
        }
        Ok(Dictation { s, w: style::Writer::new(style, lang != "fa", map), partial: String::new(), still: None })
    }
}

/// What changed after some audio.
#[derive(Default, Debug, Clone, PartialEq)]
pub struct Update {
    /// UTF-16 units to take off the end of the final text, before `commit` is added.
    pub back: usize,
    pub commit: String,
    pub partial: String,
    pub changed: bool,
}

enum Source<'m> {
    Live(Box<Session<'m>>),
    File(Box<Transcription<'m>>),
}

pub struct Dictation<'m> {
    s: Source<'m>,
    w: style::Writer,
    partial: String,
    /// Samples since the partial text last changed; none: it was told that it stays.
    still: Option<usize>,
}

/// A partial text that has not changed for so long (0.3 s) is told once more, as it is. The apps write a word when two
/// updates agree on it: without this the last word before a pause waited until its sentence was final.
const STAYS: usize = 4800;

impl Dictation<'_> {
    /// 16 kHz mono samples in [-1, 1], any number.
    pub fn push(&mut self, pcm: &[f32]) -> Update {
        let ev = match &mut self.s {
            Source::Live(s) => s.push(pcm),
            Source::File(s) => {
                s.push(pcm);
                s.by_ref().map(Event::Commit).collect()
            }
        };
        let mut u = self.update(ev);
        if u.changed {
            self.still = (!u.partial.is_empty()).then_some(0);
        } else if let Some(n) = &mut self.still {
            *n += pcm.len();
            if *n >= STAYS {
                self.still = None;
                u.changed = true;
            }
        }
        u
    }

    /// No more audio: everything becomes final.
    pub fn finish(&mut self) -> Update {
        let ev = match &mut self.s {
            Source::Live(s) => s.finish(),
            Source::File(s) => {
                s.finish();
                s.by_ref().map(Event::Commit).collect()
            }
        };
        let mut u = self.update(ev);
        u.changed |= !self.partial.is_empty();
        self.partial.clear();
        u.partial.clear();
        u
    }

    fn update(&mut self, events: Vec<Event>) -> Update {
        let mut u = Update::default();
        for e in events {
            match e {
                Event::Commit(ws) => {
                    let c = self.w.commit(&heard(ws.iter()));
                    // of what this same update has added
                    let mut mine: Vec<u16> = u.commit.encode_utf16().collect();
                    let own = c.back.min(mine.len());
                    mine.truncate(mine.len() - own);
                    u.back += c.back - own;
                    u.commit = String::from_utf16_lossy(&mine) + &c.add;
                    self.partial.clear();
                    u.changed = true;
                }
                Event::Partial { open, tail } => {
                    let t = self.w.preview(&heard(open.iter().chain(&tail)));
                    u.changed |= t != self.partial;
                    self.partial = t;
                }
                Event::Replace(_) | Event::Eou { .. } => {}
            }
        }
        u.partial.clone_from(&self.partial);
        u
    }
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
