# Spec: the Persian model for files, and doubtful words

Asked for by the user on 2026-12-30 («آره هر دوتا ایده رو انجام بده»), for the Android and Windows apps. The website is not part of it: it has only
the normal model. Numbers behind it: `README.md`. Reference code: `doubt/` (Rust, no dependencies, 6 tests).

## 1. The Persian model for files, by itself

- When the speech language is Persian, every audio or video file is read with `fa.tzf`, whatever the setting «مدل مخصوص فارسی» says. With English: `en-fa.tzf`, as now.
- Live dictation, the voice keyboard, the widget and the sound of the device keep following the setting. The user was told live dictation stays as it is.
- Where: Android `Transcript.files` (`s.speech(...)`), Windows `Transcript.Files`. Both build a `Speech` with `model`; give it `fa` there when the language is `fa`.
- The help text under that setting says both models were "about equally accurate in Persian". That came from 11 clips and is wrong for radio-like sound: over
  515 clips 7.2% against 8.1% wrong words (radio 11.2 against 14.2, colloquial 6.0 against 6.3, read 5.7 against 5.8). Say that it now matters for live speech only.
- Cost: on the user's PC about 2 s for a minute of speech where it was 1.3 s. Not measured on a phone.
- An app that has `en-fa` loaded for live speech now loads a second model. `Engine` on Android keeps one (`model`) and frees the old one when its last session ends;
  part 2 needs both at once, so keep one per name. Files are about 40 MB and 35 MB; the memory of both together is not measured.

## 2. Doubtful words

**Idea.** The same file is read by both models. Where they disagree, one is wrong: those words get a colour, and a tap offers the other reading.

**When.** An option, OFF by default (the user: nothing compulsory). Suggested name «کلمه‌های مشکوک رو رنگی کن», where files are chosen, or in the settings. Only for files, only in Persian.

**How.**
1. The file is read with `fa` and shown as now. The text can be used at once.
2. When it is done, the file is read again with `en-fa`, with the same `english`, `words`, `saving` and `style`. Say so in a quiet line, such as «دارم دنبال کلمه‌های مشکوک می‌گردم». Files still waiting for their first reading go first.
3. `doubts(shown, other)` on the plain texts (`LiveText.plain` / `Typist.Plain`), because the places count from the start of `shown`, in UTF-16 units: the text given in must be exactly the text on the screen.
4. Not when the file was stopped or failed, when the phone is hot (the check in `atOnce`), or on low-memory devices. The text then simply has no colours. If the second reading fails, no message is needed.

**What `doubts` does** (`doubt/src/lib.rs`)
- Splits at spaces and marks; marks stay outside the coloured place.
- Compares without half spaces and vowel signs, with one form of each letter (ي ی, ك ک, آ ا), digits as they are read (۲۵ = بیست و پنج).
- Fewest changes between the two texts, looking at most 300 words to each side, so long files stay cheap (20,000 words in the tests).
- No doubt for: other spaces only (می شود, می‌شود); formal against spoken (را رو, می‌کنند می‌کنن, وقت‌ها وقتا, خانه خونه, همه‌ی همه); a word only one of them has; more than 6 words in a row (one of them lost its way, or somebody else speaks).

**What to expect** (515 public clips, the apps' own settings): 292 places in 9832 words, one in 34. In 45% the shown words are really wrong; in 29% the other reading is
better, in 42% it is worse. A person who always picks well goes from 7.2% to 6.1% wrong words. So the colour means "look here", never "this is wrong", and nothing may be replaced by itself.

**On the screen**
- A colour that reads in light and dark, plus a dotted underline: not colour alone. No red: it is a doubt, not an error.
- A tap opens a small menu at the word: the other reading in large type; «همین درسته»; «خودم می‌نویسم» with the shown words in a field. Any of the three takes the colour away.
- After a change, move the places after it by the difference in length, and use the new text everywhere: copy, share, Word and PDF, translation (throw away a finished one), and the entry in the history.
- What leaves the app never has colours or underlines.
- A screen reader hears the word and "doubtful", and can open the same menu.

**Interface.** For instance `bn_doubts(shown, other) -> char*` (free with `bn_text_free`) and `Engine.doubts(String, String): String`, JSON `[{"s":17,"e":25,"o":"..."}]`; `quote` in `ffi.rs` escapes the text.

## Check it

- `cargo test` in `doubt/` (set `CARGO_TARGET_DIR` elsewhere: E: is nearly full).
- `doubt/cases.json`: 12 public clips with what was said, both models' texts and the doubts expected, one of them with none. Text only, so the comparison can be tested without sound.
- With sound: `get.py` and `prep.py` bring the clips (`coll_…`, `radio_…`, `fleurs_…`); both models, file mode, `style` "file fa", English list on.
- Credits: coll = shenasa/persian-colloquial-read-speech (CC BY 4.0), radio = shenasa/persian-radio-verified-asr (MIT), fleurs = google/fleurs (CC BY 4.0). Not shipped, so no line in the apps' licences.

Not known yet: time, heat and memory on a real phone; spontaneous talk of several people.
