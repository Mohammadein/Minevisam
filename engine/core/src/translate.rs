//! Translation between Persian and English with the small models made for Firefox (Mozilla, MPL 2.0; the files are used
//! as they are). A transformer: six encoder layers, two decoder layers with a simple recurrent unit, 8-bit weights.

use std::collections::HashMap;
use std::sync::atomic::{AtomicUsize, Ordering::Relaxed};

use crate::pieces::{END, Pieces, UNKNOWN};

const DIM: usize = 256;
const HEADS: usize = 8;
const HEAD: usize = DIM / HEADS;
/// Longer sentences are cut: the models have seen few of them.
const LONGEST: usize = 96;

// ---------------------------------------------------------------- numbers

/// Weights as whole numbers, one row for each output.
struct Matrix {
    w: Vec<i8>,
    inputs: usize,
    /// What the inputs are multiplied with before they are rounded.
    quant: f32,
    /// Of the products.
    scale: f32,
}

type Dot = fn(&[i8], &[i8]) -> i32;

fn dot_plain(a: &[i8], b: &[i8]) -> i32 {
    a.iter().zip(b).map(|(&a, &b)| i32::from(a) * i32::from(b)).sum()
}

#[cfg(target_arch = "x86_64")]
fn dot_avx2(a: &[i8], b: &[i8]) -> i32 {
    #[target_feature(enable = "avx2")]
    unsafe fn go(a: &[i8], b: &[i8]) -> i32 {
        use std::arch::x86_64::*;
        let n = a.len().min(b.len()) / 32 * 32;
        // SAFETY: only whole blocks inside both slices are read.
        let s = unsafe {
            let (mut s, mut t) = (_mm256_setzero_si256(), _mm256_setzero_si256());
            for i in (0..n).step_by(32) {
                let at = |p: &[i8], i: usize| _mm256_cvtepi8_epi16(_mm_loadu_si128(p.as_ptr().add(i).cast()));
                s = _mm256_add_epi32(s, _mm256_madd_epi16(at(a, i), at(b, i)));
                t = _mm256_add_epi32(t, _mm256_madd_epi16(at(a, i + 16), at(b, i + 16)));
            }
            let mut o = [0i32; 8];
            _mm256_storeu_si256(o.as_mut_ptr().cast(), _mm256_add_epi32(s, t));
            o.iter().sum::<i32>()
        };
        s + dot_plain(&a[n..], &b[n..])
    }
    // SAFETY: chosen only where the processor has it.
    unsafe { go(a, b) }
}

#[cfg(target_arch = "aarch64")]
fn dot_neon(a: &[i8], b: &[i8]) -> i32 {
    use std::arch::aarch64::*;
    let n = a.len().min(b.len()) / 16 * 16;
    // SAFETY: only whole blocks inside both slices are read; every such processor has these instructions.
    let s = unsafe {
        let mut s = vdupq_n_s32(0);
        for i in (0..n).step_by(16) {
            let (x, y) = (vld1q_s8(a.as_ptr().add(i)), vld1q_s8(b.as_ptr().add(i)));
            // no sum of two products of -127..127 leaves 16 bits
            let p = vmlal_high_s8(vmull_s8(vget_low_s8(x), vget_low_s8(y)), x, y);
            s = vpadalq_s16(s, p);
        }
        vaddvq_s32(s)
    };
    s + dot_plain(&a[n..], &b[n..])
}

#[cfg(target_arch = "aarch64")]
fn dot_sdot(a: &[i8], b: &[i8]) -> i32 {
    #[target_feature(enable = "neon,dotprod")]
    unsafe fn go(a: &[i8], b: &[i8]) -> i32 {
        use std::arch::aarch64::*;
        let n = a.len().min(b.len()) / 64 * 64;
        // SAFETY: only whole blocks inside both slices are read.
        let s = unsafe {
            let mut s = [vdupq_n_s32(0); 4];
            for i in (0..n).step_by(64) {
                for (k, s) in s.iter_mut().enumerate() {
                    let (x, y) = (vld1q_s8(a.as_ptr().add(i + 16 * k)), vld1q_s8(b.as_ptr().add(i + 16 * k)));
                    std::arch::asm!("sdot {s:v}.4s, {x:v}.16b, {y:v}.16b", s = inout(vreg) *s, x = in(vreg) x, y = in(vreg) y, options(pure, nomem, nostack, preserves_flags));
                }
            }
            vaddvq_s32(vaddq_s32(vaddq_s32(s[0], s[1]), vaddq_s32(s[2], s[3])))
        };
        s + dot_plain(&a[n..], &b[n..])
    }
    // SAFETY: chosen only where the processor has it.
    unsafe { go(a, b) }
}

