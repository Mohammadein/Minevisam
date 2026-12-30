//! doubt <shown.txt> <other.txt>: lines "name <tab> text"; prints "name <tab> start <tab> end <tab> shown <tab> other".
fn main() {
    let a: Vec<String> = std::env::args().skip(1).collect();
    let read = |f: &str| -> Vec<(String, String)> {
        std::fs::read_to_string(f).unwrap().lines().filter_map(|l| l.split_once('\t')).map(|(k, t)| (k.trim_end_matches(".wav").into(), t.into())).collect()
    };
    let (x, y) = (read(&a[0]), read(&a[1]));
    let t = std::time::Instant::now();
    for (k, s) in &x {
        let Some((_, o)) = y.iter().find(|(q, _)| q == k) else { continue };
        let u: Vec<u16> = s.encode_utf16().collect();
        for d in doubt::doubts(s, o) {
            println!("{k}\t{}\t{}\t{}\t{}", d.start, d.end, String::from_utf16(&u[d.start..d.end]).unwrap(), d.other);
        }
    }
    eprintln!("{:.0} ms", t.elapsed().as_secs_f64() * 1e3);
}
