<p align="center"><img src="design/pictures/overview.png" alt="Minevisam on Android and Windows" width="860"></p>

<div dir="rtl">

# می‌نویسم

**تو حرف بزن، من می‌نویسم.** تایپ صوتی فارسی و انگلیسی که بدون اینترنت کار می‌کنه: برای اندروید، ویندوز و [مرورگر](https://minevisamapp.ir).

یه دکمهٔ کوچولو کنار جایی که داری می‌نویسی میاد. می‌زنی روش، حرف می‌زنی و متن همون‌جا نوشته می‌شه. همهٔ کار روی گوشی یا کامپیوتر خودت انجام می‌شه و صدات به هیچ جا فرستاده نمی‌شه.

### دانلود
- **[ویندوز](https://github.com/Mohammadein/Minevisam/releases/latest/download/Minevisam-Setup.exe)**: ویندوز ۱۰ یا ۱۱، ۶۴ بیتی
- **[اندروید](https://github.com/Mohammadein/Minevisam/releases/latest/download/Minevisam.apk)**: اندروید ۸ به بالا، گوشی‌های ۶۴ بیتی (arm64)

برنامه امضای پولی ویندوز رو نداره، برای همین ممکنه ویندوز موقع نصب هشدار بده؛ «More info» و بعد «Run anyway» رو بزن. توی اندروید هم اگه گوشی اجازهٔ روشن کردن دکمه رو نداد، خود برنامه قدم‌به‌قدم نشونت می‌ده چی کار کنی.

### چه کارهایی بلده
- نوشتن هم‌زمان با حرف زدن، توی هر برنامه‌ای
- نوشتن کلمه‌های انگلیسی وسط جملهٔ فارسی
- ترجمهٔ فارسی و انگلیسی به هم، آفلاین
- تبدیل ویس، فایل صوتی و ویدیو به متن، چند تا با هم، با خروجی Word و PDF
- نوشتن صدایی که خود گوشی یا کامپیوتر پخش می‌کنه
- منوی دور دکمه: کپی، دوباره نوشتن آخرین متن، عبارت‌های پرکاربرد، عوض کردن زبان، ترجمه و اشتراک‌گذاری
- سابقهٔ گفته‌ها، که هر وقت بخوای خاموش می‌شه

### مجوز
کد این پروژه با مجوز [GPL-3.0](LICENSE) آزاده. ساختهٔ [محمدحسین جدیدی](https://mohammadhosseinjadidi.ir). موتور تشخیص گفتار، مدل‌ها و قلم کار دیگران هستن و مجوز خودشون رو دارن: [فهرستشون](legal/credits.txt) و [متن کامل مجوزها](legal/licenses.txt).

</div>

---

# Minevisam

**You speak, I write.** Voice typing for Persian and English that works without the internet: for Android, for Windows and in the [browser](https://minevisamapp.ir).

A small button appears beside the field you are writing in. Tap it, speak, and the text is written right there. Everything happens on your own phone or computer; your voice is never sent anywhere.

### Download
- **[Windows](https://github.com/Mohammadein/Minevisam/releases/latest/download/Minevisam-Setup.exe)**: Windows 10 or 11, 64-bit
- **[Android](https://github.com/Mohammadein/Minevisam/releases/latest/download/Minevisam.apk)**: Android 8 or later, 64-bit phones (arm64)

The app has no paid Windows signature, so Windows may warn you: click “More info”, then “Run anyway”. If your Android phone refuses to turn on the button, the app shows you what to do, step by step.

### What it does
- Writes while you speak, in any app
- Writes English words inside Persian sentences
- Translates between Persian and English, offline
- Turns voice messages, audio and video files into text, several at once, with Word and PDF export
- Writes down the sound the phone or computer itself is playing
- A menu around the button: copy, write the last text again, phrases you use a lot, language, translate and share
- A history of what you said, which you can turn off

## The code

| Folder | What it is |
|---|---|
| `engine/tinyasr` | [TinyASR](https://github.com/dkaraush/tinyasr), the speech recognition, at the commit in `UPSTREAM_COMMIT` with the changes in `engine/patches` |
| `engine/core` | What the apps need of it, in Rust: live dictation, files, commands, translation |
| `android` | The Android app (Kotlin) |
| `windows` | The Windows app (C#, WPF) and its installer (Inno Setup) |
| `web-app` | The website; see its own README |
| `design` | The design: `round-2/SPEC.md`, the microphone character (`MASCOT.md`), the help texts (`HELP.md`) |
| `legal` | Licenses, credits and privacy texts, which the apps show |

**Models** are not in the repository. `bash engine/fetch-models.sh` fetches them into `engine/models` (about 120 MB) and checks them.

**Building** (Git Bash on Windows; what each script needs exactly is at its top):
- `bash build-android.sh` makes `dist/Minevisam.apk`. It needs Rust, the Android SDK and NDK, a JDK and Gradle. The signing key is not in the repository; see `android/app/build.gradle.kts`.
- `bash build-windows.sh` makes `dist/Minevisam-Setup.exe`. It needs Rust, the .NET SDK and Inno Setup.
- The website: `web-app/README.md`.

## License
Copyright (C) 2026 [Mohammadhossein Jadidi](https://mohammadhosseinjadidi.ir). The code of this project is free software under the [GNU General Public License, version 3](LICENSE).

The speech engine (Apache 2.0), the models (Apache 2.0, MIT and MPL 2.0), the font (SIL OFL 1.1) and the libraries are the work of others and keep their own licenses: [credits](legal/credits.en.txt), [full texts](legal/licenses.txt).