fn dot() -> Dot {
    #[cfg(target_arch = "x86_64")]
    if std::arch::is_x86_feature_detected!("avx2") {
        return dot_avx2;
    }
    #[cfg(target_arch = "aarch64")]
    return if std::arch::is_aarch64_feature_detected!("dotprod") { dot_sdot } else { dot_neon };
    #[allow(unreachable_code)]
    dot_plain
}

impl Matrix {
    fn row(&self, i: usize) -> &[i8] {
        &self.w[i * self.inputs..][..self.inputs]
    }

    fn round(&self, x: &[f32]) -> Vec<i8> {
        x.iter().map(|v| (v * self.quant).round_ties_even().clamp(-127.0, 127.0) as i8).collect()
    }

    /// Each row of `x` times the weights, plus `b`.
    fn apply(&self, x: &[f32], b: Option<&[f32]>, dot: Dot) -> Vec<f32> {
        let outputs = self.w.len() / self.inputs;
        let mut o = Vec::with_capacity(x.len() / self.inputs * outputs);
        for x in x.chunks_exact(self.inputs) {
            let x = self.round(x);
            o.extend((0..outputs).map(|j| dot(&x, self.row(j)) as f32 * self.scale + b.map_or(0.0, |b| b[j])));
        }
        o
    }
}

fn fdot(a: &[f32], b: &[f32]) -> f32 {
    let mut s = [0f32; 8];
    for (a, b) in a.chunks_exact(8).zip(b.chunks_exact(8)) {
        for k in 0..8 {
            s[k] += a[k] * b[k];
        }
    }
    s.iter().sum()
}

// ---------------------------------------------------------------- the model file

struct Item<'a> {
    kind: u64,
    shape: Vec<usize>,
    data: &'a [u8],
}

struct File<'a>(HashMap<&'a str, Item<'a>>);

impl<'a> File<'a> {
    fn read(b: &'a [u8]) -> Option<File<'a>> {
        fn take<'a>(b: &mut &'a [u8], n: usize) -> Option<&'a [u8]> {
            let (x, rest) = b.split_at_checked(n)?;
            *b = rest;
            Some(x)
        }
        fn num(b: &mut &[u8]) -> Option<usize> {
            Some(u64::from_le_bytes(take(b, 8)?.try_into().ok()?) as usize)
        }
        let mut r = b;
        if num(&mut r)? != 1 {
            return None;
        }
        let n = num(&mut r)?;
        if n > 10_000 {
            return None;
        }
        // name length, type, dimensions, bytes
        let heads = (0..n).map(|_| Some([num(&mut r)?, num(&mut r)?, num(&mut r)?, num(&mut r)?])).collect::<Option<Vec<_>>>()?;
        let names = heads.iter().map(|h| std::str::from_utf8(take(&mut r, h[0])?).ok().map(|s| s.trim_end_matches('\0'))).collect::<Option<Vec<_>>>()?;
        let shapes = heads.iter().map(|h| Some(take(&mut r, h[2].checked_mul(4)?)?.chunks_exact(4).map(|b| u32::from_le_bytes(b.try_into().unwrap()) as usize).collect())).collect::<Option<Vec<Vec<usize>>>>()?;
        let gap = num(&mut r)?;
        take(&mut r, gap)?;
        let mut all = HashMap::new();
        for ((h, name), shape) in heads.iter().zip(names).zip(shapes) {
            all.insert(name, Item { kind: h[1] as u64, shape, data: take(&mut r, h[3])? });
        }
        Some(File(all))
    }

    fn floats(&self, name: &str) -> Result<Vec<f32>, String> {
        let i = self.0.get(name).filter(|i| i.kind == 0x404).ok_or(name)?;
        let n = i.shape.iter().product::<usize>();
        let v: Vec<f32> = i.data.chunks_exact(4).take(n).map(|b| f32::from_le_bytes(b.try_into().unwrap())).collect();
        if v.len() == n { Ok(v) } else { Err(name.into()) }
    }

    /// By its shape the inputs are the rows (`turn`), but not for the words; the file always has the outputs as rows.
    fn matrix(&self, name: &str, quant: &str, turn: bool) -> Result<Matrix, String> {
        let i = self.0.get(name).filter(|i| i.kind == 0x4101 && i.shape.len() == 2).ok_or(name)?;
        let (r, c) = (i.shape[0], i.shape[1]);
        let w = i.data.get(..r * c).ok_or(name)?;
        let times = i.data.get(r * c..r * c + 4).map(|b| f32::from_le_bytes(b.try_into().unwrap())).ok_or(name)?;
        let quant = self.floats(quant)?[0];
        let w = w.iter().map(|&b| b as i8).collect();
        Ok(Matrix { w, inputs: if turn { r } else { c }, quant, scale: 1.0 / (quant * times) })
    }
}

