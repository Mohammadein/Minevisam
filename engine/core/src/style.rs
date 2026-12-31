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

// ---- «سه ممیز یک»
// Only between two numbers: «ممیز» is also an auditor. «سه و نیم» stays as it is said, as «ساعت سه و نیم» is no 3.5.

/// Also as the recognizer writes it when it is joined to the next word («ممیزِ یک») or misheard. Only what is no word
/// of its own: «هفته ممیز» may be هفده, but is not taken for it.
const POINT: [&str; 8] = ["ممیز", "ممیزی", "ممیزه", "ممیریز", "ممیریزی", "مومیز", "مومیزی", "مومیزه"];
const PARTS: [(&str, usize); 3] = [("دهم", 1), ("صدم", 2), ("هزارم", 3)];
const NUMBERS: [(&str, u64); 45] = [
    ("یک", 1), ("دو", 2), ("سه", 3), ("چهار", 4), ("چار", 4), ("پنج", 5), ("شش", 6), ("شیش", 6), ("هفت", 7), ("هشت", 8), ("نه", 9),
    ("ده", 10), ("یازده", 11), ("دوازده", 12), ("سیزده", 13), ("چهارده", 14), ("پانزده", 15), ("پونزده", 15), ("شانزده", 16),
    ("شونزده", 16), ("هفده", 17), ("هیفده", 17), ("هجده", 18), ("هیجده", 18), ("نوزده", 19), ("بیست", 20), ("سی", 30), ("چهل", 40),
    ("پنجاه", 50), ("شصت", 60), ("هفتاد", 70), ("هشتاد", 80), ("نود", 90), ("صد", 100), ("یکصد", 100), ("دویست", 200), ("سیصد", 300),
    ("چهارصد", 400), ("پانصد", 500), ("پونصد", 500), ("ششصد", 600), ("شیشصد", 600), ("هفتصد", 700), ("هشتصد", 800), ("نهصد", 900),
];

fn value(w: &str) -> Option<u64> {
    NUMBERS.iter().find(|n| n.0 == w).map(|n| n.1)
}

fn figures(w: &str) -> Option<String> {
    let o: Option<String> = w.chars().map(|c| match c {
        '\u{6f0}'..='\u{6f9}' => Some((b'0' + (c as u32 - 0x6f0) as u8) as char),
        '\u{660}'..='\u{669}' => Some((b'0' + (c as u32 - 0x660) as u8) as char),
        c => c.is_ascii_digit().then_some(c),
    }).collect();
    o.filter(|o| !o.is_empty())
}

/// A part of a number, for `Writer::commit`: what follows may belong to it.
fn numeric(w: &str) -> bool {
    let k = plain(w);
    k == "هزار" || k == "میلیون" || value(&k).is_some() || figures(&k).is_some() || POINT.contains(&k.as_str())
}

/// One of the parts that half spaces make of a word.
struct Part {
    s: String,
    /// Which word, and whether its last part.
    at: usize,
    last: bool,
    /// A mark after it: nothing goes on over it.
    stop: bool,
}

/// Below a thousand: «صد و بیست و سه». The number and how many parts.
fn hundreds(p: &[Part]) -> Option<(u64, usize)> {
    let mut n = value(&p.first()?.s)?;
    let (mut took, mut low) = (1, n);
    while low >= 20 && p.len() >= took + 2 && !p[took - 1].stop && p[took].s == "و" && !p[took].stop {
        match value(&p[took + 1].s) {
            Some(v) if v < if low >= 100 { 100 } else { 10 } => (n, low, took) = (n + v, v, took + 2),
            _ => break,
        }
    }
    Some((n, took))
}

