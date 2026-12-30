# Minevisam «می‌نویسم»

Voice typing for Persian and English that works without internet: an app for Android, one for Windows and a web version ([minevisamapp.ir](https://minevisamapp.ir)). A floating button listens and writes into whatever field is in use. All of the recognition and translation runs on the device.

| Folder | What it is |
|---|---|
| `engine/tinyasr` | [TinyASR](https://github.com/dkaraush/tinyasr), the speech recognition, at the commit in `UPSTREAM_COMMIT` with the changes in `engine/patches` |
| `engine/core` | What the apps need of it, in Rust: live dictation, files, commands, translation |
| `android` | The Android app (Kotlin) |
| `windows` | The Windows app (C#, WPF) and its installer (Inno Setup) |
| `web-app` | The website; see its own README |
| `design` | The design: `round-2/SPEC.md`, the microphone character (`MASCOT.md`), the help texts (`HELP.md`) |
| `legal` | Licenses, credits and privacy texts, which the apps show |

## Models
They are not in the repository. `bash engine/fetch-models.sh` fetches them into `engine/models` (about 120 MB) and checks them.

## Building (Git Bash on Windows)
- `bash build-android.sh` makes `dist/Minevisam.apk`. It needs Rust, the Android SDK and NDK, a JDK and Gradle.
- `bash build-windows.sh` makes `dist/Minevisam-Setup.exe`. It needs Rust, the .NET SDK and Inno Setup.
- The website: `web-app/README.md`.

What each needs exactly is at the top of the script.

## Not in the repository
- `android/signing`: the key that signs the Android app and its password. **Keep a copy somewhere safe**: without this key no update can be installed over the app.
- The key of the web host, recordings and videos, and everything the builds make (`dist`, `target`, `build`, …).

## Working here
Several people or sessions may work in this folder at once: commit only your own paths (`git add <paths>`, never everything), and do not reset, stash or switch branches.

All scripts use relative paths, so the folder can be renamed. The exception is `design/round-1/shoot.sh`, an old script.
