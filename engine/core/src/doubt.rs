//! Doubtful words: two recognizers wrote down the same recording; where they do not agree, one of them is wrong.
//! See accuracy-trial/SPEC.md. Nothing of it may be put into the text by itself: the other reading is worse more often than better.

/// A place in the text that is shown, and what the other recognizer has there.
#[derive(Debug, Clone, PartialEq)]
pub struct Doubt {
    /// UTF-16 units from the start of the text, without the marks around the words.
    pub start: usize,
    pub end: usize,
    /// To put in its place. Never empty.
    pub other: String,
}

/// More words than this in a row is no slip of the ear: one of the two has lost its way, or heard somebody else.
const LONGEST: usize = 6;
/// How far apart the two texts may run, in words.
const BAND: usize = 300;

struct Word {
    /// Bytes in the text, without marks.
    start: usize,
    end: usize,
}

/// What is compared: a word, or one of the words a number is read as. `at`: which word it came from.
struct Key {
    s: String,
    at: usize,
}

fn mark(c: char) -> bool {
    !(c.is_alphanumeric() || joins(c))
}

/// Belongs to a word but is not compared: half spaces, vowel signs, the stretch.
fn joins(c: char) -> bool {
    matches!(c, '\u{200c}' | '\u{200d}' | '\u{64b}'..='\u{655}' | '\u{670}' | '\u{640}')
}

fn letter(c: char) -> char {
    match c {
        'آ' | 'أ' | 'إ' | 'ٱ' => 'ا',
        'ي' | 'ى' | 'ئ' => 'ی',
        'ك' => 'ک',
        'ؤ' => 'و',
        'ة' | 'ۀ' => 'ه',
        c => c,
    }
}

const ONES: [&str; 20] = [
    "صفر", "یک", "دو", "سه", "چهار", "پنج", "شش", "هفت", "هشت", "نه", "ده", "یازده", "دوازده", "سیزده", "چهارده",
    "پانزده", "شانزده", "هفده", "هجده", "نوزده",
];
const TENS: [&str; 10] = ["", "ده", "بیست", "سی", "چهل", "پنجاه", "شصت", "هفتاد", "هشتاد", "نود"];
const HUNDREDS: [&str; 10] = ["", "صد", "دویست", "سیصد", "چهارصد", "پانصد", "ششصد", "هفتصد", "هشتصد", "نهصد"];
const LARGE: [(u64, &str); 3] = [(1_000_000_000, "میلیارد"), (1_000_000, "میلیون"), (1000, "هزار")];

/// A number as it is read, without the "و" between its parts.
fn read(n: u64, o: &mut Vec<&'static str>) {
    if let Some((v, w)) = LARGE.iter().find(|(v, _)| n >= *v) {
        if !(*v == 1000 && n / v == 1) {
            read(n / v, o);
        }
        o.push(w);
        if n % v > 0 {
            read(n % v, o);
        }
    } else if n >= 100 {
        o.push(HUNDREDS[n as usize / 100]);
        if n % 100 > 0 {
            read(n % 100, o);
        }
    } else if n >= 20 {
        o.push(TENS[n as usize / 10]);
        if n % 10 > 0 {
            read(n % 10, o);
        }
    } else {
        o.push(ONES[n as usize]);
    }
}

fn number(s: &str) -> bool {
    ONES.contains(&s) || TENS[2..].contains(&s) || HUNDREDS[1..].contains(&s) || LARGE.iter().any(|(_, w)| *w == s)
}

/// Spoken forms of the same number, and one phrase that is written in many ways.
fn same(s: &str) -> &str {
    match s {
        "پونزده" => "پانزده",
        "شونزده" => "شانزده",
        "هیفده" => "هفده",
        "هیجده" | "هژده" => "هجده",
        "شیش" => "شش",
        "شیشصد" => "ششصد",
        "پونصد" => "پانصد",
        "انشالله" | "انشاالله" | "انشااله" => "انشاءالله",
        s => s,
    }
}

