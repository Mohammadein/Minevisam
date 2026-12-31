# Help: the same topics on the site and in the apps

The texts of all topics are in `design/help.json`: `{ android: […], windows: […], web: […] }`, each topic `{ id, fa: [title, paragraph, …], en: [title, paragraph, …] }` in the order to show them. The site is built from this file. The apps can carry it as it is (their part only) or port the texts. It is written with «ه‌ی»; an app that writes «هٔ» can replace "ه‌ی " with "هٔ ".

- `"hide": true`: the feature is not released yet, the site leaves the topic out. **Whoever releases the feature checks the text, removes the mark** and asks for the site to be published again. The web topics are kept by the website thread, the Android and Windows ones by the app thread: correct them there if a text is not what the app does.
- The videos are only on the site (the user's decision, 2026-12-30). An app shows the text and a button «ویدیوش رو ببین» / "Watch the video", which opens the address in the browser. No internet permission is needed for that. An app cannot know whether a topic has a video yet; the page then shows the text only.

## Addresses, fixed
`https://minevisamapp.ir/#help/<app>/<id>` opens the help with that topic open, for example `https://minevisamapp.ir/#help/android/menu`. `#help/<app>` opens the list of one app, `#help` the site's own. An unknown id opens the list. Never rename an id that has been released.

- android: start, denied, button, menu, phrases (hidden), language, marks, words, files, sound, translate, history, widget, keyboard, look
- windows: start, button, shortcut, menu (hidden), phrases (hidden), language, marks, words, files, sound, translate, history, look
- web: start, files, tab, translate, phrases, words, marks, history, offline

## Adding a video
Put the file into `web-app/videos/` with the name `<app>-<id>`, for example `android-menu.mp4` (also .mov, .mkv, .webm, .m4v); all names are in `web-app/videos/names.txt`. Then double-click `web-app/videos/publish.cmd` (or `node videos.mjs` in `web-app`). It makes a small version (at most 1280 px on the longer side, at most 45 MB) and its picture with ffmpeg, uploads both and then the list `video/list.json`, which the help page reads each time. Neither the site nor the apps need a new version. To change a video, replace the file; to take it away, delete it; then the same double click.
