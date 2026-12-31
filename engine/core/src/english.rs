//! English words inside Persian speech. The recognizer hears them but writes them in Persian letters ("آپدیت"); known
//! ones are written in English instead ("update"). Only the user's own words are also made a little easier to recognize:
//! expecting the whole list brought in words nobody said, and no better text (accuracy-trial/english).

use std::collections::HashMap;

const LIST: &str = include_str!("english.tsv");

/// Endings that people join to a word without a half space; checked by accuracy-trial/english/check.py.
const JOINED: [&str; 31] = [
    "هاشون", "هامون", "هاتون", "هایی", "هاشو", "هامو", "هاتو", "هارو", "شونو", "مونو", "تونو", "های", "هاش", "هام", "هات", "شون",
    "مون", "تون", "ها", "شو", "مو", "تو", "م", "ش", "ت", "ه", "ی", "ای", "اشو", "اش", "ا",
];

/// The list as the apps show it, one word a line: English, tab, its spellings with commas.
pub fn lines() -> String {
    list().map(|(en, fa)| format!("{en}\t{fa}\n")).collect()
}

fn list() -> impl Iterator<Item = (&'static str, &'static str)> {
    LIST.lines().filter(|l| !l.starts_with(['#', '!'])).filter_map(|l| l.split_once('\t'))
}

#[derive(Default)]
pub struct Map {
    /// Spelling, as words -> English; none: it stays as it is.
    words: HashMap<Vec<String>, Option<String>>,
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

fn spellings(fa: &str) -> impl Iterator<Item = &str> {
    fa.split([',', '،']).map(str::trim).filter(|s| !s.is_empty())
}

impl Map {
    /// `user`: lines "English = فارسی, فارسی", or just a word; "-English" keeps a word of the list in Persian letters.
    pub fn new(user: &str, with_list: bool) -> Map {
        let mut m = Map::default();
        if with_list {
            let off: Vec<String> = user.lines().filter_map(|l| l.trim().strip_prefix('-')).map(|w| w.trim().to_lowercase()).collect();
            for (en, fa) in list().filter(|(en, _)| !off.contains(&en.to_lowercase())) {
                m.add(Some(en), fa);
            }
            for l in LIST.lines().filter_map(|l| l.strip_prefix("!\t")) {
                m.add(None, l);
            }
        }
        for l in user.lines().map(str::trim).filter(|l| !l.is_empty() && !l.starts_with('-')) {
            match l.split_once('=') {
                Some((en, fa)) => {
                    m.add(Some(en.trim()), fa);
                    m.prefer.extend(spellings(fa).map(String::from));
                }
                None => m.prefer.push(l.into()),
            }
        }
        m
    }

    fn add(&mut self, en: Option<&str>, fa: &str) {
        for s in spellings(fa) {
            let k: Vec<String> = s.split(' ').map(key).collect();
            self.longest = self.longest.max(k.len());
            self.words.insert(k, en.map(String::from));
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
            return Some(en.as_ref().map_or_else(|| ws.join(" "), |en| format!("{before}{en}{after}")));
        }
        // an ending joined with a half space
        let mut cut = last.len();
        while let Some(z) = last[..cut].rfind('\u{200c}') {
            if matches!(key(last[z..].trim_start_matches('\u{200c}')).as_str(), "ها" | "های" | "هایی" | "هایم" | "هایت" | "هایش" | "هام" | "هاش" | "ای" | "ام" | "ات" | "اش" | "مان" | "شان" | "تر") {
                if let Some(Some(en)) = look(&last[..z]) {
                    return Some(format!("{before}{en}{}{after}", &last[z..]));
                }
            }
            cut = z;
        }
        // an ending joined to it: «ددلاینش»
        for e in JOINED {
            let Some(l) = last.strip_suffix(e) else { continue };
            // the shorter the word, the more of these are other words
            if key(l).chars().count() < if e.starts_with('ا') { 4 } else { 3 } {
                continue;
            }
            if let Some(Some(en)) = look(l) {
                return Some(format!("{before}{en}\u{200c}{e}{after}"));
            }
        }
        // «فیچرو» is «فیچر رو»
        if let Some(l) = last.strip_suffix('و')
            && key(l).chars().count() >= 3
            && let Some(Some(en)) = look(l)
        {
            return Some(format!("{before}{en} رو{after}"));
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

    fn check(m: &Map, all: &[(&str, &str)]) {
        for (a, b) in all {
            assert_eq!(m.apply(a), *b);
        }
    }

    #[test]
    fn everyday_words() {
        check(&Map::new("", true), &[
            ("خیلی افورت گذاشتم.", "خیلی effort گذاشتم."),
            ("سایز مدیوم داری یا فقط لارج مونده؟", "size medium داری یا فقط large مونده؟"),
            ("اوضاع نرمال نیست", "اوضاع normal نیست"),
            ("با فست فود و گرین کارت", "با fast food و green card"),
        ]);
    }

    #[test]
    fn joined_endings() {
        check(&Map::new("", true), &[
            ("ددلاینش فرداست", "deadline\u{200c}ش فرداست"),
            ("این لباس لارجه، مدیومش رو بیار", "این لباس large\u{200c}ه، medium\u{200c}ش رو بیار"),
            ("فیچرو تموم کردم", "feature رو تموم کردم"),
            ("فیچرهاشون و کامنتاش", "feature\u{200c}هاشون و comment\u{200c}اش"),
        ]);
    }

    /// Whoever says these means the Persian word.
    #[test]
    fn persian_stays() {
        let m = Map::new("", true);
        for t in [
            "باید این کار را بکند.", "چهارشنبه سوری با یک شهروند سوری", "هرج و مرج شد", "نه تنها او، بلکه من", "لوله و مودم و باگت خریدم",
            "اسم من رو تو منو نوشت", "بیماری آسم", "وقتش هدر رفت", "یه سیب کال", "سیل آمد", "دنیای فانی", "تمام شد", "حرف جیم", "باتو هستم",
            "فایل و مدل و تیم و ایمیل و هتل",
        ] {
            assert_eq!(m.apply(t), t);
        }
        assert_eq!(m.apply("برنچ رو مرج کن"), "branch رو merge کن");
    }

    #[test]
    fn turned_back() {
        let m = Map::new("-effort\n- normal\n-google meet\nنرم = نرمال نو", true);
        check(&m, &[("افورت نرمال مدیوم", "افورت نرمال medium"), ("گوگل میت", "Google میت"), ("افورتش", "افورتش")]);
        assert_eq!(m.spoken(), ["نرمال نو"]); // of the list nothing is expected
        assert_eq!(Map::new("-effort\neffort = افورت", true).apply("افورت"), "effort"); // the user's own word counts
    }

    #[test]
    fn list_is_in_order() {
        let mut seen = std::collections::HashMap::new();
        for l in super::LIST.lines().filter(|l| !l.is_empty() && !l.starts_with('#')) {
            let (en, fa) = l.split_once('\t').unwrap_or_else(|| panic!("no tab: {l}"));
            assert!(!en.trim().is_empty() && en.trim() == en && !fa.contains('\t'), "{l}");
            for s in fa.split(',') {
                assert!(!s.is_empty() && s.trim() == s, "{l}");
                if let Some(old) = seen.insert(super::key(s), en) {
                    panic!("{s}: {old} and {en}");
                }
            }
        }
        assert!(super::lines().lines().count() > 300);
    }
}
