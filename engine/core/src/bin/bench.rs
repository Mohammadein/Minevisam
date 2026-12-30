//! bench <model.tzf> <vad.onnx> <lang> [--live] <wav>...   (16 kHz mono, 16-bit or float)
//! Feeds each file in 100 ms pieces as a microphone would and prints the text and the time it took.

use std::time::Instant;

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

fn write(text: &mut String, u: &minevisam_core::Update) {
    let keep = text.encode_utf16().count() - u.back;
    *text = String::from_utf16_lossy(&text.encode_utf16().take(keep).collect::<Vec<_>>()) + &u.commit;
}

fn main() {
    let a: Vec<String> = std::env::args().skip(1).collect();
    let live = a.iter().any(|x| x == "--live");
    let a: Vec<String> = a.into_iter().filter(|x| x != "--live").collect();
    let t = Instant::now();
    #[cfg(windows)]
    if std::env::var("FAST").is_ok() {
        eprintln!("full speed: {}", minevisam_core::power::full_speed(true));
    }
    let threads = std::env::var("THREADS").ok().and_then(|t| t.parse().ok()).unwrap_or(4);
    let e = Engine::load(&a[0], &a[1], threads).expect("load");
    eprintln!("load {:.0} ms, langs {:?}", t.elapsed().as_secs_f64() * 1e3, e.langs());
    // several recordings at the same time, on the one model
    if let Some(n) = std::env::var("ATONCE").ok().and_then(|n| n.parse::<usize>().ok()) {
        let x = wav(&a[3]);
        let t = Instant::now();
        let texts: Vec<String> = std::thread::scope(|s| {
            let one = || {
                let mut d = e.dictate(&a[2], false, true, "", "file").expect("session");
                let mut text = String::new();
                x.chunks(16000).for_each(|c| write(&mut text, &d.push(c)));
                write(&mut text, &d.finish());
                text
            };
            let all: Vec<_> = (0..n).map(|_| s.spawn(one)).collect();
            all.into_iter().map(|h| h.join().unwrap()).collect()
        });
        let secs = t.elapsed().as_secs_f64();
        println!("{n} at once, {threads} threads: {secs:.1} s, {:.1} times as fast as speech, same texts: {}", n as f64 * x.len() as f64 / 16000.0 / secs, texts.iter().all(|t| *t == texts[0]));
        return;
    }
    for f in &a[3..] {
        let x = wav(f);
        let mut d = e.dictate(&a[2], std::env::var("LOW").is_ok(), std::env::var("ENGLISH").is_ok(), "", &std::env::var("STYLE").unwrap_or_default()).expect("session");
        let (mut text, mut first, mut worst) = (String::new(), None, 0f64);
        let t = Instant::now();
        for (i, c) in x.chunks(if std::env::var("STYLE").is_ok_and(|s| s.contains("file")) { 16000 } else { 1600 }).enumerate() {
            let t1 = Instant::now();
            let u = d.push(c);
            worst = worst.max(t1.elapsed().as_secs_f64());
            write(&mut text, &u);
            if u.changed && first.is_none() && !(u.partial.is_empty() && u.commit.is_empty()) {
                first = Some((i + 1) as f64 * 0.1);
            }
            if live && u.changed {
                eprintln!("{:5.1}s  -{} +[{}] ~[{}]", (i + 1) as f64 * 0.1, u.back, u.commit, u.partial);
            }
        }
        let t1 = Instant::now();
        write(&mut text, &d.finish());
        let secs = x.len() as f64 / 16000.0;
        eprintln!(
            "{f}: audio {secs:.1}s, rtf {:.3}, first text at {:.1}s, slowest push {:.0} ms, finish {:.0} ms",
            t.elapsed().as_secs_f64() / secs,
            first.unwrap_or(0.0),
            worst * 1e3,
            t1.elapsed().as_secs_f64() * 1e3
        );
        println!("{}\t{}", f.rsplit(['/', '\\']).next().unwrap(), text.trim());
    }
}