// ---------------------------------------------------------------- the layers

struct Affine(Matrix, Vec<f32>);
struct Norm(Vec<f32>, Vec<f32>);
struct Attention {
    q: Affine,
    k: Affine,
    v: Affine,
    o: Affine,
    norm: Norm,
}
struct Feed(Affine, Affine, Norm);
struct Encoder(Attention, Feed);
struct Decoder {
    w: Matrix,
    forget: Affine,
    norm: Norm,
    context: Attention,
    feed: Feed,
}

impl Affine {
    fn read(f: &File, p: &str, w: &str, b: &str) -> Result<Affine, String> {
        Ok(Affine(f.matrix(&format!("{p}_{w}"), &format!("{p}_{w}_QuantMultA"), true)?, f.floats(&format!("{p}_{b}"))?))
    }
    fn apply(&self, x: &[f32], dot: Dot) -> Vec<f32> {
        self.0.apply(x, Some(&self.1), dot)
    }
}

impl Norm {
    fn read(f: &File, p: &str) -> Result<Norm, String> {
        Ok(Norm(f.floats(&format!("{p}_ln_scale"))?, f.floats(&format!("{p}_ln_bias"))?))
    }
    /// What came in and what was made of it, together, brought to one size.
    fn add(&self, x: &mut [f32], y: &[f32]) {
        for (x, y) in x.chunks_exact_mut(DIM).zip(y.chunks_exact(DIM)) {
            for (x, y) in x.iter_mut().zip(y) {
                *x += y;
            }
            let mean = x.iter().sum::<f32>() / DIM as f32;
            let size = (x.iter().map(|v| (v - mean) * (v - mean)).sum::<f32>() / DIM as f32 + 1e-9).sqrt();
            for ((x, s), b) in x.iter_mut().zip(&self.0).zip(&self.1) {
                *x = (*x - mean) / size * s + b;
            }
        }
    }
}

impl Attention {
    fn read(f: &File, p: &str) -> Result<Attention, String> {
        Ok(Attention { q: Affine::read(f, p, "Wq", "bq")?, k: Affine::read(f, p, "Wk", "bk")?, v: Affine::read(f, p, "Wv", "bv")?, o: Affine::read(f, p, "Wo", "bo")?, norm: Norm::read(f, &format!("{p}_Wo"))? })
    }

    fn keys(&self, x: &[f32], dot: Dot) -> (Vec<f32>, Vec<f32>) {
        (self.k.apply(x, dot), self.v.apply(x, dot))
    }