fn split(text: &str) -> (Vec<Word>, Vec<Key>) {
    let (mut words, mut keys): (Vec<Word>, Vec<Key>) = (Vec::new(), Vec::new());
    // marks end a word as spaces do: "۱۲/۵" is two
    let mut from = None;
    for (i, c) in text.char_indices().chain([(text.len(), ' ')]) {
        match from {
            None if !mark(c) && !joins(c) => from = Some(i),
            Some(f) if mark(c) => {
                from = None;
                let w = text[f..i].trim_end_matches(joins);
                let at = words.len();
                words.push(Word { start: f, end: f + w.len() });
                let k: String = w.chars().filter(|c| !joins(*c)).map(letter).flat_map(char::to_lowercase).collect();
                let digits: String = k.chars().map_while(|c| c.to_digit(10).or(farsi(c))).map(|d| (b'0' + d as u8) as char).collect();
                match digits.parse::<u64>() {
                    Ok(n) if digits.len() <= 12 => {
                        let mut o = Vec::new();
                        read(n, &mut o);
                        keys.extend(o.into_iter().map(|s| Key { s: s.into(), at }));
                        let rest: String = k.chars().skip(digits.len()).collect();
                        if !rest.is_empty() {
                            keys.push(Key { s: rest, at });
                        }
                    }
                    _ => keys.push(Key { s: same(&k).into(), at }),
                }
            }
            _ => {}
        }
    }
    // "بیست و پنج" is ۲۵
    let drop: Vec<bool> = (0..keys.len()).map(|i| i > 0 && keys[i].s == "و" && number(&keys[i - 1].s) && keys.get(i + 1).is_some_and(|k| number(&k.s))).collect();
    let mut i = 0;
    keys.retain(|_| (!drop[i], i += 1).0);
    (words, keys)
}

fn farsi(c: char) -> Option<u32> {
    match c {
        '۰'..='۹' => Some(c as u32 - '۰' as u32),
        '٠'..='٩' => Some(c as u32 - '٠' as u32),
        _ => None,
    }
}

/// What may follow the plural ها.
const PLURAL: [&str; 13] = ["", "ی", "یی", "م", "ت", "ش", "مون", "تون", "شون", "مان", "تان", "شان", "یم"];

/// The formal and the spoken form of a word made the same (را, رو; می‌کنند, می‌کنن; وقت‌ها, وقتا; خانه, خونه): which of
/// the two was said matters little, and a colour on each of them would hide the ones that count.
fn plain(k: &Key) -> String {
    let s = match k.s.as_str() {
        "را" => return "رو".into(),
        "یک" => return "یه".into(),
        "اگر" => return "اگه".into(),
        "دیگر" => return "دیگه".into(),
        "هم" => return "م".into(),
        // the plural only: گیت‌هاب is not گیتاب
        s => match s.rfind("ها") {
            Some(i) if i > 0 && PLURAL.contains(&&s[i + "ها".len()..]) => format!("{}{}", &s[..i], &s[i + "ه".len()..]),
            _ => s.into(),
        }
        .replace("ان", "ون"),
    };
    // همه‌ی, همه
    let s = s.strip_suffix("هی").filter(|r| !r.is_empty()).map(|r| format!("{r}ه")).unwrap_or(s);
    match s.strip_suffix("ند") {
        Some(r) if r.chars().count() > 1 => format!("{r}ن"),
        _ => s,
    }
}

/// Runs of keys that differ, as (from, to) in `a` and in `b`. Fewest changes, looking only near the diagonal.
fn runs(a: &[Key], b: &[Key]) -> Vec<[usize; 4]> {
    let (n, m) = (a.len(), b.len());
    // row i holds the columns lo(i) ..= lo(i) + width
    let width = 2 * BAND;
    let lo = |i: usize| (if n == 0 { 0 } else { i * m / n }).saturating_sub(BAND);
    const FAR: u32 = u32::MAX / 2;
    let mut step = vec![0u8; (n + 1) * (width + 1)]; // 0: both, 1: only a, 2: only b
    let mut last = vec![FAR; width + 1];
    for i in 0..=n {
        let (l, p) = (lo(i), if i > 0 { lo(i - 1) } else { 0 });
        let mut row = vec![FAR; width + 1];
        let up = |j: usize| if i > 0 && j >= p && j - p <= width { last[j - p] } else { FAR };
        for j in l..=(l + width).min(m) {
            let (mut best, mut s) = (if i == 0 && j == 0 { 0 } else { FAR }, 0);
            if i > 0 && j > 0 {
                best = up(j - 1) + (a[i - 1].s != b[j - 1].s) as u32;
            }
            if i > 0 && up(j) + 1 < best {
                (best, s) = (up(j) + 1, 1);
            }
            if j > l && row[j - l - 1] + 1 < best {
                (best, s) = (row[j - l - 1] + 1, 2);
            }
            row[j - l] = best;
            step[i * (width + 1) + j - l] = s;
        }
        last = row;
    }
    if m < lo(n) || last[m - lo(n)] >= FAR {
        return Vec::new();
    }
    let (mut i, mut j) = (n, m);
    let mut out: Vec<[usize; 4]> = Vec::new();
    while i > 0 || j > 0 {
        let s = step[i * (width + 1) + j - lo(i)];
        let (pi, pj) = (i - (s != 2) as usize, j - (s != 1) as usize);
        if s != 0 || a[pi].s != b[pj].s {
            match out.last_mut() {
                Some(r) if r[0] == i && r[2] == j => (r[0], r[2]) = (pi, pj),
                _ => out.push([pi, i, pj, j]),
            }
        }
        (i, j) = (pi, pj);
    }
    out.reverse();
    out
}

