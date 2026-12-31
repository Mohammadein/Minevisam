package ir.minevisamapp

import android.annotation.TargetApi
import android.os.Build
import android.os.Bundle
import android.view.accessibility.AccessibilityNodeInfo

/** Puts the text into the field dictation started in. Worker thread. */
interface Writer {
    /** False: the field is not there now. */
    fun show(final: String, partial: String, last: Boolean = false): Boolean
    /** Writes the end; returns the words that found no place ("" if all did). */
    fun finish(final: String): String
    /** The end of what is written, as far as it may still be changed; "": nothing. */
    val tail: String get() = ""
    /** The user has not typed, moved or sent anything since. */
    fun untouched() = false
    /** Writes [new] in the place of [tail]; false: that is not possible any more. */
    fun swap(new: String) = false
}

/** The place where the text cursor is. Worker thread. */
interface Caret {
    /** Which text field it is in; null: none now. */
    val field: Any?
    /** Up to [n] characters before it, null if the app does not tell. */
    fun before(n: Int): CharSequence?
    /** Deletes [back] characters before it, then writes [add]. */
    fun replace(back: Int, add: String)
}

/** Android 13 and later: an accessibility service writes like a keyboard does. */
@TargetApi(Build.VERSION_CODES.TIRAMISU)
class ServiceCaret(private val s: ButtonService) : Caret {
    private val c get() = s.inputMethod?.currentInputConnection
    override val field get() = if (c == null) null else s.field

    override fun before(n: Int) = c?.getSurroundingText(n, 0, 0)?.let { it.text.subSequence(0, it.selectionStart.coerceIn(0, it.text.length)) }

    override fun replace(back: Int, add: String) {
        val c = c ?: return
        if (back > 0) {
            c.commitText("", 1, null) // ends the keyboard's own unfinished word, or the wrong letters would go
            c.deleteSurroundingText(back, 0)
        }
        if (add.isNotEmpty()) c.commitText(add, 1, null)
    }
}

/** Writes at the caret, and corrects only what it wrote itself. */
class CaretWriter(private val caret: Caret) : Writer {
    private val live = LiveText()
    private val field = caret.field
    private var fresh = true

    override fun show(final: String, partial: String, last: Boolean): Boolean {
        if (field == null || caret.field != field) {
            if (!fresh) live.leave(false)
            fresh = true
            return false
        }
        // has the user moved the caret, typed, or sent the message since?
        val was = live.current
        val left = caret.before(was.length + 1)
        if (fresh || (left != null && !left.endsWith(was))) {
            live.leave(LiveText.needsNoSpace(left))
            fresh = false
        }
        val e = live.next(final, partial, last)
        if (e.back > 0 || e.add.isNotEmpty()) caret.replace(e.back, e.add)
        return true
    }

    override fun finish(final: String) = if (show(final, "", true)) "" else live.rest(final)

    override val tail get() = if (fresh) "" else live.tail
    override fun untouched() = !fresh && field != null && caret.field == field && caret.before(live.current.length + 1)?.endsWith(live.current) == true
    override fun swap(new: String): Boolean {
        if (!untouched()) return false
        live.swap(new).let { if (it.back > 0 || it.add.isNotEmpty()) caret.replace(it.back, it.add) }
        return true
    }
}

/** Before Android 13: sets the whole text of the field. */
class NodeWriter(private val node: AccessibilityNodeInfo?) : Writer {
    private val live = LiveText()
    private var head = ""
    private var after = ""
    private var set: String? = null

    private fun text(n: AccessibilityNodeInfo) = if (n.isShowingHintText) "" else n.text?.toString() ?: ""

    override fun show(final: String, partial: String, last: Boolean): Boolean {
        val n = node ?: return false
        if (!n.refresh() || !n.isEditable) { live.leave(false); set = null; return false }
        val now = text(n)
        if (now != set) {
            val at = n.textSelectionStart.let { if (it in 0..now.length) it else now.length }
            head = now.substring(0, at)
            after = now.substring(at)
            live.leave(LiveText.needsNoSpace(head))
        }
        val e = live.next(final, partial, last)
        if (e.back == 0 && e.add.isEmpty()) { set = now; return true }
        return put(n)
    }