    fn apply(&self, x: &mut [f32], (k, v): &(Vec<f32>, Vec<f32>), dot: Dot) {
        let q = self.q.apply(x, dot);
        let mut o = vec![0f32; x.len()];
        let mut p = vec![0f32; k.len() / DIM];
        for (q, o) in q.chunks_exact(DIM).zip(o.chunks_exact_mut(DIM)) {
            for h in (0..DIM).step_by(HEAD) {
                for (p, k) in p.iter_mut().zip(k.chunks_exact(DIM)) {
                    *p = fdot(&q[h..h + HEAD], &k[h..h + HEAD]) / (HEAD as f32).sqrt();
                }
                let top = p.iter().copied().fold(f32::NEG_INFINITY, f32::max);
                p.iter_mut().for_each(|p| *p = (*p - top).exp());
                let sum = p.iter().sum::<f32>();
                for (p, v) in p.iter().zip(v.chunks_exact(DIM)) {
                    for (o, v) in o[h..h + HEAD].iter_mut().zip(&v[h..h + HEAD]) {
                        *o += p / sum * v;
                    }
                }
            }
        }
        self.norm.add(x, &self.o.apply(&o, dot));
    }
}

impl Feed {
    fn read(f: &File, p: &str) -> Result<Feed, String> {
        Ok(Feed(Affine::read(f, p, "W1", "b1")?, Affine::read(f, p, "W2", "b2")?, Norm::read(f, &format!("{p}_ffn"))?))
    }
    fn apply(&self, x: &mut [f32], dot: Dot) {
        let mut y = self.0.apply(x, dot);
        y.iter_mut().for_each(|v| *v = v.max(0.0));
        self.2.add(x, &self.1.apply(&y, dot));
    }
}

/// The words that may stand for others: only these are weighed.
struct Lexicon {
    first: usize,
    at: Vec<u64>,
    all: Vec<u32>,
}

impl Lexicon {
    fn read(b: &[u8]) -> Option<Lexicon> {
        let n = |i: usize| b.get(8 * i..8 * i + 8).map(|b| u64::from_le_bytes(b.try_into().unwrap()));
        if n(0)? != 0xF11A_48D5_0134_17F5 {
            return None;
        }
        let (first, count, size) = (n(2)? as usize, n(4)? as usize, n(5)? as usize);
        let (at, all) = b.get(48..)?.split_at_checked(count.checked_mul(8)?)?;
        let at: Vec<u64> = at.chunks_exact(8).map(|b| u64::from_le_bytes(b.try_into().unwrap())).collect();
        let all: Vec<u32> = all.get(..size.checked_mul(4)?)?.chunks_exact(4).map(|b| u32::from_le_bytes(b.try_into().unwrap())).collect();
        (at.windows(2).all(|w| w[0] <= w[1]) && at.last().is_some_and(|&l| l as usize <= all.len())).then_some(Lexicon { first, at, all })
    }

    fn of(&self, source: &[u32], words: usize) -> Vec<u32> {
        let mut o: Vec<u32> = (0..self.first as u32).collect();
        for &s in source {
            o.push(s);
            if let Some(w) = self.at.get(s as usize..s as usize + 2) {
                o.extend_from_slice(&self.all[w[0] as usize..w[1] as usize]);
            }
        }
        o.sort_unstable();
        o.dedup();
        o.retain(|&w| w != UNKNOWN && (w as usize) < words);
        o
    }
}

/// One direction.
pub struct Translator {
    pieces: Pieces,
    lexicon: Lexicon,
    words: Matrix,
    bias: Vec<f32>,
    encoder: Vec<Encoder>,
    decoder: Vec<Decoder>,
    dot: Dot,
    to_persian: bool,
}

