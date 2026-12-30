//! Translates the lines of a file: translate <folder>/<faen|enfa> <text file> [threads]

fn main() {
    let a: Vec<String> = std::env::args().collect();
    let read = |e: &str| std::fs::read(format!("{}.{e}", a[1])).expect(e);
    let t0 = std::time::Instant::now();
    let t = minevisam_core::translate::Translator::read(&read("model"), &read("lex"), &read("spm"), a[1].ends_with("fa")).expect("model");
    eprintln!("loaded in {} ms", t0.elapsed().as_millis());
    let text = std::fs::read_to_string(&a[2]).expect("text");
    let threads = a.get(3).and_then(|n| n.parse().ok()).unwrap_or(1);
    let t1 = std::time::Instant::now();
    println!("{}", t.text(&text, threads));
    eprintln!("{} lines in {} ms", text.lines().count(), t1.elapsed().as_millis());
}
