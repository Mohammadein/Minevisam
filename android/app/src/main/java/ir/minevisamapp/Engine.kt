package ir.minevisamapp

import android.app.ActivityManager
import android.content.Context
import java.io.File
import org.json.JSONObject

/** New final text, and text that may still change. */
class Update(json: String) {
    private val o = JSONObject(json)
    /** Letters to take off the end of the final text, before [commit] is added. */
    val back: Int = o.getInt("b")
    val commit: String = o.getString("c")
    val partial: String = o.getString("p")
    val changed: Boolean = o.getBoolean("changed")
}

/** What the recognizer has to know: taken from the settings when a recording begins. */
data class Speech(val model: String, val language: String, val saving: Boolean, val english: Boolean, val words: String, val style: String)

/** The recognizer (libminevisam_core.so). Several recordings can use the one loaded model at the same time. Worker threads. */
object Engine {
    @JvmStatic private external fun load(asr: String, vad: String, threads: Int): Long
    @JvmStatic private external fun free(engine: Long)
    @JvmStatic private external fun open(engine: Long, lang: String, lowCpu: Boolean, english: Boolean, words: String, style: String): Long
    @JvmStatic external fun push(session: Long, pcm: FloatArray, n: Int): String
    @JvmStatic external fun finish(session: Long): String
    @JvmStatic private external fun close(session: Long)
    @JvmStatic private external fun useFastCores(): Int
    @JvmStatic private external fun doubts(shown: String, other: String): String

    @JvmStatic private external fun englishList(): String

    /** Freed once nothing uses it. */
    private class Model(val at: Long) { var open = 0; var left = false }
    /** By their names: files in Persian use another one than speaking does. */
    private val models = HashMap<String, Model>()
    private val sessions = HashMap<Long, Model>()

    /** Phones without the "dotprod" instructions are several times slower: spend less on them. */
    val slow by lazy { runCatching { !File("/proc/cpuinfo").readText().contains("asimddp") }.getOrDefault(false) }

    private val core by lazy { System.loadLibrary("minevisam_core") }

    @Synchronized
    fun session(c: Context, s: Speech): Long {
        core
        val cores = useFastCores()
        val m = models[s.model] ?: run {
            if (small(c)) release()
            Model(load(file(c, "${s.model}.tzf"), file(c, "silero_vad.onnx"), cores.coerceIn(1, 4))).also { models[s.model] = it }
        }
        return open(m.at, s.language, s.saving, s.english, s.words, s.style).also { sessions[it] = m; m.open++ }
    }

    @Synchronized
    fun end(session: Long) {
        close(session)
        val m = sessions.remove(session) ?: return
        if (--m.open == 0 && m.left) free(m.at)
    }

    /** Gives the memory back, as soon as the last recording is over. */
    @Synchronized
    fun release() {
        for (m in models.values) if (m.open == 0) free(m.at) else m.left = true
        models.clear()
    }

    /** Too little memory for two models. */
    fun small(c: Context) = c.getSystemService(ActivityManager::class.java).isLowRamDevice

    /** The English words it knows by itself, see [Words.Known]. */
    val english by lazy { core; Words.known(englishList()) }

    /** The places of [shown] where [other], the same recording by the other model, has something else. */
    fun compare(shown: String, other: String): List<Doubt> {
        core
        return Doubt.read(doubts(shown, other))
    }

    /** The model as a file: unpacked from the app the first time, and again after an update of the app. */
    private fun file(c: Context, name: String): String {
        val stamp = c.packageManager.getPackageInfo(c.packageName, 0).lastUpdateTime
        val dir = File(c.noBackupFilesDir, "models-$stamp")
        val f = File(dir, name)
        if (!f.exists()) {
            c.noBackupFilesDir.listFiles { d -> d.name.startsWith("models-") && d != dir }?.forEach { it.deleteRecursively() }
            dir.mkdirs()
            val part = File(dir, "$name.part")
            c.assets.open(name).use { i -> part.outputStream().use { i.copyTo(it, 1 shl 18) } }
            check(part.renameTo(f)) { "cannot unpack $name" }
        }
        return f.path
    }
}
