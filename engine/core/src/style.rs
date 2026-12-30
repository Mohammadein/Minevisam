//! How the words are written: punctuation or none, spoken commands («خط جدید»), spoken marks («ویرگول»), digits.

use std::collections::VecDeque;

use crate::english::Map;

#[derive(Clone, Copy, PartialEq, Debug)]
pub enum Digits {
    AsHeard,
    Persian,
    Latin,
}

#[derive(Clone, Copy, Debug)]
pub struct Style {
    pub punctuation: bool,
    /// «خط جدید», «پاراگراف جدید».
    pub lines: bool,
    /// «ویرگول», «علامت سؤال».
    pub marks: bool,
    pub digits: Digits,
}

impl Default for Style {
    fn default() -> Style {
        Style { punctuation: true, lines: false, marks: false, digits: Digits::AsHeard }
    }
}

impl Style {
    /// From the apps: "nopunct lines marks fa" (or "latin"), each only if wanted.
    pub fn read(s: &str) -> Style {
        let has = |k| s.split(' ').any(|x| x == k);
        Style {
            punctuation: !has("nopunct"),
            lines: has("lines"),
            marks: has("marks"),
            digits: if has("fa") { Digits::Persian } else if has("latin") { Digits::Latin } else { Digits::AsHeard },
        }
    }
}

const LINES: [(&str, &str); 5] = [("خطجدید", "\n"), ("سطرجدید", "\n"), ("پاراگرافجدید", "\n\n"), ("newline", "\n"), ("newparagraph", "\n\n")];

const FA: [(&str, char); 14] = [
    ("ویرگول", '،'), ("ویرگل", '،'), ("ویرگور", '،'), ("کاما", '،'), ("کامما", '،'), ("نقطه", '.'), ("نقطهویرگول", '؛'), ("دونقطه", ':'), ("علامتسوال", '؟'), ("علامتسیوال", '؟'),
    ("علامتپرسش", '؟'), ("علامتتعجب", '!'), ("سهنقطه", '…'), ("خطتیره", '-'),
];

const EN: [(&str, char); 8] =
    [("comma", ','), ("period", '.'), ("fullstop", '.'), ("semicolon", ';'), ("colon", ':'), ("questionmark", '?'), ("exclamationmark", '!'), ("exclamationpoint", '!')];

/// The names of marks as the recognizer writes them, to listen for.
pub const SAY_FA: [&str; 5] = ["ویرگول", "نقطه ویرگول", "علامت سؤال", "علامت سوال", "علامت تعجب"];
pub const SAY_EN: [&str; 5] = ["comma", "semicolon", "full stop", "question mark", "exclamation mark"];

/// After these it is the thing itself that is meant: «یک خط جدید بکش», "add a new line".
const ABOUT: [&str; 26] = [
    "یک", "یه", "این", "ان", "اون", "همین", "همان", "هر", "از", "به", "با", "در", "تا", "تو", "روی", "کدام", "چند", "the", "a", "an", "this", "that", "every", "each", "of", "to",
];

/// Marks that the model puts at the end of a word.
fn is_mark(c: char) -> bool {
    matches!(c, '.' | '،' | ',' | '؛' | ';' | '؟' | '?' | '!' | ':' | '…')
}

/// Letters that spellings differ in made the same; no marks around, no half spaces.
fn plain(w: &str) -> String {
    w.trim_matches(is_mark)
        .chars()
        .filter(|c| *c != '\u{200c}' && !('\u{64b}'..='\u{652}').contains(c))
        .flat_map(|c| match c {
            'آ' | 'أ' | 'إ' => 'ا',
            'ئ' | 'ي' => 'ی',
            'ؤ' => 'و',
            'ك' => 'ک',
            'ة' | 'ۀ' => 'ه',
            c => c,
        }
        .to_lowercase())
        .collect()
}

fn digits(w: &str, d: Digits) -> String {
    match d {
        Digits::AsHeard => w.into(),
        // MP3 and v2 stay
        Digits::Persian if w.chars().any(|c| c.is_ascii_alphabetic()) => w.into(),
        Digits::Persian => w.chars().map(|c| match c.to_digit(10) {
            Some(n) => char::from_u32(0x6f0 + n).unwrap(),
            None => c,
        }).collect(),
        Digits::Latin => w.chars().map(|c| match c {
            '\u{6f0}'..='\u{6f9}' => (b'0' + (c as u32 - 0x6f0) as u8) as char,
            '\u{660}'..='\u{669}' => (b'0' + (c as u32 - 0x660) as u8) as char,
            c => c,
        }).collect(),
    }
}

/// A word as it is written, and how many heard words it took.
struct Piece {
    text: String,
    took: usize,
}