/// Any whole number at the start, as long as it goes, in figures.
fn whole(p: &[Part]) -> Option<(String, usize)> {
    let first = p.first()?;
    if first.s == "صفر" {
        return Some(("0".into(), 1));
    }
    let (mut n, mut took, mut below) = (0u64, 0, u64::MAX);
    loop {
        let q = &p[took..];
        let (v, k) = match q.first().and_then(|q| figures(&q.s)) {
            // "24" or «24 هزار»
            Some(f) if took == 0 => {
                if !(q.len() > 1 && !q[0].stop && matches!(q[1].s.as_str(), "هزار" | "میلیون")) {
                    return Some((f, 1));
                }
                (f.parse().ok()?, 1)
            }
            Some(f) => (f.parse().ok()?, 1),
            None if q.first().is_some_and(|q| q.s == "هزار") => (1, 0),
            None => match hundreds(q) { Some(h) => h, None => break },
        };
        let times = match q.get(k).filter(|_| k == 0 || !q[k - 1].stop).map(|q| q.s.as_str()) {
            Some("هزار") => 1000,
            Some("میلیون") => 1_000_000,
            _ => 1,
        };
        if times >= below || v >= 1000 {
            break;
        }
        (n, below) = (n.checked_add(v * times)?, times);
        let end = took + k + (times > 1) as usize;
        took = end;
        // «و» only if a smaller number follows
        if times == 1 || p[end - 1].stop || p.get(end).is_none_or(|w| w.s != "و" || w.stop) {
            break;
        }
        let more = &p[end + 1..];
        if more.first().is_none_or(|w| value(&w.s).is_none() && figures(&w.s).is_none()) {
            break;
        }
        took += 1;
    }
    // «و» was taken, but the number after it did not fit
    if took > 0 && p[took - 1].s == "و" {
        took -= 1;
    }
    (took > 0).then(|| (n.to_string(), took))
}