    private fun put(n: AccessibilityNodeInfo): Boolean {
        val all = head + live.current + after
        val ok = n.performAction(AccessibilityNodeInfo.ACTION_SET_TEXT, Bundle().apply { putCharSequence(AccessibilityNodeInfo.ACTION_ARGUMENT_SET_TEXT_CHARSEQUENCE, all) })
        val at = head.length + live.current.length
        n.performAction(AccessibilityNodeInfo.ACTION_SET_SELECTION, Bundle().apply {
            putInt(AccessibilityNodeInfo.ACTION_ARGUMENT_SELECTION_START_INT, at)
            putInt(AccessibilityNodeInfo.ACTION_ARGUMENT_SELECTION_END_INT, at)
        })
        set = all
        return ok
    }

    override fun finish(final: String) = if (show(final, "", true)) "" else LiveText.plain(final)

    override val tail get() = if (set == null) "" else live.tail
    override fun untouched() = node != null && set != null && node.refresh() && node.isEditable && node.isFocused && text(node) == set
    override fun swap(new: String): Boolean {
        if (!untouched()) return false
        live.swap(new)
        return put(node!!)
    }
}

/** Writes only what is final, a sentence at a time. */
class Sentences(private val w: Writer) : Writer {
    override fun show(final: String, partial: String, last: Boolean) = w.show(final, "", last)
    override fun finish(final: String) = w.finish(final)
    override val tail get() = w.tail
    override fun untouched() = w.untouched()
    override fun swap(new: String) = w.swap(new)
}

/** Writes every sentence in the other language, once it is complete: nothing that is written changes under the reader's eyes. */
class Translating(private val w: Writer, private val translate: (String) -> String) : Writer {
    /** Each sentence, and what it became. */
    private val done = mutableListOf<Pair<String, String>>()
    /** Some of it is not translated; that is left over in the speaker's own words. */
    @Volatile var failed = false
        private set
    /** What there is of the translation. */
    val text get() = LiveText.plain(done.joinToString(" ") { it.second })

    private fun all(final: String, last: Boolean): String {
        val now = sentences(final, last)
        val same = now.zip(done).takeWhile { (a, b) -> a == b.first }.size
        done.subList(same, done.size).clear()
        for (s in now.drop(same)) done += s to when {
            s[0] == '\n' -> s
            failed -> ""
            else -> try { translate(s) } catch (e: Throwable) { failed = true; "" }
        }
        return done.joinToString(" ") { it.second }
    }

    override fun show(final: String, partial: String, last: Boolean) = w.show(all(final, last), "", last)

    override fun finish(final: String): String {
        val rest = w.finish(all(final, true))
        return if (failed) LiveText.plain(done.dropWhile { it.second.isNotEmpty() }.joinToString(" ") { it.first }) else rest
    }

    companion object {
        /** The complete sentences, and new lines on their own; at the end ([last]) also what has no end. */
        fun sentences(t: String, last: Boolean): List<String> {
            val all = mutableListOf<String>()
            val now = mutableListOf<String>()
            fun end() { if (now.isNotEmpty()) all += now.joinToString(" "); now.clear() }
            for (w in LiveText.words(t)) {
                if (w[0] == '\n') { end(); all += w; continue }
                now += w
                // somebody who never ends a sentence still sees something
                if (w.trimEnd('»', '"', ')').lastOrNull()?.let { it in ".!?؟…" } == true || now.size >= 45) end()
            }
            if (last) end()
            return all
        }
    }
}

/** No text field: all of the text is left over, to be copied. */
object Nowhere : Writer {
    override fun show(final: String, partial: String, last: Boolean) = false
    override fun finish(final: String) = LiveText.plain(final)
}