fn pieces(words: &[&str], style: &Style, english: bool, start: bool) -> Vec<Piece> {
    let mut out: Vec<Piece> = Vec::with_capacity(words.len());
    let mut i = 0;
    'words: while i < words.len() {
        let about = i > 0 && ABOUT.contains(&plain(words[i - 1]).as_str()) && !words[i - 1].ends_with(is_mark);
        if (style.lines || style.marks) && !about {
            for n in (1..=2.min(words.len() - i)).rev() {
                // "خط، جدید" is no command
                if n == 2 && words[i].ends_with(is_mark) {
                    continue;
                }
                let k: String = words[i..i + n].iter().map(|w| plain(w)).collect();
                if style.lines && let Some((_, l)) = LINES.iter().find(|(s, _)| *s == k) {
                    out.push(Piece { text: (*l).into(), took: n });
                    i += n;
                    continue 'words;
                }
                let marks: &[(&str, char)] = if english { &EN } else { &FA };
                if style.marks && let Some((_, m)) = marks.iter().find(|(s, _)| *s == k) {
                    let first = start && out.is_empty();
                    match out.last_mut() {
                        // in place of what the model put there itself
                        Some(p) if !p.text.starts_with('\n') => {
                            p.text.truncate(p.text.trim_end_matches(is_mark).len());
                            p.text.push(*m);
                            p.took += n;
                        }
                        // nothing to put it behind: the word itself
                        _ if first => out.push(Piece { text: words[i..i + n].join(" "), took: n }),
                        _ => out.push(Piece { text: m.to_string(), took: n }),
                    }
                    i += n;
                    continue 'words;
                }
            }
        }
        let w = if style.punctuation { words[i] } else { words[i].trim_end_matches(is_mark) };
        if w.is_empty() {
            // a mark alone
            match out.last_mut() {
                Some(p) => p.took += 1,
                None => out.push(Piece { text: String::new(), took: 1 }),
            }
        } else {
            out.push(Piece { text: digits(w, style.digits), took: 1 });
        }
        i += 1;
    }
    out
}

/// Before a word that belongs to the one before it.
pub const JOINED: char = '\u{1}';

fn append(all: &mut VecDeque<String>, words: &[String]) {
    for w in words {
        match (w.strip_prefix(JOINED), all.back_mut()) {
            (Some(rest), Some(last)) => last.push_str(rest),
            (Some(rest), None) => all.push_back(rest.into()),
            _ => all.push_back(w.clone()),
        }
    }
}

/// The final words, written. What the last few look like may change with the next ones («خط» and then «جدید»).
pub struct Writer {
    style: Style,
    english: bool,
    map: Map,
    /// The last heard words, and how they were given out.
    heard: VecDeque<String>,
    given: String,
    /// Something was given out before them.
    any: bool,
}

/// `back`: how many UTF-16 units to take off the end of the text so far; then `add` follows.
#[derive(Default, Debug, PartialEq)]
pub struct Change {
    pub back: usize,
    pub add: String,
}

impl Writer {
    pub fn new(style: Style, english: bool, map: Map) -> Writer {
        Writer { style, english, map, heard: VecDeque::new(), given: String::new(), any: false }
    }

    fn write(&self, ps: &[Piece], any: bool) -> String {
        let t = ps.iter().map(|p| p.text.as_str()).filter(|t| !t.is_empty()).collect::<Vec<_>>().join(" ");
        if t.is_empty() {
            return t;
        }
        let t = self.map.apply(&t);
        if any { format!(" {t}") } else { t }
    }

    /// More final words.
    pub fn commit(&mut self, words: &[String]) -> Change {
        append(&mut self.heard, words);
        let ws: Vec<&str> = self.heard.iter().map(String::as_str).collect();
        let ps = pieces(&ws, &self.style, self.english, !self.any);
        let now = self.write(&ps, self.any);
        let mut same = now.bytes().zip(self.given.bytes()).take_while(|(a, b)| a == b).count();
        while !now.is_char_boundary(same) || !self.given.is_char_boundary(same) {
            same -= 1;
        }
        let c = Change { back: self.given[same..].encode_utf16().count(), add: now[same..].into() };
        // forget the oldest words, where nothing reaches over the cut
        let (mut n, mut took, mut cut) = (0, 0, None);
        while n < ps.len() && ws.len() - took > 12 {
            took += ps[n].took;
            n += 1;
            let first = self.write(&ps[..n], self.any);
            let rest = self.write(&ps[n..], self.any || !first.is_empty());
            if ws.len() - took >= 6 && format!("{first}{rest}") == now && !ABOUT.contains(&plain(ws[took - 1]).as_str()) {
                cut = Some((took, rest, !first.is_empty()));
            }
        }
        self.given = now;
        if let Some((took, rest, any)) = cut {
            self.heard.drain(..took);
            self.given = rest;
            self.any |= any;
        }
        c
    }

