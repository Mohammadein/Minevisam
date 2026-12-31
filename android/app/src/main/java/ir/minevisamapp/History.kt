package ir.minevisamapp

import android.content.Context
import java.io.File
import java.nio.file.Files
import java.nio.file.StandardCopyOption
import org.json.JSONObject

/** What was said, newest first; only in the app's own files, which no backup takes along. Any thread. */
object History {
    /** [translation]: "" until there is one. */
    data class Said(val time: Long, val text: String, val translation: String = "")

    /** What was written last with the voice, as it stands in the text; kept in memory only, also while no history is kept. */
    @Volatile var last = ""
        private set

    fun wrote(t: String) { if (t.isNotEmpty()) last = t }

    /** The same, or after a restart the newest of the history. */
    fun newest(c: Context) = last.ifEmpty { read(c).firstOrNull()?.text.orEmpty() }

    private const val MOST = 300
    private fun file(c: Context) = File(c.noBackupFilesDir, "history.jsonl")

    @Synchronized
    fun read(c: Context): List<Said> = runCatching {
        file(c).readLines().mapNotNull { l -> runCatching { JSONObject(l).let { Said(it.getLong("t"), it.getString("x"), it.optString("y")) } }.getOrNull() }.asReversed()
    }.getOrDefault(emptyList())

    @Synchronized
    fun write(c: Context, all: List<Said>) {
        // what the user deletes is forgotten everywhere
        if (all.none { it.text == last || it.translation == last }) last = ""
        if (all.isEmpty()) { file(c).delete(); return }
        val new = File(file(c).path + ".new")
        new.writeText(all.take(MOST).asReversed().joinToString("") { JSONObject().put("t", it.time).put("x", it.text).apply { if (it.translation.isNotEmpty()) put("y", it.translation) }.toString() + "\n" })
        Files.move(new.toPath(), file(c).toPath(), StandardCopyOption.REPLACE_EXISTING)
    }

    @Synchronized
    fun add(c: Context, text: String, translation: String = "") { runCatching { write(c, listOf(Said(System.currentTimeMillis(), text, translation)) + read(c)) } }

    /** The reader has corrected it; a translation of the old text goes. */
    @Synchronized
    fun corrected(c: Context, old: String, new: String, translation: String = "") {
        val current = last == old
        runCatching {
            val all = read(c)
            val i = all.indexOfFirst { it.text == old }
            if (i >= 0) write(c, all.toMutableList().also { it[i] = it[i].copy(text = new, translation = translation) })
        }
        if (current) last = new
    }

    /** Keeps the translation beside the text, if that is there. */
    @Synchronized
    fun translated(c: Context, text: String, translation: String) {
        runCatching {
            val all = read(c)
            val i = all.indexOfFirst { it.text == text }
            if (i >= 0) write(c, all.toMutableList().also { it[i] = it[i].copy(translation = translation) })
        }
    }
}