impl Translator {
    /// The files `<pair>.model`, `<pair>.lex` and `<pair>.spm`.
    pub fn read(model: &[u8], lexicon: &[u8], pieces: &[u8], to_persian: bool) -> Result<Translator, String> {
        let f = File::read(model).ok_or("translation model")?;
        let pieces = Pieces::read(pieces)?;
        let words = f.matrix("Wemb", "none_QuantMultA", false)?;
        let bias = f.floats("decoder_ff_logit_out_b")?;
        if words.inputs != DIM || pieces.len() != bias.len() || words.w.len() != bias.len() * DIM {
            return Err("translation model of another shape".into());
        }
        Ok(Translator {
            lexicon: Lexicon::read(lexicon).ok_or("translation words")?,
            encoder: (1..=6).map(|i| Ok(Encoder(Attention::read(&f, &format!("encoder_l{i}_self"))?, Feed::read(&f, &format!("encoder_l{i}_ffn"))?))).collect::<Result<_, String>>()?,
            decoder: (1..=2)
                .map(|i| {
                    let p = format!("decoder_l{i}");
                    Ok(Decoder {
                        w: f.matrix(&format!("{p}_rnn_W"), &format!("{p}_rnn_W_QuantMultA"), true)?,
                        forget: Affine::read(&f, &format!("{p}_rnn"), "Wf", "bf")?,
                        norm: Norm::read(&f, &format!("{p}_rnn_ffn"))?,
                        context: Attention::read(&f, &format!("{p}_context"))?,
                        feed: Feed::read(&f, &format!("{p}_ffn"))?,
                    })
                })
                .collect::<Result<_, String>>()?,
            pieces,
            words,
            bias,
            dot: dot(),
            to_persian,
        })
    }

    /// The word itself, and its place in the sentence.
    fn enter(&self, word: Option<u32>, place: usize) -> Vec<f32> {
        // the scale of the weights alone, times the root of DIM
        let s = self.words.scale * self.words.quant * (DIM as f32).sqrt();
        let half = DIM / 2;
        (0..DIM)
            .map(|i| {
                let a = place as f32 * (-(10000f32.ln()) * (i % half) as f32 / (half - 1) as f32).exp();
                word.map_or(0.0, |w| f32::from(self.words.row(w as usize)[i]) * s) + if i < half { a.sin() } else { a.cos() }
            })
            .collect()
    }

    fn sentence(&self, source: &[u32]) -> Vec<u32> {
        let dot = self.dot;
        let mut x: Vec<f32> = source.iter().enumerate().flat_map(|(i, &w)| self.enter(Some(w), i)).collect();
        for l in &self.encoder {
            let k = l.0.keys(&x, dot);
            l.0.apply(&mut x, &k, dot);
            l.1.apply(&mut x, dot);
        }
        let keys: Vec<_> = self.decoder.iter().map(|l| l.context.keys(&x, dot)).collect();
        let mut memory = vec![vec![0f32; DIM]; self.decoder.len()];
        let may = self.lexicon.of(source, self.pieces.len());
        let mut o: Vec<u32> = vec![];
        while o.len() < 2 * source.len() + 4 {
            let mut x = self.enter(o.last().copied(), o.len());
            for ((l, k), c) in self.decoder.iter().zip(&keys).zip(&mut memory) {
                let (new, forget) = (l.w.apply(&x, None, dot), l.forget.apply(&x, dot));
                for ((c, n), f) in c.iter_mut().zip(new).zip(forget) {
                    let f = 1.0 / (1.0 + (-f).exp());
                    *c = f * *c + (1.0 - f) * n;
                }
                let y: Vec<f32> = c.iter().map(|v| v.max(0.0)).collect();
                l.norm.add(&mut x, &y);
                l.context.apply(&mut x, k, dot);
                l.feed.apply(&mut x, dot);
            }
            let x = self.words.round(&x);
            let score = |w: u32| dot(&x, self.words.row(w as usize)) as f32 * self.words.scale + self.bias[w as usize];
            let best = may.iter().map(|&w| (score(w), w)).fold((f32::NEG_INFINITY, END), |a, b| if b.0 > a.0 { b } else { a }).1;
            if best == END {
                break;
            }
            o.push(best);
        }
        o
    }

