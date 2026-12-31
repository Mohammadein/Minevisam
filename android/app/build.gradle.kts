import java.util.Properties

plugins { id("com.android.application") }

val signing = Properties().apply { rootProject.file("signing/signing.properties").takeIf { it.exists() }?.inputStream()?.use { load(it) } }

/** The name inside the app, the same in both apps. The phone itself shows it in Latin letters. */
val appName = rootProject.file("../app-name.txt").readText().trim()

android {
    namespace = "ir.minevisamapp"
    compileSdk { version = release(36) { minorApiLevel = 1 } }
    buildToolsVersion = "36.1.0"
    defaultConfig {
        applicationId = "ir.minevisamapp"
        minSdk = 26
        targetSdk = 36
        versionCode = 20
        versionName = "3.3.0"
        resValue("string", "app_name", "Minevisam")
        resValue("string", "title", appName)
        resValue("string", "keyboard_name", "Minevisam (voice keyboard)")
        ndk { abiFilters += "arm64-v8a" }
    }
    signingConfigs {
        if (!signing.isEmpty) create("release") {
            storeFile = rootProject.file("signing/benevis.jks")
            storePassword = signing.getProperty("password")
            keyAlias = "benevis"
            keyPassword = signing.getProperty("password")
        }
    }
    buildFeatures { resValues = true }
    buildTypes {
        release {
            isMinifyEnabled = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"), "keep.pro")
            signingConfig = signingConfigs.findByName("release")
        }
    }
    testOptions.unitTests {
        isIncludeAndroidResources = true
        // pictures of the screens: gradle testDebugUnitTest -Pscreens=<folder>
        all { t -> (project.findProperty("screens") as String?)?.let { t.systemProperty("screens", it) } }
    }
    // the engine library and the models are copied in by build-android.sh
    lint { disable += "ExpiredTargetSdkVersion" }
}

dependencies {
    testImplementation("junit:junit:4.13.2")
    testImplementation("org.robolectric:robolectric:4.16")
}
