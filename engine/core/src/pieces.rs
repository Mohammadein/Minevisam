//! Text to the translation models' vocabulary and back: a SentencePiece unigram model, read from its file.

use std::collections::HashMap;

pub struct Pieces {
    text: Vec<String>,
    score: Vec<f32>,
    ids: HashMap<Vec<u8>, u32>,
    /// Of the pieces that stand for one byte.
    bytes: [u32; 256],
    longest: usize,
    unknown: f32,
    /// How letters are unified: a double-array trie over the bytes, and the texts it points to.
    trie: Vec<u32>,
    to: Vec<u8>,
}

pub const END: u32 = 0;
pub const UNKNOWN: u32 = 1;
const SPACE: &str = "\u{2581}";

/// The fields of a protocol buffer: number, value of a number or float, bytes.
struct Fields<'a>(&'a [u8]);

impl<'a> Fields<'a> {
    fn var(&mut self) -> Option<u64> {
        let (mut r, mut s) = (0u64, 0);
        loop {
            let (&c, rest) = self.0.split_first()?;
            self.0 = rest;
            r |= u64::from(c & 127).checked_shl(s).unwrap_or(0);
            s += 7;
            if c < 128 {
                return Some(r);
            }
        }
    }
    fn take(&mut self, n: usize) -> Option<&'a [u8]> {
        let (a, b) = self.0.split_at_checked(n)?;
        self.0 = b;
        Some(a)
    }
}

impl<'a> Iterator for Fields<'a> {
    type Item = (u64, u64, &'a [u8]);
    fn next(&mut self) -> Option<Self::Item> {
        let k = self.var()?;
        Some(match k & 7 {
            0 => (k >> 3, self.var()?, &[][..]),
            1 => (k >> 3, 0, self.take(8)?),
            5 => (k >> 3, u64::from(u32::from_le_bytes(self.take(4)?.try_into().ok()?)), &[][..]),
            2 => {
                let n = self.var()? as usize;
                (k >> 3, 0, self.take(n)?)
            }
            _ => return None,
        })
    }
}

impl Pieces {
    pub fn read(file: &[u8]) -> Result<Pieces, String> {
        let mut p = Pieces { text: vec![], score: vec![], ids: HashMap::new(), bytes: [UNKNOWN; 256], longest: 1, unknown: 0.0, trie: vec![], to: vec![] };
        for (f, _, v) in Fields(file) {
            if f == 1 {
                let (mut text, mut score, mut kind) = ("", 0.0, 1);
                for (f, n, v) in Fields(v) {
                    match f {
                        1 => text = std::str::from_utf8(v).map_err(|_| "vocabulary")?,
                        2 => score = f32::from_bits(n as u32),
                        3 => kind = n,
                        _ => {}
                    }
                }
                let id = p.text.len() as u32;
                match kind {
                    1 => {
                        p.ids.insert(text.as_bytes().to_vec(), id);
                        p.longest = p.longest.max(text.len());
                        p.unknown = p.unknown.min(score);
                    }
                    6 => p.bytes[usize::from_str_radix(text.get(3..5).unwrap_or(""), 16).map_err(|_| "vocabulary")?] = id,
                    _ => {}
                }
                p.text.push(text.into());
                p.score.push(score);
            } else if f == 3 {
                for (_, _, v) in Fields(v).filter(|x| x.0 == 2) {
                    let n = v.get(..4).map(|b| u32::from_le_bytes(b.try_into().unwrap()) as usize).ok_or("vocabulary")?;
                    let t = v.get(4..4 + n).ok_or("vocabulary")?;
                    p.trie = t.chunks_exact(4).map(|b| u32::from_le_bytes(b.try_into().unwrap())).collect();
                    p.to = v[4 + n..].to_vec();
                }
            }
        }
        if p.ids.is_empty() {
            return Err("vocabulary".into());
        }
        p.unknown -= 10.0;
        Ok(p)
    }

    pub fn len(&self) -> usize {
        self.text.len()
    }

    /// A new word begins with it.
    pub fn begins(&self, id: u32) -> bool {
        self.text[id as usize].starts_with(SPACE)
    }

    /// The longest beginning of `t` that is written differently: its length, and what takes its place.
    fn unify(&self, t: &[u8]) -> Option<(usize, &[u8])> {
        let step = |u: u32| ((u >> 10) << ((u & (1 << 9)) >> 6)) as usize;
        let mut at = step(*self.trie.first()?);
        let mut best = None;
        for (i, &c) in t.iter().enumerate() {
            at ^= c as usize;
            let Some(&u) = self.trie.get(at) else { break };
            if u & (1 << 31 | 0xff) != u32::from(c) {
                break;
            }
            at ^= step(u);
            if u >> 8 & 1 == 1 {
                best = self.trie.get(at).map(|v| (i + 1, (v & 0x7fff_ffff) as usize));
            }
        }
        best.and_then(|(n, o)| {
            let s = self.to.get(o..)?;
            Some((n, &s[..s.iter().position(|&b| b == 0).unwrap_or(s.len())]))
        })
    }

    /// Letters unified, one space (as its sign) before each word.
    fn normal(&self, t: &str) -> String {
        let mut o = Vec::with_capacity(t.len() + 16);
        let mut i = 0;
        while i < t.len() {
            if let Some((n, s)) = self.unify(&t.as_bytes()[i..]) {
                o.extend_from_slice(s);
                i += n;
                // the end of a match is always the end of a letter
                while !t.is_char_boundary(i) {
                    i += 1;
                }
            } else {
                let n = t[i..].chars().next().map_or(1, char::len_utf8);
                o.extend_from_slice(&t.as_bytes()[i..i + n]);
                i += n;
            }
        }
        String::from_utf8_lossy(&o).split(' ').filter(|w| !w.is_empty()).flat_map(|w| [SPACE, w]).collect()
    }

    pub fn encode(&self, t: &str) -> Vec<u32> {
        let t = self.normal(t);
        let b = t.as_bytes();
        // the best way to each place: score, where its last piece begins, that piece
        let mut best = vec![(f32::NEG_INFINITY, 0usize, UNKNOWN); b.len() + 1];
        best[0].0 = 0.0;
        for (i, c) in t.char_indices() {
            let from = best[i].0;
            let one = i + c.len_utf8();
            let mut alone = false;
            for e in one..=(i + self.longest).min(b.len()) {
                if !t.is_char_boundary(e) {
                    continue;
                }
                if let Some(&id) = self.ids.get(&b[i..e]) {
                    alone |= e == one;
                    let s = from + self.score[id as usize];
                    if s > best[e].0 {
                        best[e] = (s, i, id);
                    }
                }
            }
            if !alone && from + self.unknown > best[one].0 {
                best[one] = (from + self.unknown, i, UNKNOWN);
            }
        }
        let mut o = vec![];
        let mut e = b.len();
        while e > 0 {
            let (_, i, id) = best[e];
            if id == UNKNOWN {
                o.extend(b[i..e].iter().rev().map(|&x| self.bytes[x as usize]));
            } else {
                o.push(id);
            }
            e = i;
        }
        o.reverse();
        o
    }

    pub fn decode(&self, ids: &[u32]) -> String {
        let mut o = vec![];
        for &i in ids {
            if let Some(b) = self.bytes.iter().position(|&x| x == i && i != UNKNOWN) {
                o.push(b as u8);
            } else {
                o.extend_from_slice(self.text[i as usize].as_bytes());
            }
        }
        String::from_utf8_lossy(&o).replace(SPACE, " ").trim().to_string()
    }
}
