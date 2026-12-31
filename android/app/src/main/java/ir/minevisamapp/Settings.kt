package ir.minevisamapp

import android.content.Context
import kotlin.properties.ReadWriteProperty
import kotlin.reflect.KProperty

class Settings(c: Context) {
    private val p = c.getSharedPreferences("settings", Context.MODE_PRIVATE)

    private fun text(key: String, d: String) = saved({ p.getString(key, d)!! }) { p.edit().putString(key, it).apply() }
    private fun flag(key: String, d: Boolean) = saved({ p.getBoolean(key, d) }) { p.edit().putBoolean(key, it).apply() }
    private fun number(key: String, d: Float) = saved({ p.getFloat(key, d) }) { p.edit().putFloat(key, it).apply() }
    private fun <T> saved(get: () -> T, set: (T) -> Unit) = object : ReadWriteProperty<Settings, T> {
        override fun getValue(thisRef: Settings, property: KProperty<*>) = get()
        override fun setValue(thisRef: Settings, property: KProperty<*>, value: T) = set(value)
    }

    init {
        // until 3.3 all of the menu was on: whoever has chosen for themselves keeps what they see
        if (!p.contains("since")) p.edit().apply {
            if (listOf("copy", "again", "phrases", "language", "translate", "share").any { p.contains("menu $it") })
                for (k in listOf("menu translate", "menu share")) putBoolean(k, p.getBoolean(k, true))
            putInt("since", 34)
        }.apply()
    }

    // ---- the app
    /** fa, en. */
    var appLanguage by text("app language", "fa")
    /** "" as the phone, light, dark. */
    var theme by text("theme", "")
    /** Keeps what was said. */
    var history by flag("history", true)

    // ---- the speech
    /** fa, en. */
    var language by text("language", "fa")
    /** The larger Persian-only model. */
    var accurate by flag("accurate", false)
    /** Less work for the processor; phones that are slow start with it. */
    var saving by flag("saving", Engine.slow)
    /** Known English words in Latin letters. */
    var english by flag("english", true)
    var words by text("words", "")
    /** Known English words that are to stay in Persian letters, one per line. */
    private var persian by text("persian", "")
    var persianWords: Set<String>
        get() = persian.lines().filterTo(mutableSetOf()) { it.isNotEmpty() }
        set(v) { persian = v.joinToString("\n") }
    var punctuation by flag("punctuation", true)
    /** «خط جدید» starts a new line. */
    var lines by flag("lines", true)
    /** «ویرگول» writes a comma. */
    var marks by flag("marks", false)
    /** "" as heard, fa, latin. */
    var digits by text("digits", "")
    /** Files in Persian are read by both models, and the words they do not agree on get a colour. */
    var doubts by flag("doubts", false)
    /** The same after speaking with the floating button; the words are asked about beside it. */
    var liveDoubts by flag("live doubts", true)
    /** Seconds without a word until the microphone goes off. */
    var silence by number("silence", 30f)

    // ---- the floating button
    /** Always, and not only in text fields. */
    var always by flag("always", false)
    var scale by number("scale", 1f)
    var opacity by number("opacity", 0.5f)
    /** Packages it stays away from, one per line. */
    private var hidden by text("hidden", "")
    var hiddenApps: Set<String>
        get() = hidden.lines().filterTo(mutableSetOf()) { it.isNotEmpty() }
        set(v) { hidden = v.joinToString("\n") }
    var onLeft by flag("left", false)
    /** Height of the button on the screen, 0..1. */
    var height by number("height", 0.4f)

    /** What is said is written in the other language. */
    var translate by flag("translate", false)

    // ---- writing
    /** Word by word, and not sentence by sentence. */
    var live by flag("live", true)
    // what the menu of the button has; without any there is no menu
    var menuCopy by flag("menu copy", true)
    var menuLanguage by flag("menu language", true)
    // off at first since 3.4, so that the menu begins with four
    var menuTranslate by flag("menu translate", false)
    var menuShare by flag("menu share", false)
    var menuPhrases by flag("menu phrases", true)
    /** New in 3.1: who has turned all the others off wants no menu. */
    var menuAgain: Boolean
        get() = p.getBoolean("menu again", menuCopy || menuPhrases || menuLanguage || menuTranslate || menuShare)
        set(v) = p.edit().putBoolean("menu again", v).apply()
    val menu get() = menuCopy || menuAgain || menuPhrases || menuLanguage || menuTranslate || menuShare
    /** What is said often; see [Phrases]. */
    var phrases by text("phrases", "")
    /** The microphone moves: by itself now and then, when it comes, and into other shapes. */
    var greets by flag("greets", true)
    var vibrate by flag("vibrate", true)
    /** Music stops while speaking. */
    var hush by flag("hush", true)

    val model get() = if (accurate && language == "fa") "fa" else "en-fa"

    /** For recordings of others: they do not speak to the app. */
    val plainStyle get() = style.split(" ").filter { it != "lines" && it != "marks" }.joinToString(" ")

    /** For the translation, which needs whole sentences. */
    val markedStyle get() = style.split(" ").filter { it != "nopunct" }.joinToString(" ")

    /** For files: in Persian the Persian-only model makes fewer mistakes, and nobody waits for each word. */
    fun fileSpeech() = speech("$plainStyle file").let { if (language == "fa") it.copy(model = "fa") else it }

    fun speech(style: String = this.style) = Speech(model, language, saving, english, Words.all(words, persianWords), style)

    /** As the recognizer reads it. */
    val style get() = listOfNotNull("nopunct".takeIf { !punctuation }, "lines".takeIf { lines }, "marks".takeIf { marks },
        digits.takeIf { it == "latin" || language == "fa" }).joinToString(" ")
}
