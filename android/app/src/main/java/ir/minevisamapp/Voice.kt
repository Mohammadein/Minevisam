package ir.minevisamapp

import android.os.SystemClock
import kotlin.math.log10

/** How loud the voice was in the last seconds, for the line that shows it. Filled by the audio thread. */
class Voice {
    private val times = LongArray(SIZE)
    private val levels = FloatArray(SIZE)
    private var n = 0
    private var smooth = 0f
    private var peak = QUIET_PEAK

    /** When recording ended, 0 while it goes on. */
    @Volatile var stopped = 0L
        private set

    @Synchronized fun start() {
        n = 0
        smooth = 0f
        peak = QUIET_PEAK + 8
        stopped = 0
    }

    @Synchronized fun stop() {
        if (stopped != 0L) return
        stopped = SystemClock.uptimeMillis()
        while (n > 0 && times[(n - 1) % SIZE] >= stopped) n--
        add(stopped + 80, 0f)
    }

    /** The newest sound, 16 kHz. */
    @Synchronized fun hear(x: FloatArray) {
        if (stopped != 0L) return
        val now = SystemClock.uptimeMillis()
        var from = 0
        while (from < x.size) {
            val to = minOf(from + PART, x.size)
            var sum = 0.0
            for (i in from until to) sum += x[i] * x[i]
            val db = (10 * log10(sum / (to - from) + 1e-9)).toFloat()
            // the loudest of the last seconds fills the height, so nobody has to shout
            peak = maxOf(db, peak - 0.05f, QUIET_PEAK)
            val v = ((db - peak + RANGE) / RANGE).coerceIn(0f, 1f)
            smooth += (v - smooth) * if (v > smooth) 0.39f else 0.19f
            add(now + from / 16, smooth)
            from = to
        }
    }

    private fun add(t: Long, v: Float) {
        times[n % SIZE] = t
        levels[n % SIZE] = v
        n++
    }

    /** 0..1 */
    @Synchronized fun at(t: Long): Float {
        var i = n - 1
        if (i < 0) return 0f
        if (t >= times[i % SIZE]) return levels[i % SIZE]
        while (i > 0 && i > n - SIZE + 1) {
            val b = i % SIZE
            val a = (i - 1) % SIZE
            if (t >= times[a]) {
                val gap = times[b] - times[a]
                return if (gap <= 0) levels[b] else levels[a] + (levels[b] - levels[a]) * (t - times[a]) / gap
            }
            i--
        }
        return 0f
    }

    private companion object {
        const val SIZE = 64
        /** 25 ms */
        const val PART = 400
        const val QUIET_PEAK = -42f
        const val RANGE = 26f
    }
}
