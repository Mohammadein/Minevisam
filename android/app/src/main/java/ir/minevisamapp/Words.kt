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

    /** From what was typed; null if there is nothing to write. */
    fun word(heard: String, written: String): Word? {
        fun clean(s: String) = s.replace(Regex("[=\\s]+"), " ").trim()
        return clean(written).takeIf { it.isNotEmpty() }?.let { Word(clean(heard), it) }
    }
}
