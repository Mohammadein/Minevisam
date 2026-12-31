package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.os.PowerManager
import android.os.SystemClock
import android.view.View
import android.view.animation.PathInterpolator

/**
 * Lets the microphone in [view] do something by itself, now and then: first after [first] ms, then after one of [gaps].
 * Nothing is drawn or computed in between.
 */
class Performer(private val view: View, private val first: Long, private val gaps: LongRange, private val may: () -> Boolean) {
    var pose = Act.STILL
        private set

    /** How many times since the last touch. */
    private var acts = 0
    private var act: Act? = null
    private var from = 0L
    /** All of them come once, in another order each time, before one comes again. */
    private val next = ArrayDeque<Act>()

    private fun turn(): Act {
        if (next.isEmpty()) next += Act.entries.shuffled().let { if (it.first() == act) it.reversed() else it }
        return next.removeFirst()
    }

    private val begin = Runnable {
        val power = view.context.getSystemService(PowerManager::class.java)
        if (power.isInteractive && !power.isPowerSaveMode && may()) play(turn()) else rest()
    }
    private val step: Runnable = object : Runnable {
        override fun run() {
            val a = act ?: return
            val t = (SystemClock.uptimeMillis() - from).toFloat() / a.time
            if (t >= 1) return rest()
            val p = a.pose(t)
            if (p != pose) { pose = p; view.invalidate() } // it also stands still in between
            view.postDelayed(this, 33) // 30 times a second is enough for this
        }
    }

    fun play(a: Act = turn()) {
        stop()
        acts++
        act = a
        next.remove(a)
        from = SystemClock.uptimeMillis()
        view.postOnAnimation(step)
    }

    /** Stands still. */
    fun stop() {
        view.removeCallbacks(begin)
        view.removeCallbacks(step)
        if (pose != Act.STILL) { pose = Act.STILL; view.invalidate() }
    }

    /** Stands still, and waits for the next time; [anew]: as if it had just come. */
    fun rest(anew: Boolean = false) {
        stop()
        if (anew) acts = 0
        if (!calm) view.postDelayed(begin, if (acts == 0) first else gaps.random() * if (acts < LIVELY) 1 else 4)
    }

    private companion object {
        /** After so many without a touch, about ten minutes, it moves less often: nobody is looking. */
        const val LIVELY = 20
    }
}

/** How the microphone comes: its dark disc fades in, and suddenly the microphone is there. [t] in seconds since it began. */
class Entrance(t: Float) {
    val over = t >= END
    val disc = 1 - (1 - (t / 0.32f).coerceIn(0f, 1f)).let { it * it }
    private val pop = ((t - 0.26f) / 0.46f).coerceIn(0f, 1f)
    val size = mix(0.35f, 1f, POP.getInterpolation(pop))
    val there = minOf(1f, pop / 0.3f)

    companion object {
        const val END = 0.75f
        /** It waves so many milliseconds after it began. */
        const val WAVE = 1300L
        private val POP = PathInterpolator(0.3f, 1.6f, 0.5f, 1f)

        /** Of what began at [from] of the clock; 0: it is long there. */
        fun since(from: Long) = Entrance(if (from == 0L) END else (SystemClock.uptimeMillis() - from) / 1000f)
    }
}

/** The microphone on the first page, on its dark disc as in the floating button. A tap: it does the next thing. */
@SuppressLint("ViewConstructor")
class Buddy(c: Context, private val settings: Settings) : View(c) {
    private val fill = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = c.getColor(R.color.pill) }
    private val performer = Performer(this, 12_000, 10_000L..20_000L) { isShown }
    private val greets get() = settings.greets && !calm

    init {
        importantForAccessibility = IMPORTANT_FOR_ACCESSIBILITY_NO // only for fun
        setOnClickListener { if (greets) performer.play() }
    }

    /** Comes [after] so many milliseconds, and waves. */
    fun arrive(after: Long) {
        if (!greets) return
        came = SystemClock.uptimeMillis() + after
        invalidate()
        postDelayed({ if (isShown && greets) performer.play(Act.Wave) }, after + Entrance.WAVE)
    }

    private var came = 0L

    override fun onVisibilityAggregated(visible: Boolean) {
        super.onVisibilityAggregated(visible)
        if (visible && greets) performer.rest(true) else performer.stop()
    }

    override fun onDraw(c: Canvas) {
        val s = width / 44f
        c.scale(s, s)
        val e = Entrance.since(came)
        if (e.over) came = 0 else postInvalidateOnAnimation()
        fill.alpha = (e.disc * 255).toInt()
        c.drawCircle(22f, 22f, 22f, fill)
        Line.mic(c, 22f, 22f, e.size, e.there, performer.pose)
    }
}
