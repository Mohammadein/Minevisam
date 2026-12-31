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

// ---- Letters
// People spell short names («جی پی تی») and say single letters («آر یا ام»). Many names of letters are Persian words too
// (ام، بی: without، سی: thirty، دی: a month، کی: who، او: he or she), so what is around them decides:
// - two or more in a row are a short name, if it is listed or one of them is no Persian word;
// - one alone: if it is listed (آر، ایکس), if it is joined by «یا», «و» or a comma to such a one, or after CUES.

/// Name, letter, and whether it is no everyday Persian word.
const LETTERS: [(&str, char, bool); 30] = [
    ("ای", 'A', false), ("بی", 'B', false), ("سی", 'C', false), ("دی", 'D', false), ("ایی", 'E', false), ("اف", 'F', true),
    ("جی", 'G', true), ("اچ", 'H', true), ("ایچ", 'H', true), ("آی", 'I', true), ("کی", 'K', false), ("ال", 'L', false),
    ("ام", 'M', false), ("ان", 'N', false), ("او", 'O', false), ("پی", 'P', false), ("کیو", 'Q', true), ("آر", 'R', true),
    ("ار", 'R', true), ("اس", 'S', true), ("تی", 'T', true), ("یو", 'U', true), ("وی", 'V', false), ("دبلیو", 'W', true),
    ("دابلیو", 'W', true), ("ایکس", 'X', true), ("وای", 'Y', false), ("زد", 'Z', false), ("زی", 'Z', false), ("جِی", 'J', true),
];
/// Never the first or last of a row when they stand apart: «او اس ام اس زد» is he, SMS, sent.
const APART: [char; 5] = ['O', 'K', 'V', 'Y', 'Z'];
/// Before one letter: the letters that are meant there.
const CUES: [(&str, &str); 7] = [
    ("حرف", "LMNTDIQ"), ("حروف", "LMNTDIQ"), ("سایز", "SML"), ("ویتامین", "BCD"), ("هپاتیت", "BC"), ("پلن", "B"), ("درایو", "CD"),
];
/// «بی» is "without" unless one of these follows it, or nothing.
const AFTER_B: [&str; 9] = ["رو", "را", "هم", "و", "یا", "که", "داره", "دارم", "است"];

fn letter(w: &str) -> Option<(char, bool)> {
    let w: String = w.chars().filter(|c| !('\u{64b}'..='\u{652}').contains(c)).map(|c| if c == 'ي' { 'ی' } else if c == 'ك' { 'ک' } else { c }).collect();
    LETTERS.iter().find(|l| l.0 == w).map(|l| (l.1, l.2))
}

/// The word without the marks around it, and those.
fn bare(w: &str) -> (&str, &str, &str) {
    let a = w.trim_start_matches(is_mark);
    let b = a.trim_end_matches(is_mark);
    (&w[..w.len() - a.len()], b, &a[b.len()..])
}

