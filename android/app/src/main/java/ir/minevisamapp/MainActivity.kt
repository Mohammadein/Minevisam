package ir.minevisamapp

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Intent
import android.content.res.ColorStateList
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.RippleDrawable
import android.os.Build
import android.os.Bundle
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.FrameLayout
import android.widget.LinearLayout

/** The setup, until everything is ready; then a place to talk, and what is changed often. */
class MainActivity : Access() {
    private var practice: Practice? = null
    /** Of what was said here. */
    private var other: Translated? = null

    override fun onCreate(state: Bundle?) {
        super.onCreate(state)
        if (asked.getBoolean("ready", false)) home(state == null) else setup(state == null)
    }

    override fun onPause() {
        practice?.stop()
        super.onPause()
    }

    override fun covered() { practice?.stop() }

    // ---- the setup

    /** «You talk, I write», with the logo as its last word; it is written when it comes ([fresh]). */
    private fun headline(fresh: Boolean, beside: Int = 0): View {
        fun big(t: String, after: Long, time: Long) = Ink(this).apply {
            text = t
            look(33f, weight = 300, line = 1.45f)
            setTextColor(getColor(R.color.fg))
            layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT)
            if (fresh) write(after, time)
        }
        if (Lang.en) return column(big("You talk,", 50, 500), big("I write.", 400, 500)).apply { pad(24, 0, 24, 0) }
        val i = big("من", 400, 300)
        val room = resources.displayMetrics.widthPixels - dp(48) - beside - dp(12) - i.paint.measureText("من").toInt()
        val w = minOf(TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_SP, 172f, resources.displayMetrics).toInt(), room)
        val logo = Logo(this, LOGO_BASELINE)
        if (fresh) logo.write(550)
        return column(
            big("تو حرف بزن،", 50, 500),
            LinearLayout(this).apply {
                addView(i, LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { marginEnd = dp(12) })
                addView(logo, LinearLayout.LayoutParams(w, (w * LOGO_HEIGHT).toInt()))
            },
        ).apply { pad(24, 0, 24, 0) }
    }

    /** What to do when the phone does not let the button be turned on; nearly every first installation gets there. */
    private fun help() = column(
        label(tr("گوشی اجازه نداد؟", "Phone didn't allow it?"), 17f, weight = 700),
        label(tr("نگران نباش، طبیعیه. اندروید بار اول جلوی برنامه‌هایی رو که از فایل نصب شدن می‌گیره و می‌نویسه «App was denied access».",
            "That is normal. The first time, Android blocks apps installed from a file, and says “App was denied access”."), 14.5f, R.color.mut),
        LinearLayout(this).apply {
            gravity = Gravity.CENTER_VERTICAL
            minimumHeight = dp(36)
            addView(label(tr("قدم‌به‌قدم بازش کن", "Unlock it step by step"), 15.5f, weight = 700), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
            addView(icon(R.drawable.ic_chevron, R.color.fg, mirrored = true), LinearLayout.LayoutParams(dp(20), dp(20)))
        },
    ).apply {
        pad(16, 12, 14, 8)
        layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 14, bottom = 6)
        setOnClickListener { restricted() }
    }

    private fun setup(fresh: Boolean) {
        fun step(title: String, done: String, vararg content: View) = Step(this,
            label(title, 19f, line = 28f / 19).apply { if (Build.VERSION.SDK_INT >= 28) isAccessibilityHeading = true },
            label(done, 15f, R.color.done), column(*content))
        fun text(t: String) = label(t, 15f, R.color.mut, line = 1.75f)

        val help = help()
        var tries = 0
        var over = false
        val said = Said(this, tr("دکمه رو بزن و بگو «سلام»", "Tap the button and say “hello”")).apply { look(21f, line = 1.65f); minHeight = dp(72); layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 4); clear() }
        val p = Practice(this, said) { live, heard ->
            if (!live) {
                // somebody who is not heard may still go on
                if (heard || ++tries > 1) over = true
                refresh(true)
            }
        }
        practice = p
        p.button.layoutParams = size(MATCH_PARENT, 64, top = 4, bottom = 4)
        p.button.setOnClickListener { p.toggle() }
        val finish = go(tr("تموم شد، بریم", "Done, let's go")) { asked.edit().putBoolean("ready", true).apply(); home(true); welcome() }
        val again = link(tr("یه بار دیگه", "Once more")) { over = false; refresh(true); p.toggle() }
        val floating = tr("دکمهٔ شناور", "Floating button")

        val steps = Steps(this, listOf(
            step(tr("میکروفون", "Microphone"), tr("اجازه دادی", "Allowed"),
                text(tr("فقط وقتی گوش می‌دم که خودت دکمه رو زده باشی.", "I only listen after you have tapped the button.")), go(tr("اجازه می‌دم", "Allow")) { askMic() }),
            step(floating, tr("روشن شد", "Turned on"),
                text(tr("کنار کیبورد خودت می‌شینه، توی هر برنامه‌ای که می‌نویسی. نگهش داری، منوی زبان و کپی و ترجمه باز می‌شه.",
                    "Next to your own keyboard, in every app you write in. Hold it for a small menu: speech language, copy, translate.")),
                go(tr("روشنش کن", "Turn it on")) { explain() }, help,
                link(tr("به‌جاش کیبورد صوتی می‌خوام", "I'd rather have a voice keyboard")) { voiceKeyboard() }),
            step(tr("یه جمله امتحان کن", "Try a sentence"), "", said, p.button, finish, again),
        ))

        show(column(
            // for whoever cannot read this page
            link(if (Lang.en) "فارسی" else "English") { speak(if (Lang.en) "fa" else "en") }.apply { layoutParams = LinearLayout.LayoutParams(WRAP_CONTENT, WRAP_CONTENT).apply { gravity = Gravity.END; marginEnd = dp(24); topMargin = dp(8) } },
            headline(fresh),
            steps.apply { pad(0, 4, 0, 24); layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 20) },
            View(this).apply { layoutParams = LinearLayout.LayoutParams(1, 0, 1f) },
            LinearLayout(this).apply {
                pad(24, 0, 24, 28)
                addView(icon(R.drawable.ic_lock, R.color.mut), LinearLayout.LayoutParams(dp(20), dp(20)).apply { marginEnd = dp(10); topMargin = dp(2) })
                addView(label(tr("این نرم‌افزار بدون اینترنت کار می‌کنه و تمام پردازش‌ها روی گوشی خودت انجام می‌شه و صدات به هیچ جا فرستاده نمی‌شه.",
                    "This app works without the internet. All processing happens on your own phone, and your voice is never sent anywhere."), 14f, R.color.mut), LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
            },
        ))

        refresh = { animate ->
            val button = button
            val now = if (!mic) 0 else if (!button && !keyboard) 1 else 2
            for ((i, s) in steps.steps.withIndex()) {
                s.title.typeface = weight(if (i > now) 500 else 700)
                s.title.setTextColor(getColor(if (i > now) R.color.mut else R.color.fg))
                s.done.visibility = if (i < now) View.VISIBLE else View.GONE
                s.fold.open(i == now, animate)
            }
            steps.steps[1].done.text = if (button) tr("روشن شد", "Turned on") else tr("کیبورد صوتی روشن شد", "The voice keyboard is on")
            steps.reached = now + 1
            visible(help, locks)
            // louder once it has really happened
            help.background = RippleDrawable(ColorStateList.valueOf(RIPPLE), GradientDrawable().apply {
                setColor(getColor(R.color.bg)); cornerRadius = dp(18).toFloat()
                if (refused) setStroke(dp(3), getColor(R.color.on)) else setStroke(dp(1), getColor(R.color.off))
            }, null)
            visible(p.button, !over)
            visible(finish, over)
            visible(again, over)
        }
        refresh(false)
    }

    /** To somebody new, once, right after the setup. */
    private fun welcome() = open(
        tr("می‌خوای ببینی چه کارهایی بلدم؟", "Would you like to see what I can do?"),
        label(tr("یه راهنمای کوتاهه. بعداً هم از «راهنما» توی همین صفحه بازش می‌کنی.", "It is a short guide. Later you will find it under “Help” on this page."), 15.5f, R.color.mut).apply { layoutParams = size(MATCH_PARENT, WRAP_CONTENT) },
        go(tr("آره، نشونم بده", "Yes, show me")) { close(); startActivity(Intent(this, HelpActivity::class.java)) },
        quiet(tr("نه، بعداً می‌بینم", "No, later")) { close() },
    )

    // ---- home

    private fun home(fresh: Boolean) {
        practice?.stop()
        // the headline and what is said share one place
        // the microphone stands beside the headline, a bit smaller where there is little room
        val c = resources.configuration
        val size = dp(if (c.screenWidthDp < 340 || c.fontScale > 1.2f) 48 else 64)
        val buddy = Buddy(this, settings)
        val head = LinearLayout(this).apply {
            addView(headline(fresh, size + dp(12)).apply { setPadding(0, 0, 0, 0) }, LinearLayout.LayoutParams(0, WRAP_CONTENT, 1f))
            addView(buddy, LinearLayout.LayoutParams(size, size).apply { marginStart = dp(12) })
        }
        val said = Said(this, "").apply {
            look(27f, weight = 300, line = 1.65f)
            filled = { on ->
                if (head.alpha != (if (on) 0f else 1f)) head.animate().alpha(if (on) 0f else 1f).setDuration(180)
                buddy.visibility = if (on) View.INVISIBLE else View.VISIBLE
            }
            clear()
        }
        val top = FrameLayout(this).apply { addView(head); addView(said, FrameLayout.LayoutParams(MATCH_PARENT, WRAP_CONTENT)) }
        val copy = pill("", R.drawable.ic_copy) {}
        fun ready(copied: Boolean) {
            copy.text = if (copied) tr("کپی شد", "Copied") else tr("کپی متن", "Copy text")
            copy.setCompoundDrawablesRelativeWithIntrinsicBounds(if (copied) R.drawable.ic_check else R.drawable.ic_copy, 0, 0, 0)
        }
        copy.setOnClickListener {
            getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("", said.words))
            ready(true)
            copy.announceForAccessibility(copy.text)
        }
        ready(false)
        val under = Under().apply { pad(0, 10, 0, 0) }
        lateinit var translate: View
        translate = pill(tr("ترجمه", "Translate"), R.drawable.ic_translate) {
            val t = other?.takeIf { it.failed } ?: Translated(said.words).also { other = it }
            t.start(this) {
                if (isDestroyed || other !== t) return@start
                under.show(t)
                translate.visibility = if (t.failed) View.VISIBLE else View.INVISIBLE
            }
        }
        val tools = Flow(this, dp(8)).apply {
            pad(0, 12, 0, 0)
            addView(copy)
            addView(translate)
            visibility = View.INVISIBLE // keeps its place, so that nothing jumps
        }
        // beside the button, not in it: there is only the wave
        val hint = label(tr("بزن روش و حرف بزن", "Tap it and speak"), 15f, R.color.mut).apply {
            textAlignment = View.TEXT_ALIGNMENT_CENTER
            importantForAccessibility = View.IMPORTANT_FOR_ACCESSIBILITY_NO // the button says it itself
            layoutParams = size(MATCH_PARENT, WRAP_CONTENT, top = 8)
        }
        val p = Practice(this, said) { live, _ ->
            ready(false)
            hint.visibility = if (live) View.INVISIBLE else View.VISIBLE
            other?.cancel()
            other = null
            under.show(null)
            translate.visibility = View.VISIBLE
            tools.visibility = if (!live && said.words.isNotEmpty()) View.VISIBLE else View.INVISIBLE
        }
        practice = p
        p.button.layoutParams = size(MATCH_PARENT, 76, top = 14)
        p.button.setOnClickListener { if (mic) p.toggle() else askMic() }

        val names = listOf("fa" to tr("فارسی", "Persian"), "en" to tr("انگلیسی", "English"))
        val (language, languageName) = row(tr("زبان گفتار", "Speech language")) { pick(tr("به چه زبانی حرف می‌زنی؟", "Which language do you speak?"), names, settings.language) { settings.language = it } }
        val (english, _) = toggle(tr("کلمه‌های انگلیسی وسط فارسی", "English words inside Persian"), settings.english) { settings.english = !settings.english; it.isChecked = settings.english }
        val (words, count) = row(tr("کلمه‌های من", "My words")) { startActivity(Intent(this, WordsActivity::class.java)) }
        // only Android itself can turn it on and off
        val (floating, isOn) = toggle(tr("دکمهٔ شناور", "Floating button"), button) { if (button) openAccessibility() else explain() }
        val (keys, keysOn) = row(tr("کیبورد صوتی", "Voice keyboard")) { voiceKeyboard() }
        val (sound, _) = row(tr("صدا و فایل به متن", "Sound and files to text")) { startActivity(Intent(this, TranscriptActivity::class.java)) }
        val (before, _) = row(tr("سابقهٔ گفته‌ها", "What I said")) { startActivity(Intent(this, HistoryActivity::class.java)) }
        val (helps, _) = row(tr("راهنما", "Help")) { startActivity(Intent(this, HelpActivity::class.java)) }
        val (more, _) = row(tr("تنظیمات", "Settings")) { startActivity(Intent(this, SettingsActivity::class.java)) }
        val rows = listOf(language, english, words, sound, floating, keys, before, helps, more).associateWith { ruled(it) }
        (rows.getValue(english) as LinearLayout).addView(note(tr("روشن: برنامه رو update کن\nخاموش: برنامه رو آپدیت کن", "On: \u2067برنامه رو update کن\u2069\nOff: \u2067برنامه رو آپدیت کن\u2069")))

        show(column(
            column(top, under, tools, p.button, hint).apply { pad(24, 24, 24, 0) },
            column(*rows.values.toTypedArray()).apply { pad(24, 20, 24, 28) },
        ), still = fresh)

        refresh = {
            languageName.text = names.first { it.first == settings.language }.second
            count.text = String.format(Lang.locale, "%d", Words.read(settings.words).size)
            keysOn.text = if (keyboard) tr("روشن", "On") else tr("خاموش", "Off")
            isOn.isChecked = button
            for (v in listOf(english, words)) visible(rows.getValue(v), settings.language == "fa")
        }
        refresh(false)
        if (fresh) {
            p.button.unfold(if (Lang.en) 950 else 1850) // when the headline is written
            arrive(rows.values.toList())
            buddy.arrive(if (Lang.en) 950 else 1850)
            if (!calm) hint.run { alpha = 0f; animate().alpha(1f).setStartDelay(if (Lang.en) 1450 else 2350).setDuration(500) }
        }
    }

    private companion object {
        /** Of the picture of the logo, as parts of its width and of its height. */
        const val LOGO_HEIGHT = 305f / 815
        const val LOGO_BASELINE = 155f / 305
    }
}
