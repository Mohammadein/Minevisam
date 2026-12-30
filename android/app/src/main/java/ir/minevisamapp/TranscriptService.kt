package ir.minevisamapp

import android.annotation.SuppressLint
import android.annotation.TargetApi
import android.app.Activity
import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.ClipData
import android.content.Context
import android.content.Intent
import android.content.pm.ServiceInfo
import android.media.AudioAttributes
import android.media.AudioFormat
import android.media.AudioPlaybackCaptureConfiguration
import android.media.AudioRecord
import android.media.projection.MediaProjection
import android.media.projection.MediaProjectionManager
import android.net.Uri
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.os.PowerManager
import android.util.Log

/** Keeps [Transcript] going while the user is in another app, with a notification to stop it. */
class TranscriptService : Service() {
    private var projection: MediaProjection? = null
    /** The screen may go off, the work goes on. */
    private val awake by lazy { getSystemService(PowerManager::class.java).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK, "minevisam:text").apply { setReferenceCounted(false) } }
    private var told = ""
    @SuppressLint("NotificationPermission") // the notice of a running service: where it is not allowed, the phone lists the app as active instead
    private val tell: () -> Unit = {
        val t = "${Transcript.busy} ${progress()}"
        if (t != told && (Transcript.state == Transcript.State.Files || Transcript.checking)) { told = t; getSystemService(NotificationManager::class.java).notify(1, notification(true)) }
    }

    private fun progress(): String {
        val all = Transcript.items
        fun n(i: Int) = String.format(Lang.locale, "%d", i)
        return if (all.size < 2) "" else tr("${n(all.count { it.done })} تا از ${n(all.size)} تا تموم شده", "${all.count { it.done }} of ${all.size} done")
    }

    override fun onBind(i: Intent?) = null

    override fun onStartCommand(i: Intent?, flags: Int, id: Int): Int {
        if (i?.action == STOP) { Transcript.stopAll(); return START_NOT_STICKY }
        val again = i?.action == CHECK
        val files = i?.clipData?.let { c -> (0 until c.itemCount).mapNotNull { c.getItemAt(it).uri } }.orEmpty()
        val file = again || files.isNotEmpty()
        if (Transcript.state == Transcript.State.Device) return START_NOT_STICKY
        val type = if (file) ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC else ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION
        if (Build.VERSION.SDK_INT >= 29) startForeground(1, notification(file), type) else startForeground(1, notification(true))
        Transcript.over = ::end
        Transcript.changed += tell
        awake.acquire(6 * 60 * 60_000L)
        val ok = runCatching { if (again) Transcript.check(this) else if (file) Transcript.files(this, files) else !Transcript.busy && Build.VERSION.SDK_INT >= 29 && i != null && listen(i) }
            .onFailure { Log.w("Minevisam", "transcript", it) }.getOrDefault(false)
        if (!ok && !Transcript.busy && !Transcript.checking) {
            if (!again && Transcript.message.isEmpty()) Transcript.failed(if (file) tr("این فایل باز نشد.", "This file did not open.") else tr("گوشی اجازه نداد صداش رو بگیرم. دوباره امتحان کن.", "The phone did not give its sound. Try again."))
            end()
        }
        return START_NOT_STICKY
    }

    @TargetApi(29)
    @Suppress("DEPRECATION")
    private fun listen(i: Intent): Boolean {
        val p = getSystemService(MediaProjectionManager::class.java).getMediaProjection(Activity.RESULT_OK, i.getParcelableExtra(CONSENT)!!)!!
        projection = p
        p.registerCallback(object : MediaProjection.Callback() { override fun onStop() = Transcript.stopAll() }, Handler(Looper.getMainLooper()))
        return Transcript.device(this) {
            // only sound: no picture of the screen is asked for
            val what = AudioPlaybackCaptureConfiguration.Builder(p)
            for (u in listOf(AudioAttributes.USAGE_MEDIA, AudioAttributes.USAGE_GAME, AudioAttributes.USAGE_UNKNOWN)) what.addMatchingUsage(u)
            @Suppress("MissingPermission") // the page asks before
            AudioRecord.Builder().setAudioPlaybackCaptureConfig(what.build()).setBufferSizeInBytes(Dictation.room)
                .setAudioFormat(AudioFormat.Builder().setSampleRate(Dictation.RATE).setChannelMask(AudioFormat.CHANNEL_IN_MONO).setEncoding(AudioFormat.ENCODING_PCM_16BIT).build()).build()
        }
    }

    private fun end() {
        projection?.stop()
        projection = null
        Transcript.changed -= tell
        awake.release()
        stopForeground(STOP_FOREGROUND_REMOVE)
        stopSelf()
    }

    /** Android's own limit for work on files, hours away. */
    override fun onTimeout(id: Int, type: Int) = Transcript.stopAll()

    private fun notification(file: Boolean): Notification {
        getSystemService(NotificationManager::class.java).createNotificationChannel(NotificationChannel("work", tr("صدا و فایل به متن", "Sound and files to text"), NotificationManager.IMPORTANCE_LOW))
        val open = PendingIntent.getActivity(this, 0, Intent(this, TranscriptActivity::class.java), PendingIntent.FLAG_IMMUTABLE)
        val stop = PendingIntent.getService(this, 1, Intent(this, TranscriptService::class.java).setAction(STOP), PendingIntent.FLAG_IMMUTABLE)
        return Notification.Builder(this, "work").setSmallIcon(R.drawable.ic_mic).setContentIntent(open).setOngoing(true).setOnlyAlertOnce(true)
            .setContentText(if (file) progress() else "")
            .setContentTitle(if (file && !Transcript.busy && Transcript.checking) tr("دارم دنبال کلمه‌های مشکوک می‌گردم", "Looking for doubtful words") else if (file) tr("دارم فایل‌ها رو می‌نویسم", "Writing down your files") else tr("دارم صدای گوشی رو می‌نویسم", "Writing down the phone's sound"))
            .addAction(Notification.Action.Builder(null, tr("بسه، تمومش کن", "Stop"), stop).build()).build()
    }

    companion object {
        private const val STOP = "stop"
        private const val CONSENT = "consent"
        private const val CHECK = "check"

        fun files(c: Context, f: List<Uri>) {
            val i = Intent(c, TranscriptService::class.java).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
            i.clipData = ClipData.newRawUri("", f[0]).apply { for (u in f.drop(1)) addItem(ClipData.Item(u)) }
            c.startForegroundService(i)
        }
        /** Looks for doubtful words in what is written down already. */
        fun check(c: Context) { c.startForegroundService(Intent(c, TranscriptService::class.java).setAction(CHECK)) }
        fun device(c: Context, consent: Intent) { c.startForegroundService(Intent(c, TranscriptService::class.java).putExtra(CONSENT, consent)) }
    }
}
