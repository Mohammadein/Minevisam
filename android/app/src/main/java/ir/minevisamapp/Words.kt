package ir.minevisamapp

/** The user's own words. The recognizer reads them as lines «English = فارسی», or only a word it should expect. */
object Words {
    /** What is heard ("" for a word that is only expected), and what is written. */
    data class Word(val heard: String, val written: String)

    fun read(s: String) = s.lines().map { it.trim() }.filter { it.isNotEmpty() }.map {
        val i = it.indexOf('=')
        if (i < 0) Word("", it) else Word(it.substring(i + 1).trim(), it.substring(0, i).trim())
    }.filter { it.written.isNotEmpty() }

    fun write(words: List<Word>) = words.joinToString("\n") { if (it.heard.isEmpty()) it.written else "${it.written} = ${it.heard}" }

    /** A word the app knows by itself: how it is written, and how it sounds in Persian letters. */
    class Known(val english: String, val spellings: List<String>) {
        private val keys = (listOf(english) + spellings).map(::plain)

        /** How well it fits what is looked for, 0 is best; null: not at all. */
        fun fits(key: String) = when {
            key in keys -> 0
            keys.any { it.startsWith(key) } -> 1
            keys.any { key in it } -> 2
            else -> null
        }
    }

    /** From the engine's lines: English, tab, spellings with commas. */
    fun known(lines: String) = lines.lines().mapNotNull { l -> l.split('\t').takeIf { it.size == 2 }?.let { Known(it[0], it[1].split(',')) } }

    /** [all] for what is typed into the search, the best first. */
    fun search(all: List<Known>, t: String): List<Known> {
        val key = plain(t)
        return if (key.isEmpty()) all else all.mapNotNull { w -> w.fits(key)?.let { it to w } }.sortedBy { it.first }.map { it.second }
    }

    /** Without what makes no difference in a search. */
    private fun plain(s: String) = s.lowercase().filter { it != ' ' && it != '\u200c' && it != '-' }.replace('آ', 'ا').replace('ي', 'ی').replace('ئ', 'ی').replace('ك', 'ک')

    /** What the recognizer gets: the user's [words], and the known ones that stay Persian. */
    fun all(words: String, persian: Set<String>) = (listOf(words).filter { it.isNotEmpty() } + persian.map { "-$it" }).joinToString("\n")

    /** From what was typed; null if there is nothing to write. */
    fun word(heard: String, written: String): Word? {
        fun clean(s: String) = s.replace(Regex("[=\\s]+"), " ").trim()
        return clean(written).takeIf { it.isNotEmpty() }?.let { Word(clean(heard), it) }
    }
}
