package ir.minevisamapp

import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.sin

/** How the microphone stands at one moment. Lengths are in the microphone's own units, 28 high; the plain one stands still. */
data class Pose(
    /** Where the eyes look, from the middle. */
    val lookX: Float = 0f, val lookY: Float = 0f,
    /** How open each eye is: 1 is normal, a bit more is surprised. */
    val left: Float = 1f, val right: Float = 1f,
    /** The eyes smile, as two arcs. */
    val glad: Float = 0f,
    /** The size of the smile; then how far it opens to a grin, how round it is for a yawn, and how crooked. */
    val smile: Float = 1f, val grin: Float = 0f, val mouth: Float = 0f, val smirk: Float = 0f,
    /** The arms, the cradle's own ends: 0 is down, 1 is up; then how far the hands are from there. */
    val leftArm: Float = 0f, val rightArm: Float = 0f,
    val leftX: Float = 0f, val rightX: Float = 0f, val handsY: Float = 0f,
    val rise: Float = 0f,
    /** Around the foot, in degrees. */
    val lean: Float = 0f,
    val tall: Float = 1f,
)

/** What the microphone does by itself while nobody touches the button; [pose] is asked for the way through it, 0..1. */
enum class Act(val time: Long, val pose: (Float) -> Pose) {
    /** Looks to one side, to the other, and blinks. */
    Look(2200, { t ->
        val x = -1.9f * during(t, 0.06f, 0.4f, 0.07f) + 1.9f * during(t, 0.4f, 0.76f, 0.07f)
        val o = blink(t, 0.07f) * blink(t, 0.4f) * blink(t, 0.85f)
        Pose(lookX = x, lookY = -0.5f * abs(x) / 1.9f, left = o, right = o, smile = 1 - 0.35f * abs(x) / 1.9f)
    }),
    /** Waves one hand; the eyes go to the hand and then to the reader. */
    Wave(2000, { t ->
        val up = during(t, 0f, 1f, 0.18f)
        val swing = up * wave(t, 0.16f, 0.84f, 3) * smooth((t - 0.12f) / 0.1f)
        val look = up * (1 - smooth((t - 0.45f) / 0.12f))
        val o = blink(t, 0.66f)
        Pose(1.5f * look, -1.3f * look, o, o, smile = 1 + 0.25f * up, grin = 0.75f * during(t, 0.1f, 0.9f, 0.12f), rightArm = up, rightX = 2.6f * swing, handsY = 0.5f * abs(swing), lean = 3f * up)
    }),
    /** Waves both, glad to see somebody. */
    WaveBoth(2000, { t ->
        val up = during(t, 0f, 1f, 0.15f)
        val swing = up * wave(t, 0.14f, 0.86f, 4) * smooth((t - 0.1f) / 0.1f)
        Pose(glad = during(t, 0.1f, 0.9f, 0.08f), smile = 1 + 0.4f * up, grin = during(t, 0.08f, 0.92f, 0.1f), leftArm = up, rightArm = up, leftX = -2.4f * swing, rightX = 2.4f * swing, handsY = 0.5f * abs(swing), rise = 1.2f * up * abs(swing))
    }),
    /** Stretches, with a yawn. */
    Yawn(2800, { t ->
        val s = during(t, 0.08f, 0.8f, 0.24f)
        val o = (1 - 0.88f * during(t, 0.12f, 0.74f, 0.14f)) * blink(t, 0.86f)
        Pose(left = o, right = o, mouth = during(t, 0.16f, 0.7f, 0.16f), leftArm = s, rightArm = s, leftX = 2.6f * s, rightX = -2.6f * s, handsY = -4.2f * s, tall = 1 + 0.1f * s, lean = 4f * s * wave(t, 0.3f, 0.7f, 1))
    }),
    /** Two small hops. */
    Hop(1500, { t ->
        fun hop(a: Float) = ((t - a) / 0.26f).let { if (it in 0f..1f) 4 * it * (1 - it) else 0f }
        val h = maxOf(hop(0.16f), hop(0.52f))
        val low = maxOf(during(t, 0.02f, 0.18f, 0.08f), during(t, 0.4f, 0.54f, 0.06f), during(t, 0.77f, 0.95f, 0.08f))
        Pose(lookY = -1f * h, left = 1 + 0.2f * h, right = 1 + 0.2f * h, smile = 1 + 0.2f * h, grin = h, leftArm = 0.75f * h, rightArm = 0.75f * h, rise = 4f * h, tall = 1 + 0.05f * h - 0.13f * low)
    }),
    /** Sways from side to side, one hand up and then the other. */
    Dance(2600, { t ->
        val on = during(t, 0f, 1f, 0.12f)
        val s = on * wave(t, 0.04f, 0.96f, 3)
        Pose(lookX = 1f * s, glad = during(t, 0.08f, 0.92f, 0.06f), smile = 1 + 0.3f * during(t, 0.08f, 0.92f, 0.1f), grin = 0.7f * abs(s), leftArm = smooth(-s), rightArm = smooth(s), lean = 10f * s, rise = 0.9f * abs(s))
    }),
    /** Leans over and winks. */
    Wink(1500, { t ->
        val on = during(t, 0.04f, 0.94f, 0.18f)
        Pose(lookX = 0.7f * on, right = 1 - 0.88f * during(t, 0.36f, 0.66f, 0.07f), left = 1 + 0.12f * on, smile = 1 + 0.15f * on, smirk = on, rightArm = 0.55f * on, lean = 9f * on)
    }),
    /** Nods off, and wakes with a start. */
    Doze(3200, { t ->
        val sleepy = smooth(t / 0.4f) * (1 - smooth((t - 0.66f) / 0.03f))
        val awake = during(t, 0.67f, 0.94f, 0.06f)
        val o = (1 - 0.88f * sleepy + 0.3f * awake) * blink(t, 0.9f)
        Pose(lookX = 1.9f * during(t, 0.76f, 0.88f, 0.03f), lookY = 1.6f * sleepy, left = o, right = o, smile = 1 - 0.75f * sleepy, mouth = 0.6f * during(t, 0.67f, 0.84f, 0.04f), leftArm = 0.35f * awake, rightArm = 0.35f * awake, lean = -11f * sleepy, tall = 1 - 0.05f * sleepy, rise = 2f * during(t, 0.66f, 0.76f, 0.05f))
    });

    companion object {
        val STILL = Pose()
    }
}

internal fun smooth(t: Float) = t.coerceIn(0f, 1f).let { it * it * (3 - 2 * it) }

/** 1 between [a] and [b], and on the way there and back for [ramp] inside them. */
private fun during(t: Float, a: Float, b: Float, ramp: Float) = smooth((t - a) / ramp) * smooth((b - t) / ramp)

/** So many whole swings from [a] to [b]. */
private fun wave(t: Float, a: Float, b: Float, times: Int) = if (t <= a || t >= b) 0f else sin((t - a) / (b - a) * times * 2 * PI).toFloat()

/** Shut for a moment around [at]. */
private fun blink(t: Float, at: Float) = 1 - 0.88f * (1 - (abs(t - at) / 0.045f).coerceAtMost(1f))