/// «سه ممیز یک» at the start of `words`: "۳٫۱", and how many words it took.
fn decimal(words: &[&str], style: &Style) -> Option<Piece> {
    // most words are no number
    let head = plain(words.first()?.split('\u{200c}').next()?);
    if head != "صفر" && !numeric(&head) {
        return None;
    }
    let mut p: Vec<Part> = Vec::new();
    for (at, w) in words.iter().take(24).enumerate() {
        let n = w.split('\u{200c}').count();
        for (i, s) in w.split('\u{200c}').enumerate() {
            p.push(Part { s: plain(s), at, last: i + 1 == n, stop: i + 1 == n && w.ends_with(is_mark) });
        }
    }
    let (left, n) = whole(&p)?;
    if p[n - 1].stop || !p.get(n).is_some_and(|w| POINT.contains(&w.s.as_str()) && !w.stop) {
        return None;
    }
    // «پنج», «چهارده», «صفر پنج», «یک چهار یک پنج»
    let (mut right, mut i, mut ending) = (Vec::<String>::new(), n + 1, "");
    while let Some(w) = p.get(i) {
        let zero = w.s == "صفر";
        let (f, k) = if zero { ("0".into(), 1) } else if let Some(f) = figures(&w.s) { (f, 1) } else if let Some((v, k)) = hundreds(&p[i..]) { (v.to_string(), k) }
            // «سه ممیز یکه»
            else if let Some(v) = w.s.strip_suffix('ه').and_then(value).filter(|_| w.last) { ending = "\u{200c}ه"; (v.to_string(), 1) } else { break };
        // after a figure only figures; after zeros anything
        if f.len() > 1 && right.iter().any(|r| r != "0") {
            break;
        }
        let long = f.len() > 1;
        right.push(f);
        i += k;
        if long || p[i - 1].stop || !ending.is_empty() {
            break;
        }
    }
    // «سه ممیز پنج چهار ممیز شش» are two
    if right.len() > 1 && p.get(i).is_some_and(|w| POINT.contains(&w.s.as_str())) {
        right.pop();
        (i, ending) = (i - 1, "");
    }
    let mut right = right.concat();
    if right.is_empty() {
        return None;
    }
    if ending.is_empty() && !p[i - 1].stop && let Some((_, k)) = p.get(i).and_then(|w| PARTS.iter().find(|k| k.0 == w.s)) && right.len() <= *k {
        right = format!("{right:0>k$}");
        i += 1;
    }
    let at = p[i - 1].at;
    // what is joined to the last word: «پنج‌درصد»
    let rest: Vec<&str> = words[at].split('\u{200c}').skip(p[..i].iter().filter(|q| q.at == at).count()).collect();
    let rest = rest.join("\u{200c}");
    let last = words[at];
    let mark = if !style.punctuation || !rest.is_empty() { "" } else { &last[last.trim_end_matches(is_mark).len()..] };
    let space = match plain(&rest).chars().count() { 0 => "", 1..=2 => "\u{200c}", _ => " " };
    let rest = if style.punctuation { rest.as_str() } else { rest.trim_end_matches(is_mark) };
    let text = if style.digits == Digits::Latin { format!("{left}.{right}") } else { digits(&format!("{left}\u{66b}{right}"), Digits::Persian) };
    Some(Piece { text: format!("{text}{ending}{space}{rest}{mark}"), took: at + 1 })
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
        if !english && let Some(p) = decimal(&words[i..], style) {
            i += p.took;
            out.push(p);
            continue;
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
            // no cut inside a number, unless it has no end
            let inside = ws.len() - took < 24 && (numeric(ws[took - 1]) || plain(ws[took - 1]) == "و" && took > 1 && numeric(ws[took - 2]));
            if ws.len() - took >= 6 && !inside && format!("{first}{rest}") == now && !ABOUT.contains(&plain(ws[took - 1]).as_str()) {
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
    fn decimals() {
        for (a, b) in [
            ("نمره‌ام سه ممیز یک شد", "نمره‌ام ۳٫۱ شد"),
            ("سه ممیزی یک رو میخوام", "۳٫۱ رو میخوام"),
            ("سه مومیز چهارده", "۳٫۱۴"),
            ("عدد پی سه ممیز چهارده است.", "عدد پی ۳٫۱۴ است."),
            ("سه ممیز یک چهار یک پنج نه", "۳٫۱۴۱۵۹"),
            ("صفر ممیز پنج، یا صفر ممیز صفر پنج.", "۰٫۵، یا ۰٫۰۵."),
            ("بیست و سه ممیز هفتاد و پنج درصد", "۲۳٫۷۵ درصد"),
            ("قیمتش هزار و سیصد و بیست و چهار ممیز پنج دلاره", "قیمتش ۱۳۲۴٫۵ دلاره"),
            ("دو ممیز پنج میلیون تومن", "۲٫۵ میلیون تومن"),
            ("سه ممیز پنج صدم و صفر ممیز پنج دهم", "۳٫۰۵ و ۰٫۵"),
            ("دو و سه ممیز یک و چهار ممیز دو", "دو و ۳٫۱ و ۴٫۲"),
            ("سه ممیز پنج چهار ممیز شش", "۳٫۵ ۴٫۶"),
            ("۳ ممیز ۱ و 24 ممیز پنج", "۳٫۱ و ۲۴٫۵"),
            ("سه‌ممیز‌پنج‌درصد شد", "۳٫۵ درصد شد"),
            ("دو هزار و پنج ممیز شیش", "۲۰۰۵٫۶"),
            ("نسخه سه ممیز یکه", "نسخه ۳٫۱\u{200c}ه"),
            ("من فردا با همه‌ی بچه‌های شرکت حرف می‌زنم و می‌گم که رشد ما هزار و سیصد و بیست و چهار ممیز هفتاد و پنج درصد بوده", "من فردا با همه‌ی بچه‌های شرکت حرف می‌زنم و می‌گم که رشد ما ۱۳۲۴٫۷۵ درصد بوده"),
        ] {
            assert_eq!(say("fa", false, a), b);
        }
        assert_eq!(say("latin", false, "سه ممیز چهارده."), "3.14.");
        assert_eq!(say("fa nopunct", false, "سه ممیز چهارده. بعد"), "۳٫۱۴ بعد");
        for t in [
            "ممیز مالیاتی آمد", "هفته ممیز پنج", "سه مومیز", "سه ممیز آمدند", "ساعت سه و نیم", "شش و نیم ریشتر", "ممیز یک پرونده دید", "نه ممیز و نه مدیر", "سه، ممیز یک", "بیست و سه نفر و صد و ده تا",
            "دو و سه و چهار", "هزار و یک شب", "سی و سه پل",
        ] {
            assert_eq!(say("fa", false, t), t);
        }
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
