package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.media.AudioFormat
import android.media.AudioRecord
import android.media.MediaRecorder
import android.os.Process
import java.util.concurrent.LinkedBlockingQueue
import kotlin.concurrent.thread

/** One recording. All callbacks come on background threads. [source]: what to listen to, 16 kHz mono of 16 bits. */
class Dictation(private val c: Context, private val listener: Listener, private val style: String = Settings(c).style, private val source: () -> AudioRecord = ::microphone) {
    interface Listener {
        fun text(final: String, partial: String)
        fun sound(x: FloatArray)
        fun done(final: String, error: Throwable?)
    }

    private val queue = LinkedBlockingQueue<FloatArray>()
    private val end = FloatArray(0)
    @Volatile private var stop = false

    /** Throws if the source cannot be used. */
    fun start() {
        val mic = source()
        check(mic.state == AudioRecord.STATE_INITIALIZED) { mic.release(); "microphone" }
        mic.startRecording()
        if (mic.recordingState != AudioRecord.RECORDSTATE_RECORDING) { mic.release(); error("microphone") }
        thread(name = "mic") { record(mic) }
        thread(name = "recognizer") { recognize() }
    }

    fun stop() { stop = true }

    private fun record(mic: AudioRecord) {
        Process.setThreadPriority(Process.THREAD_PRIORITY_URGENT_AUDIO)
        val b = ShortArray(RATE / 10)
        try {
            while (!stop) {
                val n = mic.read(b, 0, b.size)
                if (n <= 0) break
                val x = FloatArray(n) { b[it] / 32768f }
                listener.sound(x)
                queue.put(x)
            }
        } finally {
            queue.put(end)
            runCatching { mic.stop() }
            mic.release()
        }
    }

    private fun recognize() {
        Process.setThreadPriority(Process.THREAD_PRIORITY_DISPLAY)
        val final = StringBuilder()
        var error: Throwable? = null
        var s = 0L
        fun give(json: String) {
            val u = Update(json)
            if (!u.changed) return
            final.setLength(final.length - u.back)
            final.append(u.commit)
            listener.text(final.toString(), u.partial)
        }
        try {
            s = Engine.session(c, Settings(c).speech(style))
            var over = false
            while (!over) {
                var x = queue.take()
                // behind (the model was loading, or a slow moment): take up to a second at once
                while (x !== end && x.size < RATE) {
                    val more = queue.peek() ?: break
                    if (more === end) break
                    x += queue.take()
                }
                if (x === end) over = true else give(Engine.push(s, x, x.size))
            }
            give(Engine.finish(s))
        } catch (e: Throwable) {
            error = e
            stop = true
        } finally {
            if (s != 0L) Engine.end(s)
        }
        listener.done(final.toString(), error)
    }

    companion object {
        const val RATE = 16000
        val room = maxOf(AudioRecord.getMinBufferSize(RATE, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT), RATE * 2)

        @SuppressLint("MissingPermission") // the pages ask before
        fun microphone() = AudioRecord(MediaRecorder.AudioSource.VOICE_RECOGNITION, RATE, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, room)
    }
}
