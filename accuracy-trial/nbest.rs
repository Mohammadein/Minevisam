//! nbest <model> <vad> <lang index> <beam> <list of wavs>: one JSON-ish line per hypothesis
use minevisam_core::Engine;
fn wav(path: &str) -> Vec<f32> {
    let b = std::fs::read(path).expect("wav");
    let u16at = |i: usize| u16::from_le_bytes([b[i], b[i + 1]]);
    let u32at = |i: usize| u32::from_le_bytes([b[i], b[i + 1], b[i + 2], b[i + 3]]) as usize;
    let (mut i, mut fmt, mut bits) = (12, 1, 16);
    while i + 8 <= b.len() {
        let n = u32at(i + 4);
        match &b[i..i + 4] {
            b"fmt " => {
                fmt = u16at(i + 8);
                bits = u16at(i + 22);
                assert!(u16at(i + 10) == 1 && u32at(i + 12) == 16000, "need 16 kHz mono");
            }
            b"data" => {
                let d = &b[i + 8..(i + 8 + n).min(b.len())];
                return match (fmt, bits) {
                    (_, 16) => d.chunks_exact(2).map(|c| i16::from_le_bytes([c[0], c[1]]) as f32 / 32768.0).collect(),
                    (_, 32) => d.chunks_exact(4).map(|c| f32::from_le_bytes([c[0], c[1], c[2], c[3]])).collect(),
                    _ => panic!("unsupported wav"),
                };
            }
            _ => {}
        }
        i += 8 + n + (n & 1);
    }
    panic!("no data")
}
fn main() {
    let a: Vec<String> = std::env::args().skip(1).collect();
    let e = Engine::load(&a[0], &a[1], 4).unwrap();
    let (lang, beam): (usize, usize) = (a[2].parse().unwrap(), a[3].parse().unwrap());
    for f in std::fs::read_to_string(&a[4]).unwrap().lines() {
        let mut x = wav(f);
        x.resize(x.len() + 12800, 0.0);
        let t = std::time::Instant::now();
        let h = e.models().nbest(lang, &x, beam);
        eprintln!("{:.3}\t{:.3}", x.len() as f64 / 16000.0, t.elapsed().as_secs_f64());
        for (s, ws) in h {
            let w: Vec<String> = ws.iter().map(|(w, s, m)| format!("{w}|{s:.3}|{m:.3}")).collect();
            println!("{}\t{s:.4}\t{}", f.rsplit(['/', '\\']).next().unwrap(), w.join(" ").replace('\n', " "));
        }
    }
}