    /// `words` after all final ones, as they would be written now: a change that is not kept.
    pub fn preview(&self, words: &[String]) -> String {
        let mut all = self.heard.clone();
        append(&mut all, words);
        let ws: Vec<&str> = all.iter().map(String::as_str).collect();
        let now = self.write(&pieces(&ws, &self.style, self.english, !self.any), self.any);
        // a mark that belongs to a final word, or half a command, is shown once it is final itself
        now.strip_prefix(self.given.as_str()).map(Into::into).unwrap_or_else(|| {
            let ws: Vec<&str> = words.iter().map(|w| w.trim_start_matches(JOINED)).collect();
            self.write(&pieces(&ws, &self.style, self.english, false), true)
        })
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// Says the words in portions of every size: the text has to be the same.
    fn say(style: &str, english: bool, text: &str) -> String {
        let ws: Vec<String> = text.split(' ').map(Into::into).collect();
        let mut all: Option<String> = None;
        for n in 1..=ws.len() {
            let mut w = Writer::new(Style::read(style), english, Map::new("", !english));
            let mut t: Vec<u16> = vec![];
            for part in ws.chunks(n) {
                let c = w.commit(part);
                t.truncate(t.len() - c.back);
                t.extend(c.add.encode_utf16());
            }
            let t = String::from_utf16(&t).unwrap();
            if let Some(a) = &all {
                assert_eq!(*a, t, "in portions of {n}");
            }
            all = Some(t);
        }
        all.unwrap()
    }

    #[test]
    fn as_heard() {
        let long = "من فردا صبح به دفتر می\u{200c}روم و بعد از جلسه، پول ریکوئست را نگاه می\u{200c}کنم. تو هم اگر توانستی بیا تا با هم ناهار بخوریم.";
        assert_eq!(say("", false, long), long.replace("پول ریکوئست", "pull request"));
        assert_eq!(say("", false, "سلام خط جدید ویرگول"), "سلام خط جدید ویرگول");
    }

    #[test]
    fn lines() {
        assert_eq!(say("lines", false, "سلام. خط جدید، حالت چطوره؟ پاراگراف جدید. خداحافظ"), "سلام. \n حالت چطوره؟ \n\n خداحافظ");
        assert_eq!(say("lines", false, "سلام خط\u{200c}جدید خوبی"), "سلام \n خوبی");
        assert_eq!(say("lines", false, "یک خط جدید بکش"), "یک خط جدید بکش");
        assert_eq!(say("lines", false, "روی این خط، جدید بنویس"), "روی این خط، جدید بنویس");
        assert_eq!(say("lines", true, "Hello. New line. How are you?"), "Hello. \n How are you?");
        assert_eq!(say("lines", true, "Add a new line here."), "Add a new line here.");
    }

    #[test]
    fn marks() {
        assert_eq!(say("marks", false, "سلام ویرگول خوبی. علامت سؤال بله نقطه"), "سلام، خوبی؟ بله.");
        assert_eq!(say("marks", false, "سلام، ویرگول، خوبی علامت سوال؟"), "سلام، خوبی؟");
        assert_eq!(say("marks", false, "این نقطه مهم است علامت تعجب"), "این نقطه مهم است!");
        assert_eq!(say("marks nopunct", false, "سلام. خوبی، ویرگول من خوبم."), "سلام خوبی، من خوبم");
        assert_eq!(say("marks lines", false, "سلام ویرگول خط جدید خوبی علامت سؤال"), "سلام، \n خوبی؟");
        assert_eq!(say("marks", true, "Hello comma are you there? Question mark"), "Hello, are you there?");
        assert_eq!(say("marks", false, "ویرگول را بگذار"), "ویرگول را بگذار");
    }

    #[test]
    fn plain_text_and_digits() {
        assert_eq!(say("nopunct", false, "سلام، ساعت 10:30 بیا؛ باشه؟"), "سلام ساعت 10:30 بیا باشه");
        assert_eq!(say("fa", false, "ساعت 10:30 با MP3 و 1403."), "ساعت ۱۰:۳۰ با MP3 و ۱۴۰۳.");
        assert_eq!(say("latin", false, "سال ۱۴۰۳ و ٤٥"), "سال 1403 و 45");
    }

    #[test]
    fn preview() {
        let w = |s: &[&str]| s.iter().map(|s| s.to_string()).collect::<Vec<_>>();
        let mut x = Writer::new(Style::read("lines marks"), false, Map::new("", true));
        assert_eq!(x.preview(&w(&["سلام"])), "سلام");
        x.commit(&w(&["سلام"]));
        assert_eq!(x.preview(&w(&["آپدیت", "شد"])), " update شد");
        assert_eq!(x.preview(&w(&["خط", "جدید", "بعد"])), " \n بعد");
        assert_eq!(x.preview(&w(&["ویرگول"])), "،");
        assert_eq!(x.commit(&w(&["\u{1}ت", "چیست"])), Change { back: 0, add: "ت چیست".into() });
    }
}