#[derive(Default)]
pub struct Map {
    /// Spelling, as words -> English; none: it stays as it is.
    words: HashMap<Vec<String>, Option<String>>,
    longest: usize,
    /// With the list; without it there are no letters either.
    letters: bool,
    /// Taken out of the list by the user, in small letters.
    off: Vec<String>,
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
            m.letters = true;
            m.off = user.lines().filter_map(|l| l.trim().strip_prefix('-')).map(|w| w.trim().to_lowercase()).collect();
            for (en, fa) in list() {
                m.add((!m.off.contains(&en.to_lowercase())).then_some(en), fa);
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
        let mut single = vec![false; ws.len()]; // one letter alone, by the place in `out`
        let mut from = Vec::with_capacity(ws.len()); // the place in `ws`
        'words: while i < ws.len() {
            from.push(i);
            let row = self.row(&ws[i..]);
            for n in (1..=self.longest.min(ws.len() - i)).rev() {
                if let Some((s, k)) = row.as_ref().filter(|r| r.1 >= n) {
                    out.push(s.clone());
                    i += k;
                    continue 'words;
                }
                // not in the list, where «آف» is the same word
                let (before, w, after) = bare(ws[i]);
                let f = n == 1 && self.letters && letter(w) == Some(('F', true)) && !self.off.contains(&"f".into());
                if let Some(s) = if f { Some(format!("{before}F{after}")) } else { self.find(&ws[i..i + n]) } {
                    single[out.len()] = self.letters && n == 1 && s != ws[i] && letter(w).is_some();
                    out.push(s);
                    i += n;
                    continue 'words;
                }
            }
            out.push(ws[i].into());
            i += 1;
        }
        if self.letters {
            self.alone(&ws, &from, &mut out, &mut single);
        }
        out.join(" ")
    }

    /// Two or more letters at the start of `ws`, as a short name, and how many words they are.
    fn row(&self, ws: &[&str]) -> Option<(String, usize)> {
        if !self.letters {
            return None;
        }
        // (letter, no Persian word, stands apart) and where each word ends; an ending of the last word
        let (mut all, mut ends): (Vec<(char, bool, bool)>, Vec<(usize, String)>) = (Vec::new(), Vec::new());
        let mut names: Vec<String> = Vec::new();
        for (i, w) in ws.iter().enumerate() {
            let (before, w, after) = bare(w);
            if i > 0 && !before.is_empty() {
                break;
            }
            let parts: Vec<&str> = w.split('\u{200c}').collect();
            let n = parts.iter().take_while(|p| letter(p).is_some()).count();
            for p in &parts[..n] {
                let (c, sure) = letter(p)?;
                all.push((c, sure, parts.len() == 1));
                names.push(key(p));
            }
            let rest = parts[n..].join("\u{200c}");
            if rest.is_empty() {
                ends.push((all.len(), after.into()));
                if after.is_empty() { continue } else { break }
            }
            if n > 0 && JOINED.contains(&rest.as_str()) {
                ends.push((all.len(), format!("\u{200c}{rest}{after}"))); // جی‌پی‌تی‌ها
            } else if let Some(p) = parts[n..].first().filter(|_| parts.len() == n + 1) {
                // «جی پی تیه»; after a half space more endings are clear
                let e = JOINED.iter().find_map(|e| p.strip_suffix(e).and_then(letter).filter(|l| l.1 && (n > 0 || *e == "ه" && l.0 != 'R')).map(|l| (l, *e, p)));
                if let Some(((c, sure), e, p)) = e {
                    all.push((c, sure, parts.len() == 1));
                    names.push(key(p.strip_suffix(e).unwrap_or(p)));
                    ends.push((all.len(), format!("\u{200c}{e}{after}")));
                }
            }
            break;
        }
        let before = bare(ws[0]).0;
        for (i, (n, after)) in ends.iter().enumerate().rev().filter(|(_, e)| e.0 >= 2) {
            let give = |en: &str, after: &str| Some((format!("{before}{en}{after}"), i + 1));
            match self.words.get(&names[..*n]) {
                Some(Some(en)) => return give(en, after),
                Some(None) => return Some((ws[..=i].join(" "), i + 1)),
                None => {}
            }
            // «پی‌دی‌اف‌ام» is mine, no letter M
            if matches!(all[n - 1].0, 'M' | 'A') && !all[n - 1].2 && let Some(Some(en)) = self.words.get(&names[..n - 1]) {
                let own = ws[i].rfind('\u{200c}').map_or("", |z| &ws[i][z..]);
                return give(en, own);
            }
            let row = &all[..*n];
            let apart = |l: &(char, bool, bool)| l.2 && APART.contains(&l.0);
            let en: String = row.iter().map(|l| l.0).collect();
            if row.iter().any(|l| l.1) && !apart(&row[0]) && !apart(&row[n - 1]) {
                return if self.off.contains(&en.to_lowercase()) { Some((ws[..=i].join(" "), i + 1)) } else { give(&en, after) };
            }
        }
        None
    }

    /// Letters that are Persian words too, each alone: beside one that is not, and after words like «سایز».
    fn alone(&self, ws: &[&str], from: &[usize], out: &mut [String], single: &mut [bool]) {
        let word = |o: usize| from.get(o).map_or(("", "", ""), |&i| bare(ws[i]));
        // the letter before the word at `o`, if they are joined
        let linked = |a: usize, b: usize| b == a + 1 && word(a).2 == "،" || b == a + 2 && word(a).2.is_empty() && matches!(word(a + 1), ("", "یا" | "و", ""));
        loop {
            let mut more = false;
            for o in 0..out.len() {
                let (before, w, after) = word(o);
                if single[o] || out[o] != ws[from[o]] {
                    continue;
                }
                let Some((c, _)) = letter(w) else { continue };
                if self.off.contains(&c.to_lowercase().to_string()) {
                    continue;
                }
                let next = word(o + 1).1;
                let ends = !after.is_empty() || next.is_empty();
                let clear = match c {
                    'B' => ends || AFTER_B.contains(&next),
                    'A' | 'C' | 'D' | 'P' => ends || matches!(next, "یا" | "و"),
                    c => !APART.contains(&c),
                };
                let beside = clear && [1, 2].iter().any(|d| o >= *d && single[o - d] && linked(o - d, o) || o + d < out.len() && single[o + d] && linked(o, o + d));
                let cue = o > 0 && word(o - 1).2.is_empty() && (c != 'B' || clear) && CUES.iter().any(|(k, l)| *k == word(o - 1).1 && l.contains(c));
                if beside || cue {
                    out[o] = format!("{before}{c}{after}");
                    single[o] = true;
                    more = true;
                }
            }
            if !more {
                return;
            }
        }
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
        check(&m, &[("افورت نرمال مدیوم", "افورت نرمال medium"), ("گوگل میت", "گوگل میت"), ("گوگل", "Google"), ("افورتش", "افورتش")]);
        assert_eq!(m.spoken(), ["نرمال نو"]); // of the list nothing is expected
        assert_eq!(Map::new("-effort\neffort = افورت", true).apply("افورت"), "effort"); // the user's own word counts
    }

    #[test]
    fn letters() {
        check(&Map::new("", true), &[
            ("مثلا من وقتی گفتم آر یا ام انگلیسیش نوشته بشه", "مثلا من وقتی گفتم R یا M انگلیسیش نوشته بشه"),
            ("با چت جی پی تی نوشتم", "با ChatGPT نوشتم"),
            ("جی پی تی چهار، یه ال ال ام خوبه", "GPT چهار، یه ال ال ام خوبه"), // no sure letter, not listed
            ("او اس ام اس زد", "او SMS زد"),
            ("آی‌پی رو با اف تی پی فرستاد.", "IP رو با FTP فرستاد."),
            ("پی دی اف‌ها و پی‌دی‌اف‌ام", "PDF\u{200c}ها و PDF\u{200c}ام"),
            ("این جی پی تیه", "این GPT\u{200c}ه"),
            ("سایز ام یا ال داری؟ ایکس ال هم خوبه", "size M یا L داری؟ XL هم خوبه"),
            ("ویتامین سی و پلن بی", "ویتامین C و plan B"),
            ("حرف ام رو بنویس", "حرف M رو بنویس"),
            ("آر یا کیو", "R یا Q"),
            ("«ایکس، ام، سی»", "«X، M، C»"),
            ("سی ان ان و بی‌بی‌سی و سی‌دی", "CNN و BBC و CD"),
        ]);
        check(&Map::new("-R\n-GPT\n-FTP", true), &[("آر یا ام", "آر یا ام"), ("اف تی پی", "اف تی پی"), ("ایکس یا آر", "X یا آر"), ("سی ای او", "CEO")]);
        assert_eq!(Map::new("-ceo", true).apply("سی ای او شد"), "سی ای او شد");
        check(&Map::new("", true), &[("روز آف", "روز off"), ("گزینه اف", "گزینه F")]);
        assert_eq!(Map::new("", false).apply("جی پی تی"), "جی پی تی");
    }

    #[test]
    fn letters_that_are_words() {
        let m = Map::new("", true);
        for t in [
            "سی‌ام دی ماه بود", "سی ام دی ماه", "آره، کی او رو دید؟", "بی او نمی‌رم", "ای وای بی ادب", "من ام، تو کی‌ای؟", "سی و دو نفر", "در پی او رفت",
            "وی در دی ماه آمد", "با حرف او موافقم", "حرف بی ربط نزن", "پلن", "اون‌ها کی‌ان", "سیم و بیم و پیش", "ای کی او رو زد", "گوشی‌ام خراب شد",
            "سیدی پیام داد", "آی دلم", "وای وای وای", "ویتامین بی ضرر", "استان کیو شمالی",
        ] {
            assert_eq!(m.apply(t).replace("plan", "پلن"), t);
        }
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
