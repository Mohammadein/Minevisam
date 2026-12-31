# English words inside Persian speech (2026-12-31, trial only, nothing is built)

The user: «افورت», «مدیوم», «لارج», «نرمال» and words like them should be written in English. They want a proposal first.

**Cause.** The recognizer writes them in Persian letters; only the 122 entries of `engine/core/src/english.tsv` are turned into English, by exact spelling. In 25 public clips with
75 English words, 15 came out in Latin letters, and most of the others were heard but spelled in Persian (ویسپر, فاین‌تیون, جی‌پی‌یو). So it is mostly a matter of writing, not of hearing.
Not known: how well the four words above are heard in real speech. No public clip has them.

**Tried**
| | result |
|---|---|
| Longer list (`more.tsv`, 257 entries, 40 of them marked `everyday`) | 30 of 30 replacements right in 30 sentences written for this (`say.txt`; the list was written with them in view). On the output for 515 clips about 145 replacements, none seen that was wrong after 3 bad entries were taken out (منو = "me", اسم = "name", سامری = a name). Most were everyday words (مدل, فایل, تیم) |
| Endings without a half space (ددلاینش, لارجه, فیچرو) | the app misses them now; 4 more in `say.txt`, 9 to 11 more in the clips, all right |
| Match by sound | 2 more in each model's output, 1 right and 1 wrong: no |
| The offline translator says which words are English | finds about 20 words in `say.txt` without any list, but not «افورت», and also turns names and Persian words into English (تهران, کنیم, وضعیت): no, but useful for building the list |
| Telling the recognizer to expect the listed words (as now, strength 1.3) | no gain: see below |

Wrong words %, with English and Persian spelling counted as the same (`canon.py`; colloquial / radio / read), and listed words that are not in the reference:

| | fa | en-fa |
|---|---|---|
| expects the present list | 4.9 / 11.2 / 5.7, 7 | 5.6 / 14.2 / 5.8, 8 |
| expects both lists | 5.1 / 11.2 / 5.6, 20 | 5.2 / 14.4 / 5.8, 11 |
| expects nothing | 4.8 / 11.0 / 5.6, 7 | 5.6 / 14.3 / 5.8, 6 |

**Faults in the present list** (checked with the engine's own code): «باید این کار را بکند» becomes "باید این کار را backend"; «چهارشنبه سوری» becomes "چهارشنبه sorry"; «هرج و مرج» becomes "هرج و merge".

**Proposal**
1. A longer list, some hundred everyday words, each spelling checked against ordinary Persian words (the 11,759 whole words in `faen.spm` are a start).
2. Take out بکند, سوری, مرج and the like, or allow them only in longer phrases.
3. Endings that are joined to the word.
4. The list is for writing only; the recognizer expects just the user's own words («کلمه‌های من»).
5. Words that people mostly write in Persian (فایل, مدل, تیم) stay Persian, unless the user wants otherwise.

Note: the website builds the same `english.rs` and list (`web-app/engine/src/lib.rs`), so one change serves all three, faults included.

**Built on 2026-12-31** after the user's yes (everyday words stay Persian): `engine/core/src/english.tsv`, 385 words. On the same 515 clips: fa 4.9 / 11.0 / 5.6, en-fa 5.6 / 14.3 / 5.8 wrong
words, and no English word that is not a spelling of what was said was seen in the output. «کراش» is left out: it is crash and crush. «سئو» too: it reads like «سیو» (save).
To add words: a line in `english.tsv`, `cargo test english` in `engine/core`, then `python check.py` here. `more.tsv` is the trial list, no longer used.
Not tried: real speech with effort, medium, large, normal; live dictation.

## Letters and decimals (2026-12-31, asked for by the user)

**Letters** («آر یا ام» as "R یا M", «جی پی تی» as GPT): "Letters" in `english.rs`, 53 new lines in `english.tsv` (438 in all).
- Always: R F H X W G S U, which are no Persian words here. Q alone stays: «کیو» was a province in the test texts.
- M, L, N, T, I, B, C, D, P ... only beside one of those with «یا», «و» or a comma, in a row of letters, or after حرف، سایز، ویتامین، هپاتیت، پلن، درایو. A lone «ام» cannot be told from the Persian word.
- A row needs a letter that is no Persian word, or a line in the list (CNN, NBA, CD): «سی‌ام دی» is a date.
- «ای» is written A, though it can be E: CER came out as CAR. Such names need a line of their own, as CEO has.
- Test: 1753 different texts, 36,195 words (references, model output, all of the FLEURS test texts): 8 places changed, 5 of them the province Kivu (hence no lone Q), the other 3 letters that were
  said, one of them with the wrong letter (CAR). On sound, the 515 clips with both models: 2 texts differ from before, both real letters. 100 clips as live dictation: letters came only where letters were said.

**Decimals** («سه ممیز یک» as ۳٫۱, or 3.1 with Latin digits): "سه ممیز یک" in `style.rs`. Only a number, ممیز (also ممیزی, ممیزه, ممیریزی), and a number. «سه و نیم» stays: «ساعت سه و نیم».
- No test clip has the word. On the built Windows app two synthetic voices gave ۳٫۱ once, and once «سه ممیزی», «س مومیز یه», «هفته ممیز پن»; «مومیز» is now accepted, the others are too close to other words. Not measured on people.
- «دو ممیز سه پرونده» (two auditors, three files) would be read as a decimal.
