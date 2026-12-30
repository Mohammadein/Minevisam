package ir.minevisamapp

import android.content.Context
import android.os.Handler
import android.os.Looper
import android.util.Log
import kotlin.concurrent.thread

/** Between Persian and English, on the phone itself. Any thread. */
object Translation {
    @JvmStatic private external fun load(model: ByteArray, lexicon: ByteArray, pieces: ByteArray, toPersian: Boolean): Long
    @JvmStatic private external fun translate(t: Long, s: String, threads: Int): String
    @JvmStatic private external fun free(t: Long)

    private val main = Handler(Looper.getMainLooper())
    private var at = 0L
    private var toPersian = false
    /** Tests: they have no library. */
    internal var stand: ((String, Boolean) -> String)? = null

    /** Lines stay lines. The model (about 20 MB) is loaded when it is needed, and goes a minute after its last use. */
    @Synchronized
    fun of(c: Context, s: String, toPersian: Boolean): String {
        stand?.let { return it(s, toPersian) }
        main.removeCallbacks(rest)
        try {
            if (at == 0L || this.toPersian != toPersian) {
                release()
                System.loadLibrary("minevisam_core")
                val pair = if (toPersian) "enfa" else "faen"
                fun read(kind: String) = c.assets.open("$pair.$kind").use { i ->
                    val b = ByteArray(i.available())
                    var n = 0
                    while (n < b.size) n += i.read(b, n, b.size - n).also { check(it > 0) { "$pair.$kind" } }
                    b
                }
                at = load(read("model"), read("lex"), read("spm"), toPersian)
                this.toPersian = toPersian
            }
            return translate(at, s, (Runtime.getRuntime().availableProcessors() / 2).coerceIn(1, 4))
        } finally {
            main.postDelayed(rest, 60_000)
        }
    }

    private val rest = Runnable { thread { release() } }

    @Synchronized
    private fun release() {
        if (at != 0L) free(at)
        at = 0
    }
}

/** One text and its translation, which comes paragraph by paragraph. Main thread. [before]: a translation made earlier. */
class Translated(val text: String, before: String = "") {
    val from = Papers.paragraphs(text)
    var to = if (before.isEmpty()) emptyList() else before.split('\n')
        private set
    var working = false
        private set
    var failed = false
        private set
    val done get() = to.isNotEmpty() && !working && !failed
    val translation get() = to.joinToString("\n")
    /** The other language is Persian. */
    val toPersian = !Papers.isPersian(text)
    @Volatile private var stop = false

    fun start(c: Context, changed: () -> Unit) {
        if (working || done) return
        val app = c.applicationContext
        working = true; failed = false; stop = false
        val begun = to.size
        changed()
        thread(name = "translation") {
            var error: Throwable? = null
            try {
                for (p in from.drop(begun)) {
                    if (stop) break
                    val t = Translation.of(app, p, toPersian)
                    main.post { if (!stop) { to = to + t; changed() } }
                }
            } catch (e: Throwable) {
                Log.w("Minevisam", "translation", e)
                error = e
            }
            main.post {
                if (stop) return@post
                working = false
                failed = error != null
                if (!failed && Settings(app).history) thread { History.translated(app, text, translation) }
                changed()
            }
        }
    }

    /** Nobody looks at it any more. */
    fun cancel() { stop = true; if (working) { working = false; to = emptyList() } }

    private companion object { val main = Handler(Looper.getMainLooper()) }
}
