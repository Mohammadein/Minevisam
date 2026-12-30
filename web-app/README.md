# می‌نویسم، نسخه‌ی وب

سایت کاملاً ایستا؛ همه‌ی کار داخل مرورگر انجام می‌شود.

- دیدن سایت: `open-site.cmd` (یا `node server.mjs --open`)، نشانی `http://localhost:8790/`
- انتشار: `node release.mjs` و بعد `python publish.py` (فضای آروان `minevisam-site`، دامنه `minevisamapp.ir`). فقط پوشه‌ی `release` بالا می‌رود.
- متن و ظاهر: `site/js/*.js` و `site/app.css`. صفحه‌ی اصلی از `index.src.html` ساخته می‌شود.
- بعد از تغییر `index.src.html`، مدل، موتور یا مجوزها: `node build.mjs`
- ترجمه: `engine/translate` همان کد ترجمه‌ی اپ‌ها (`../engine/core`) را برای مرورگر می‌سازد؛ `site/js/translate.js` طرف صفحه است و `translator.js` طرف کارگر. مدل هر جهت (حدود ۱۵ مگابایت) اولین بار که لازم شود دانلود می‌شود.
- انیمیشن‌ها: آخر `site/app.css`؛ `glide` و `melt` در `common.js`.
- بعد از تغییر موتور (Rust): `engine/build.sh` و بعد `node build.mjs`
- روی گوشی، با کابل و USB debugging: `adb reverse tcp:8790 tcp:8790` و بعد همان نشانی در Chrome گوشی. میکروفون بیرون از localhost فقط با https کار می‌کند.
