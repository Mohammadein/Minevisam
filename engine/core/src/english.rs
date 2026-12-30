//! English words inside Persian speech. The recognizer hears them but writes them in Persian letters ("آپدیت"); known
//! ones are written in English instead ("update"), and made a little easier to recognize.

use std::collections::HashMap;

const LIST: &str = include_str!("english.tsv");

#[derive(Default)]
pub struct Map {
    /// Spelling, as words -> English.
    words: HashMap<Vec<String>, String>,
    longest: usize,
    /// Words the user only wants recognized, written as they are.
    prefer: Vec<String>,
}

/// Letters that spellings differ in, made the same.
fn key(w: &str) -> String {
    w.chars()
        .filter(|c| *c != '\u{200c}' && !('\u{64b}'..='\u{652}').contains(c))
        .map(|c| match c {
            'آ' | 'أ' | 'إ' => 'ا',
            'ئ' | 'ي' => 'ی',
            'ك' => 'ک',
            c => c,
        })
        .collect()
}

fn is_mark(c: char) -> bool {
    matches!(c, '.' | '،' | ',' | '؟' | '?' | '!' | ':' | '؛' | '"' | '«' | '»' | '(' | ')' | '…')
}

impl Map {
    /// `user`: lines "English = فارسی, فارسی", or just a word.
    pub fn new(user: &str, list: bool) -> Map {
        let mut m = Map::default();
        if list {
            for l in LIST.lines().filter(|l| !l.starts_with('#')) {
                if let Some((en, fa)) = l.split_once('\t') {
                    m.add(en, fa);
                }
            }
        }
        for l in user.lines().map(str::trim).filter(|l| !l.is_empty()) {
            match l.split_once('=') {
                Some((en, fa)) => m.add(en.trim(), fa),
                None => m.prefer.push(l.into()),
            }
        }
        m
    }

    fn add(&mut self, en: &str, fa: &str) {
        for s in fa.split([',', '،']).map(str::trim).filter(|s| !s.is_empty()) {
            let k: Vec<String> = s.split(' ').map(key).collect();
            self.longest = self.longest.max(k.len());
            self.words.insert(k, en.into());
            self.prefer.push(s.into());
        }
    }

    /// What to listen for.
    pub fn spoken(&self) -> Vec<&str> {
        self.prefer.iter().map(String::as_str).collect()
    }

    /// `text` with the known words in English; spaces, punctuation and endings like «‌ها» stay.
    pub fn apply(&self, text: &str) -> String {
        if self.words.is_empty() {
            return text.into();
        }
        let ws: Vec<&str> = text.split(' ').collect();
        let mut out: Vec<String> = Vec::with_capacity(ws.len());
        let mut i = 0;
        'words: while i < ws.len() {
            for n in (1..=self.longest.min(ws.len() - i)).rev() {
                if let Some(s) = self.find(&ws[i..i + n]) {
                    out.push(s);
                    i += n;
                    continue 'words;
                }
            }
            out.push(ws[i].into());
            i += 1;
        }
        out.join(" ")
    }

    fn find(&self, ws: &[&str]) -> Option<String> {
        let first = ws[0].trim_start_matches(is_mark);
        let before = &ws[0][..ws[0].len() - first.len()];
        let end = if ws.len() == 1 { first } else { ws[ws.len() - 1] };
        let last = end.trim_end_matches(is_mark);
        let after = &end[last.len()..];
        // only the outer words may have marks: "گوگل، میت" is not one name
        if last.is_empty() || (ws.len() > 1 && (ws[0].ends_with(is_mark) || ws[1..ws.len() - 1].iter().any(|w| w.contains(is_mark)))) {
            return None;
        }
        let look = |l: &str| {
            let mut k: Vec<String> = Vec::with_capacity(ws.len());
            if ws.len() > 1 {
                k.push(key(first));
                k.extend(ws[1..ws.len() - 1].iter().map(|w| key(w)));
            }
            k.push(key(l));
            self.words.get(&k)
        };
        if let Some(en) = look(last) {
            return Some(format!("{before}{en}{after}"));
        }
        // an ending joined with a half space
        let mut cut = last.len();
        while let Some(z) = last[..cut].rfind('\u{200c}') {
            if matches!(key(last[z..].trim_start_matches('\u{200c}')).as_str(), "ها" | "های" | "هایی" | "هایم" | "هایت" | "هایش" | "هام" | "هاش" | "ای" | "ام" | "ات" | "اش" | "مان" | "شان" | "تر") {
                if let Some(en) = look(&last[..z]) {
                    return Some(format!("{before}{en}{}{after}", &last[z..]));
                }
            }
            cut = z;
        }
        None
    }
}

#[cfg(test)]
mod tests {
    use super::Map;

    #[test]
    fn known_words() {
        let m = Map::new("Benevis = بنویس\nلاهیجان", true);
        assert_eq!(m.apply(" باید برنامه را آپدیت کنی."), " باید برنامه را update کنی.");
        assert_eq!(m.apply("یک پول ریکوئست، بزن"), "یک pull request، بزن");
        assert_eq!(m.apply("گوگل، میت"), "Google، میت");
        assert_eq!(m.apply("گوگل میت؟"), "Google Meet؟");
        assert_eq!(m.apply("فیچر\u{200c}های «دیتابیس»"), "feature\u{200c}های «database»");
        assert_eq!(m.apply("بک\u{200c}اند و بک اند"), "backend و backend");
        assert_eq!(m.apply("سلام، بنویس!"), "سلام، Benevis!");
        assert_eq!(m.apply("لاهیجان باگت خرید"), "لاهیجان باگت خرید");
        assert_eq!(Map::new("", false).apply("آپدیت"), "آپدیت");
    }
}
