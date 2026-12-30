package ir.minevisamapp

import android.content.Context
import android.media.AudioFormat
import android.media.MediaCodec
import android.media.MediaExtractor
import android.media.MediaFormat
import android.os.ParcelFileDescriptor
import java.io.File
import java.io.IOException
import java.nio.ByteBuffer
import java.nio.ByteOrder
import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.sin

/** The sound in audio and video files, through the phone's own decoders. */
object Sound {
    class Nothing : IOException("no sound")

    /** Gives the sound in pieces of a second, 16 kHz mono, and how far it is (0..1, or -1). */
    fun read(c: Context, f: ParcelFileDescriptor, stopped: () -> Boolean, give: (FloatArray, Float) -> Unit) {
        val x = MediaExtractor()
        var copy: File? = null
        try {
            try {
                x.setDataSource(f.fileDescriptor)
            } catch (e: IOException) {
                // some apps hand over a stream, in which one cannot jump: make it a file
                val t = File.createTempFile("sound", null, c.cacheDir)
                copy = t
                ParcelFileDescriptor.AutoCloseInputStream(f.dup()).use { i -> t.outputStream().use { i.copyTo(it) } }
                if (t.length() == 0L) throw e
                x.setDataSource(t.path)
            }
            val track = (0 until x.trackCount).firstOrNull { x.getTrackFormat(it).getString(MediaFormat.KEY_MIME).orEmpty().startsWith("audio/") } ?: throw Nothing()
            x.selectTrack(track)
            val format = x.getTrackFormat(track)
            val length = if (format.containsKey(MediaFormat.KEY_DURATION)) format.getLong(MediaFormat.KEY_DURATION) else 0L
            val codec = MediaCodec.createDecoderByType(format.getString(MediaFormat.KEY_MIME)!!)
            try {
                codec.configure(format, null, null, 0)
                codec.start()
                decode(x, codec, format, stopped) { s, at -> give(s, if (length > 0) (at.toFloat() / length).coerceIn(0f, 1f) else -1f) }
            } finally {
                codec.release()
            }
        } finally {
            x.release()
            copy?.delete()
        }
    }

    private fun decode(x: MediaExtractor, codec: MediaCodec, start: MediaFormat, stopped: () -> Boolean, give: (FloatArray, Long) -> Unit) {
        val info = MediaCodec.BufferInfo()
        var format = start
        var to: Resampler? = null
        val out = Pieces(Dictation.RATE)
        var fed = false
        while (!stopped()) {
            if (!fed) {
                val i = codec.dequeueInputBuffer(10_000)
                if (i >= 0) {
                    val n = x.readSampleData(codec.getInputBuffer(i)!!, 0)
                    if (n < 0) { codec.queueInputBuffer(i, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM); fed = true }
                    else { codec.queueInputBuffer(i, 0, n, x.sampleTime, 0); x.advance() }
                }
            }
            val o = codec.dequeueOutputBuffer(info, 10_000)
            if (o == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) { format = codec.outputFormat; to = null }
            if (o < 0) continue
            if (info.size > 0) {
                val r = to ?: Resampler(format.getInteger(MediaFormat.KEY_SAMPLE_RATE), Dictation.RATE).also { to = it }
                val b = codec.getOutputBuffer(o)!!
                b.position(info.offset).limit(info.offset + info.size)
                out.add(r.push(mono(b, format))) { give(it, info.presentationTimeUs) }
            }
            codec.releaseOutputBuffer(o, false)
            if (info.flags and MediaCodec.BUFFER_FLAG_END_OF_STREAM != 0) break
        }
        out.rest()?.let { give(it, info.presentationTimeUs) }
    }

    /** One channel, the mean of all. */
    private fun mono(b: ByteBuffer, f: MediaFormat): FloatArray {
        val n = f.getInteger(MediaFormat.KEY_CHANNEL_COUNT)
        val floats = f.containsKey(MediaFormat.KEY_PCM_ENCODING) && f.getInteger(MediaFormat.KEY_PCM_ENCODING) == AudioFormat.ENCODING_PCM_FLOAT
        b.order(ByteOrder.nativeOrder())
        if (floats) { val s = b.asFloatBuffer(); return FloatArray(s.remaining() / n) { i -> var v = 0f; for (k in 0 until n) v += s[i * n + k]; v / n } }
        val s = b.asShortBuffer()
        return FloatArray(s.remaining() / n) { i -> var v = 0f; for (k in 0 until n) v += s[i * n + k]; v / (n * 32768f) }
    }

    /** Collects sound into pieces of one size. */
    private class Pieces(size: Int) {
        private val b = FloatArray(size)
        private var n = 0
        fun add(x: FloatArray, full: (FloatArray) -> Unit) {
            var i = 0
            while (i < x.size) {
                val k = minOf(x.size - i, b.size - n)
                x.copyInto(b, n, i, i + k)
                i += k; n += k
                if (n == b.size) { full(b.copyOf()); n = 0 }
            }
        }
        fun rest() = if (n > 0) b.copyOf(n) else null
    }
}

/** Changes the number of samples in a second, for sound that comes in pieces. */
class Resampler(from: Int, to: Int) {
    private val up: Int
    private val down: Int
    private val taps: Int
    /** For each place between two samples, how much of its neighbours it takes. */
    private val table: Array<FloatArray>
    private var kept: FloatArray
    /** Where the next sample is, in [up]ths of a sample of [kept]. */
    private var at = 0L

    init {
        fun gcd(a: Int, b: Int): Int = if (b == 0) a else gcd(b, a % b)
        val g = gcd(from, to)
        up = to / g
        down = from / g
        val cut = minOf(1.0, to.toDouble() / from) * 0.94
        val half = (14 / cut).toInt() + 1
        taps = 2 * half
        table = Array(up) { p ->
            val w = DoubleArray(taps) { i ->
                val d = i - (half - 1) - p.toDouble() / up
                val x = PI * d * cut
                (if (d == 0.0) 1.0 else sin(x) / x) * (0.5 + 0.5 * cos(PI * d / half)).coerceAtLeast(0.0)
            }
            val sum = w.sum()
            FloatArray(taps) { (w[it] / sum).toFloat() }
        }
        kept = FloatArray(half - 1)
    }

    fun push(x: FloatArray): FloatArray {
        if (up == down) return x
        val a = kept + x
        val last = (a.size - taps).toLong() * up
        if (last < at) { kept = a; return FloatArray(0) }
        val out = FloatArray(((last - at) / down + 1).toInt()) {
            val i = (at / up).toInt()
            val w = table[(at % up).toInt()]
            at += down
            var s = 0f
            for (k in 0 until taps) s += a[i + k] * w[k]
            s
        }
        val used = minOf((at / up).toInt(), a.size)
        kept = a.copyOfRange(used, a.size)
        at -= used.toLong() * up
        return out
    }
}
