package ir.minevisamapp

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.os.PowerManager
import android.os.SystemClock
import android.view.View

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
        if (calm) return
        alpha = 0f; scaleX = 0.7f; scaleY = 0.7f
        animate().alpha(1f).scaleX(1f).scaleY(1f).setStartDelay(after).setDuration(400).setInterpolator(EASE)
        if (greets) postDelayed({ if (isShown && alpha > 0.9f) performer.play(Act.Wave) }, after + 600)
    }

    override fun onVisibilityAggregated(visible: Boolean) {
        super.onVisibilityAggregated(visible)
        if (visible && greets) performer.rest(true) else performer.stop()
    }

    override fun onDraw(c: Canvas) {
        val s = width / 44f
        c.scale(s, s)
        c.drawCircle(22f, 22f, 22f, fill)
        Line.mic(c, 22f, 22f, 1f, 1f, performer.pose)
    }
}