    /// Lines stay lines; the sentences of a line are translated on their own, several at once.
    pub fn text(&self, t: &str, threads: usize) -> String {
        let mut parts: Vec<Vec<u32>> = vec![];
        let mut lines: Vec<usize> = vec![];
        for l in t.lines() {
            for s in sentences(l) {
                let mut p = self.pieces.encode(s);
                while p.len() > LONGEST {
                    // at the end of a word
                    let cut = (LONGEST / 2..LONGEST).rev().find(|&i| self.pieces.begins(p[i])).unwrap_or(LONGEST);
                    let rest = p.split_off(cut);
                    parts.push(std::mem::replace(&mut p, rest));
                }
                parts.push(p);
            }
            lines.push(parts.len());
        }
        parts.iter_mut().for_each(|p| p.push(END));
        let next = AtomicUsize::new(0);
        let mut done: Vec<(usize, String)> = std::thread::scope(|s| {
            let work = || {
                let mut o = vec![];
                loop {
                    let i = next.fetch_add(1, Relaxed);
                    let Some(p) = parts.get(i) else { break o };
                    if p.len() > 1 {
                        o.push((i, self.pieces.decode(&self.sentence(p))));
                    }
                }
            };
            let others: Vec<_> = (1..threads.min(parts.len())).map(|_| s.spawn(work)).collect();
            let mut all = work();
            all.extend(others.into_iter().flat_map(|h| h.join().expect("translation")));
            all
        });
        done.sort_unstable_by_key(|d| d.0);
        let mut from = 0;
        let lines: Vec<String> = lines
            .iter()
            .map(|&to| {
                let l: Vec<&str> = done.iter().filter(|d| (from..to).contains(&d.0) && !d.1.is_empty()).map(|d| d.1.as_str()).collect();
                from = to;
                if self.to_persian { persian(&l.join(" ")) } else { l.join(" ") }
            })
            .collect();
        lines.join("\n")
    }
}

/// Cut after a mark that ends a sentence, when a space follows.
fn sentences(l: &str) -> Vec<&str> {
    let mut o = vec![];
    let (mut from, mut ended) = (0, false);
    for (i, c) in l.char_indices() {
        if ended && c.is_whitespace() {
            o.push(&l[from..i]);
            from = i;
        }
        ended = matches!(c, '.' | '!' | '?' | '؟' | '…' | '؛') || ended && matches!(c, '»' | '"' | ')' | '”');
    }
    o.push(&l[from..]);
    o.retain(|s| !s.trim().is_empty());
    o
}

/// The half-spaces of written Persian, which the models leave out.
fn persian(t: &str) -> String {
    let words: Vec<&str> = t.split(' ').collect();
    let mut o = String::with_capacity(t.len());
    for (i, w) in words.iter().enumerate() {
        if i > 0 {
            let before = words[i - 1].trim_start_matches(['«', '(', '"']);
            let bare = w.trim_end_matches(|c: char| !c.is_alphabetic());
            let letters = |s: &str| s.chars().next().is_some_and(|c| ('\u{0620}'..='\u{06d3}').contains(&c));
            let joins = letters(w) && (before == "می" || before == "نمی")
                || words[i - 1].chars().last().is_some_and(|c| ('\u{0620}'..='\u{06d3}').contains(&c)) && matches!(bare, "ها" | "های" | "هایی" | "هایم" | "هایت" | "هایش" | "هام" | "هات" | "هاش" | "هامون" | "هاتون" | "هاشون")
                || words[i - 1].ends_with('ه') && matches!(bare, "ام" | "ای" | "ایم" | "اید" | "اند");
            o.push(if joins { '\u{200c}' } else { ' ' });
        }
        o.push_str(w);
    }
    o
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn cuts_sentences() {
        assert_eq!(sentences("سلام. خوبی؟ نسخهٔ 2.5 آمد"), ["سلام.", " خوبی؟", " نسخهٔ 2.5 آمد"]);
    }

    #[test]
    fn joins_words() {
        assert_eq!(persian("کار ها را می کنم، نمی دانم. رفته ام"), "کار\u{200c}ها را می\u{200c}کنم، نمی\u{200c}دانم. رفته\u{200c}ام");
    }

    #[test]
    fn same_products() {
        let a: Vec<i8> = (0..300).map(|i| ((i * 37) % 255 - 127) as i8).collect();
        let b: Vec<i8> = (0..300).map(|i| ((i * 91) % 255 - 127) as i8).collect();
        assert_eq!(dot()(&a, &b), dot_plain(&a, &b));
        assert_eq!(dot()(&[-127; 256], &[-127; 256]), 127 * 127 * 256);
    }
}
