package ir.minevisamapp

/** Delete [back] characters before the caret, then write [add]. */
data class Edit(val back: Int, val add: String)

/**
 * Turns the recognizer's changing text into small edits at the caret. Words are written once two updates agree on
 * them; the last ones may still be corrected. After [leave] what is written is final and only new words follow.
 */
class LiveText {
    private var before = emptyList<String>()
    private var typed = emptyList<String>()
    private var skip = 0
    private var glue = true

    /** What the last edits left before the caret. */
    var current = ""
        private set

    fun next(final: String, partial: String, last: Boolean): Edit {
        val done = words(final)
        val all = words(final + partial)
        var settled = done.size
        if (!last) while (settled < all.size && settled < before.size && all[settled] == before[settled]) settled++
        before = all
        val kept = skip + typed.size
        if (!last && kept > settled && kept <= all.size && typed == all.subList(skip, kept)) settled = kept

        typed = if (settled > skip) all.subList(skip, settled).toList() else emptyList()
        var want = join(typed)
        if (want.isNotEmpty() && !glue && want[0] != '\n') want = " $want"
        var same = want.commonPrefixWith(current).length
        if (same > 0 && want[same - 1].isHighSurrogate()) same--
        val e = Edit(current.length - same, want.substring(same))
        current = want
        return e
    }

    /** The caret moved, or the field changed: [glued] if the next word needs no space before it. */
    fun leave(glued: Boolean) {
        skip += typed.size
        typed = emptyList()
        current = ""
        glue = glued
    }

    /** What is written is changed to [new], after all: the edit for it. */
    fun swap(new: String): Edit {
        val want = current.substring(0, current.length - tail.length) + new
        var same = want.commonPrefixWith(current).length
        if (same > 0 && (want.getOrNull(same - 1)?.isHighSurrogate() == true)) same--
        return Edit(current.length - same, want.substring(same)).also { current = want }
    }

    /** What can still be changed, without the space before it. */
    val tail get() = current.trimStart()

    /** The words of the whole text that are not written. */
    fun rest(final: String) = words(final).drop(skip + typed.size).let(::join)

    companion object {
        fun words(s: String) = s.split(' ').filter { it.isNotEmpty() }
        /** A new line is a word of its own, with no spaces around it. */
        fun join(words: List<String>) = buildString {
            for (w in words) {
                if (isNotEmpty() && w[0] != '\n' && last() != '\n') append(' ')
                append(w)
            }
        }
        /** The recognizer's text as it is read. */
        fun plain(s: String) = join(words(s)).trim()
        fun needsNoSpace(before: CharSequence?) = before.isNullOrEmpty() || before.last().isWhitespace()
    }
}
