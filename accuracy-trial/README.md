# How much more correct can the text get? (trial, 2026-12-30)

Nothing here is part of the apps. Test speech, all public and none of it the user's: 95 clips of colloquial Persian read from phones
(shenasa/persian-colloquial-read-speech, CC BY 4.0), 300 radio clips (shenasa/persian-radio-verified-asr, MIT) and 120 clips of
FLEURS test (CC BY 4.0). About 80 minutes. The clips and models are not in the repository; `get.py` and `prep.py` fetch and convert them.

Word errors in %, file mode. Marks, spelling variants of letters, joined or separate می/ها and digits against number words do not count.

| | colloquial | radio | read | all | added size | 1 minute of speech on the PC | memory |
|---|---|---|---|---|---|---|---|
| normal model (en-fa), the website's only one | 6.5 | 14.3 | 5.8 | 8.2 | 0 | 1.3 s | 121 MB |
| Persian-only model (fa), in both apps already | 6.2 | 11.0 | 5.6 | 7.2 | 0 | 2.0 s | 139 MB |
| both, most agreed reading of their 12 best (`mbr.py`, T 2, 0.5) | 5.9 | 10.8 | 5.2 | 6.9 | 0 | both together, about 4 s | not measured |

- fa against en-fa: the difference is clear on radio only (earlier 11 clips showed none).
- Wider search (beam 16 instead of 4): 6.5 / 14.1 / 5.8 with en-fa. No gain.
- Larger offline model, givia/whisper-large-v3-turbo-persian v6 (CC BY 4.0), q5_0, 574 MB, greedy, on 176 of the clips:
  10.3 / 14.0 / 6.6, where fa has 7.1 / 9.3 / 4.9 on the same clips. 51 s for a minute of speech, 848 MB. Worse here and much heavier.
- Text corrector, Gemma 4 E2B (2.2 GB, the 2-bit mobile file), free correction of 188 texts: 21 changes repaired something, 1229 broke
  something, mostly dropped words and colloquial made formal. Only single words for similar words: 5 repaired, 39 broke.
- The same model only choosing between the two recognizers' readings: 6.0 / 11.9 / 5.7. No gain.
- Doubtful words: the two models differ on 4.9% of the words; 53% of those are really wrong, and they are 45% of all wrong words.
  If a person always picked the right one of the two readings: 4.7 / 8.9 / 4.3.
- Sound, colloquial half, fa: clean 7.1, 32 dB quieter 7.6, Opus 12 kbit/s 7.6, with noise 9.1.
- English word list on: wrote an English word in 8 clips, in 2 of them nobody had said it ("cloud", "merge").

Limits: no spontaneous conversation with several people in the tests, one text model tried, nothing measured on a phone, colloquial
references are the prompts (about 2% off what was read).

What came of it: `SPEC.md` (Persian model for files, doubtful words) with reference code in `doubt/`, for the apps.
