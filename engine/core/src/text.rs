//! Small fixes to the model's words so that Persian text looks as people type it.

/// Arabic letter forms to the Persian ones, no stray direction marks, and «الان» as everybody types it.
pub fn clean(w: &str) -> String {
    w.trim()
        .chars()
        .filter(|c| !matches!(c, '\u{200e}' | '\u{200f}' | '\u{202a}'..='\u{202e}' | '\u{feff}'))
        .map(|c| match c {
            'ي' | 'ى' => 'ی',
            'ك' => 'ک',
            c => c,
        })
        .collect::<String>()
        .replace("الآن", "الان")
}

#[cfg(test)]
mod tests {
    use super::clean;

    #[test]
    fn persian_letters() {
        assert_eq!(clean(" علي "), "علی");
        assert_eq!(clean("كتاب"), "کتاب");
        assert_eq!(clean("می\u{200c}روم"), "می\u{200c}روم");
        assert_eq!(clean("Hello,"), "Hello,");
        assert_eq!(clean("الآن،"), "الان،");
        assert_eq!(clean("قرآن"), "قرآن");
    }
}
