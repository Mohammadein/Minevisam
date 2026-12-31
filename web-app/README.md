# می‌نویسم، نسخه‌ی وب

سایت کاملاً ایستا؛ همه‌ی کار داخل مرورگر انجام می‌شود.

- دیدن سایت: `open-site.cmd` (یا `node server.mjs --open`)، نشانی `http://localhost:8790/`
- انتشار: `node release.mjs` و بعد `python publish.py` (فضای آروان `minevisam-site`، دامنه `minevisamapp.ir`). فقط پوشه‌ی `release` بالا می‌رود.
- متن و ظاهر: `site/js/*.js` و `site/app.css`. صفحه‌ی اصلی از `index.src.html` ساخته می‌شود.
- بعد از تغییر `index.src.html`، مدل، موتور یا مجوزها: `node build.mjs`
- ترجمه: `engine/translate` همان کد ترجمه‌ی اپ‌ها (`../engine/core`) را برای مرورگر می‌سازد؛ `site/js/translate.js` طرف صفحه است و `translator.js` طرف کارگر. مدل هر جهت (حدود ۱۵ مگابایت) اولین بار که لازم شود دانلود می‌شود.
- میکروفون بامزه: `site/js/mic.js`؛ شکل و حرکت‌هایش از `../design/mascot.js` می‌آید (`../design/MASCOT.md`).
- راهنما: متن‌ها در `../design/help.json`، بعد از هر تغییر: `build.mjs`، `release.mjs`، `publish.py`.
- ویدیوهای راهنما: فایل با یکی از اسم‌های `videos/names.txt` در `videos/`، بعد دو بار کلیک روی `videos/publish.cmd` (همان `node videos.mjs`). نسخه‌ی تازه‌ای از سایت یا اپ‌ها لازم نیست: صفحه‌ی راهنما فهرست `video/list.json` را هر بار از سایت می‌خواند. `ffmpeg` لازم است.
- انیمیشن آغاز: در `../teaser/web` ساخته می‌شود و `build.mjs` آن را به `site/js/intro.js` و `site/sound` می‌آورد. هر مرورگر یک بار خودش می‌بیند (`seen` در تنظیمات)؛ دوباره دیدنش با دکمه‌ی صفحه‌ی اول، در «تنظیمات»، یا با نشانی `#intro` است که همیشه نشانش می‌دهد (دکمه‌ی اپ‌ها همین را باز می‌کند). با «حرکت کمتر» خودش پخش نمی‌شود.
- کلمه‌های پیش‌فرض (در «کلمه‌های من»): از `../engine/core/src/english.tsv`. کلمه‌ی تازه آنجا اضافه می‌شود؛ بعد `sh engine/build.sh` و `node build.mjs`.
- آیکون‌ها: از مجموعه‌ی مشترک `../design/icons`؛ `build.mjs` آن را در `site/js/icons.js` می‌گذارد و `pic('نام')` یکی را می‌کشد.
- صفحه‌ی دانلود و لینک‌ها (`#download`): نشانی و حجم (مگابایت) در `links.json`. لینکی که نشانی ندارد «به‌زودی» نشان داده می‌شود. `node downloads.mjs` فایل‌های آخرین انتشار گیت‌هاب را امتحان می‌کند و اگر هر دو دانلود شوند، لینک‌ها را می‌نویسد؛ بعد `build.mjs`، `release.mjs`، `publish.py`.
- عبارت‌های پرکاربرد: `site/js/often.js`
- در گیت، چیزهایی که `build.mjs` می‌سازد نیست (`.gitignore`).
- انیمیشن‌ها: آخر `site/app.css`؛ `glide` و `melt` در `common.js`.
- بعد از تغییر موتور (Rust): `engine/build.sh` و بعد `node build.mjs`
- روی گوشی، با کابل و USB debugging: `adb reverse tcp:8790 tcp:8790` و بعد همان نشانی در Chrome گوشی. میکروفون بیرون از localhost فقط با https کار می‌کند.
