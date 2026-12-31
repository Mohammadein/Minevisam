# The icons, everywhere the same

`icons.json` has one path for each icon; `svg/` has the same as files. Change them in `make.mjs`, then run `node make.mjs`. Preview: `preview.png`.

- Room 24 x 24, no fill, line 1.8, round ends and joins. A path works as it is in SVG, in an Android vector (`pathData`) and in WPF (`Geometry.Parse`).
- Beside a text: 22 px (dp), in the colour of the text, 12 px from it, in the middle of the first line. On the side where the text begins: right in Persian, left in English. No disc or box behind it, no other colours.
- They are not mirrored in Persian or English.
- Decoration for screen readers: the text says it all.
- Arrows of rows, switches and values stay where they are, on the other side.
- A choice among values (`۱۲۳`, «روشن», «تیره») needs no icons; the option itself has one.

| Icon | Belongs to |
|---|---|
| speak | حرف زدن, میکروفون |
| files | فایل به متن, صدا و فایل به متن |
| folder | انتخاب فایل‌ها |
| tab | صدای یه تب مرورگر (website) |
| sound | صدای گوشی, صدای کامپیوتر |
| speech | زبان گفتار, گفتار (the settings page), تغییر زبان توی منو, تغییر زبان گفتار |
| language | زبان برنامه |
| words | کلمه‌های من |
| history | سابقه‌ی گفته‌ها |
| keep | نگه داشتن سابقه |
| settings | تنظیمات |
| help | راهنما |
| about | درباره و مجوزها |
| download | دانلود و لینک‌ها, ذخیره, ذخیره‌ی همه |
| phrases | عبارت‌های پرکاربرد, عبارت‌های پرکاربرد توی منو |
| look | ظاهر |
| english | کلمه‌های انگلیسی وسط فارسی |
| punctuation | علامت‌گذاری خودکار |
| marks | گذاشتن علامت‌ها با صدا (گفتن علامت‌ها) |
| newline | رفتن به خط بعد با صدا (گفتن «خط جدید») |
| digits | شکل عددها (رقم‌ها) |
| timer | اگه ساکت بودی، خاموش بشه بعد از |
| saving | کم‌مصرف |
| model | مدل مخصوص فارسی |
| doubt | کلمه‌های مشکوک رو رنگی کن, نشون دادن کلمه‌های مشکوک |
| translate | ترجمه, ترجمه‌ی خودکار, ترجمه با دکمه‌ی شناور, ترجمه توی منو |
| button | دکمه‌ی شناور |
| menu | منوی دور دکمه |
| animation | انیمیشن‌های میکروفون |
| line | انیمیشن خط |
| shape | شکل دکمه (دایره یا خط) |
| size | اندازه |
| opacity | پررنگی دکمه |
| show | کی دیده بشه |
| hide | توی این برنامه‌ها نباشه |
| keyboard | کیبورد صوتی |
| shortcut | کلید میان‌بر |
| widget | ویجت صفحه‌ی اصلی گوشی |
| writing | نوشتن (the settings page), خودم می‌نویسم, ویرایش |
| live | هم‌زمان با حرف زدن بنویسه |
| vibrate | لرزش موقع زدن دکمه |
| music | قطع شدن آهنگ موقع حرف زدن |
| start | با روشن شدن ویندوز باز بشه |
| copy | کپی, کپی همه, کپی توی منو |
| share | اشتراک‌گذاری, اشتراک‌گذاری توی منو |
| page | Word, PDF |
| undo | برگردوندن |
| delete | پاک کردن, پاک کردن همه, پاک کردن لیست |
| add | اضافه کن, اضافه کردن فایل |
| search | جست‌وجو |
| close, check, stop, play | بستن, همین درسته, توقف, ویدیو |
| lock | صدات از این دستگاه بیرون نمی‌ره |
| windows, android, github | the three links and the tabs of the help |

## Topics of the help (`../help.json`)
start: `download`, on the website `speak`; denied: `lock`; button: `button`; menu: `menu`; shortcut: `shortcut`; phrases: `phrases`; language: `speech`; marks: `marks`; words: `words`;
files: `files`; tab: `tab`; sound: `sound`; translate: `translate`; history: `history`; widget: `widget`; keyboard: `keyboard`; look: `size`; offline: `lock`.