/// The doubtful words of `shown`, first to last, none overlapping. `other`: the same recording by the other recognizer.
pub fn doubts(shown: &str, other: &str) -> Vec<Doubt> {
    let ((aw, ak), (bw, bk)) = (split(shown), split(other));
    if ak.is_empty() || bk.is_empty() {
        return Vec::new();
    }
    let mut out: Vec<Doubt> = Vec::new();
    let (mut bytes, mut units) = (0, 0);
    let mut unit = |b: usize| {
        units += shown[bytes..b].encode_utf16().count();
        bytes = b;
        units
    };
    let mut done = 0; // words of `shown` already used
    for [a0, a1, b0, b1] in runs(&ak, &bk) {
        // only one of them wrote something there: mostly small words, and nothing to put a colour on or to put in its place
        if a0 == a1 || b0 == b1 || a1 - a0 > LONGEST || b1 - b0 > LONGEST {
            continue;
        }
        // the same letters with other spaces: می شود, می‌شود
        let all = |k: &[Key]| k.iter().map(|k| k.s.as_str()).collect::<String>();
        let spoken = |k: &[Key]| k.iter().map(plain).collect::<String>();
        if all(&ak[a0..a1]) == all(&bk[b0..b1]) || spoken(&ak[a0..a1]) == spoken(&bk[b0..b1]) {
            continue;
        }
        // a number is one word but several keys: take all of it
        let (f, t) = (ak[a0].at, ak[a1 - 1].at);
        if f < done {
            continue;
        }
        let (g, u) = (bk[b0].at, bk[b1 - 1].at);
        done = t + 1;
        out.push(Doubt { start: unit(aw[f].start), end: unit(aw[t].end), other: other[bw[g].start..bw[u].end].into() });
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    fn pairs(a: &str, b: &str) -> Vec<(String, String)> {
        let u: Vec<u16> = a.encode_utf16().collect();
        doubts(a, b).into_iter().map(|d| (String::from_utf16(&u[d.start..d.end]).unwrap(), d.other)).collect()
    }

    fn one(a: &str, b: &str, shown: &str, other: &str) {
        assert_eq!(pairs(a, b), [(shown.to_string(), other.to_string())], "{a} / {b}");
    }

    #[test]
    fn a_misheard_word() {
        one("من چند روزه تأخیر دارم.", "من چنل تأخیر دارم", "چند روزه", "چنل");
        one("سلام، «امتهان» دارم!", "سلام امتحان دارم", "امتهان", "امتحان"); // the marks stay outside
    }

    #[test]
    fn only_spelling() {
        for (a, b) in [
            ("می‌شود گفت.", "می شود گفت"),
            ("کتابِ علي", "کتاب علی"),
            ("سال ۱۳۹۳ بود", "سال هزار و سیصد و نود و سه بود"),
            ("۲۵ نفر", "بیست و پنج نفر"),
            ("این را می‌کنند", "این رو می‌کنن"),
            ("وقت‌ها خانه", "وقتا خونه"),
            ("همه‌ی ما", "همه ما"),
            ("GitHub خوبه", "github خوبه"),
        ] {
            assert_eq!(pairs(a, b), [], "{a} / {b}");
        }
        one("روی گیت‌هاب", "روی گیتاب", "گیت‌هاب", "گیتاب");
    }

    #[test]
    fn numbers_whole() {
        one("ساعت ۱۲۵ شد", "ساعت ۱۲۶ شد", "۱۲۵", "۱۲۶");
        one("سال ۱۱۹۳ بود", "سال ۱۳۹۳ بود", "۱۱۹۳", "۱۳۹۳");
    }

    #[test]
    fn nothing_to_offer() {
        assert_eq!(pairs("", "سلام"), []);
        assert_eq!(pairs("سلام", ""), []);
        assert_eq!(pairs("سلام خوبی", "سلام"), []); // only one has it
        assert_eq!(pairs("یک دو سه گل بلبل سنبل درخت برگ ریشه", "کاملا حرف دیگری شنیده شد اینجا نه آن حرف"), []);
    }

    #[test]
    fn places_count_as_utf16() {
        let d = doubts("😀 گل سرخ", "😀 دل سرخ");
        assert_eq!((d[0].start, d[0].end), (3, 5));
    }

    #[test]
    fn long_and_in_order() {
        let a: String = (0..20000).map(|i| if i % 50 == 7 { "گل ".into() } else { format!("کلمه{} ", "ابپتثجچحخدذرز".chars().nth(i % 13).unwrap()) }).collect();
        let b = a.replace("گل", "دل");
        let d = doubts(&a, &b);
        assert_eq!(d.len(), 400);
        assert!(d.windows(2).all(|w| w[0].end <= w[1].start));
    }
}
