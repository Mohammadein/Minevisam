//! Interface for the Android app: class ir.minevisamapp.Engine.

use std::panic::{AssertUnwindSafe, catch_unwind};

use jni::JNIEnv;
use jni::objects::{JByteArray, JClass, JFloatArray, JString};
use jni::sys::{jboolean, jint, jlong, jstring};

use crate::{Dictation, Engine, Update, ffi::{doubts, json}, translate::Translator};

fn text(env: &mut JNIEnv, s: &JString) -> String {
    env.get_string(s).map(Into::into).unwrap_or_default()
}

fn fail(env: &mut JNIEnv, e: &str) {
    let _ = env.throw_new("java/lang/IllegalStateException", e);
}

fn give(env: &mut JNIEnv, u: std::thread::Result<Update>) -> jstring {
    match u {
        Ok(u) => env.new_string(json(&u)).map(|s| s.into_raw()).unwrap_or(std::ptr::null_mut()),
        Err(_) => {
            fail(env, "recognizer error");
            std::ptr::null_mut()
        }
    }
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_load(mut env: JNIEnv, _: JClass, asr: JString, vad: JString, threads: jint) -> jlong {
    let (asr, vad) = (text(&mut env, &asr), text(&mut env, &vad));
    match catch_unwind(|| Engine::load(&asr, &vad, threads.max(1) as usize)) {
        Ok(Ok(e)) => Box::into_raw(Box::new(e)) as jlong,
        Ok(Err(e)) => {
            fail(&mut env, &e);
            0
        }
        Err(_) => {
            fail(&mut env, "cannot load the model");
            0
        }
    }
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_free(_: JNIEnv, _: JClass, e: jlong) {
    if e != 0 {
        drop(unsafe { Box::from_raw(e as *mut Engine) });
    }
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_open(mut env: JNIEnv, _: JClass, e: jlong, lang: JString, low_cpu: jboolean, english: jboolean, words: JString, style: JString) -> jlong {
    let (lang, words, style) = (text(&mut env, &lang), text(&mut env, &words), text(&mut env, &style));
    // the Kotlin side closes the session before it frees the engine
    let e: &'static Engine = unsafe { &*(e as *const Engine) };
    match e.dictate(&lang, low_cpu != 0, english != 0, &words, &style) {
        Ok(d) => Box::into_raw(Box::new(d)) as jlong,
        Err(m) => {
            fail(&mut env, &m);
            0
        }
    }
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_push(mut env: JNIEnv, _: JClass, s: jlong, pcm: JFloatArray, n: jint) -> jstring {
    let d = unsafe { &mut *(s as *mut Dictation<'static>) };
    let mut x = vec![0f32; n.max(0) as usize];
    if env.get_float_array_region(&pcm, 0, &mut x).is_err() {
        return std::ptr::null_mut();
    }
    let u = catch_unwind(AssertUnwindSafe(|| d.push(&x)));
    give(&mut env, u)
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_finish(mut env: JNIEnv, _: JClass, s: jlong) -> jstring {
    let d = unsafe { &mut *(s as *mut Dictation<'static>) };
    let u = catch_unwind(AssertUnwindSafe(|| d.finish()));
    give(&mut env, u)
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_close(_: JNIEnv, _: JClass, s: jlong) {
    if s != 0 {
        drop(unsafe { Box::from_raw(s as *mut Dictation<'static>) });
    }
}

/// The same recording by two models: where they do not agree.
#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_doubts(mut env: JNIEnv, _: JClass, shown: JString, other: JString) -> jstring {
    let (shown, other) = (text(&mut env, &shown), text(&mut env, &other));
    match catch_unwind(|| doubts(&shown, &other)) {
        Ok(o) => env.new_string(o).map(|s| s.into_raw()).unwrap_or(std::ptr::null_mut()),
        Err(_) => {
            fail(&mut env, "comparison error");
            std::ptr::null_mut()
        }
    }
}

/// The English words the app knows by itself: lines "English <tab> spellings with commas".
#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_englishList(env: JNIEnv, _: JClass) -> jstring {
    env.new_string(crate::english::lines()).map(|s| s.into_raw()).unwrap_or(std::ptr::null_mut())
}

/// Keeps the calling thread (and the recognizer's threads it starts) on the fast cores; returns how many there are.
#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Engine_useFastCores(_: JNIEnv, _: JClass) -> jint {
    unsafe extern "C" {
        fn sched_setaffinity(pid: i32, size: usize, mask: *const u64) -> i32;
    }
    let caps: Vec<u32> = (0..64)
        .map_while(|i| std::fs::read_to_string(format!("/sys/devices/system/cpu/cpu{i}/cpu_capacity")).ok())
        .map(|s| s.trim().parse().unwrap_or(0))
        .collect();
    let max = caps.iter().copied().max().unwrap_or(0);
    if max == 0 {
        return 0;
    }
    let mut mask = 0u64;
    for (i, c) in caps.iter().enumerate() {
        if c * 10 >= max * 9 {
            mask |= 1 << i;
        }
    }
    let ok = unsafe { sched_setaffinity(0, 8, &mask) } == 0;
    if ok { mask.count_ones() as jint } else { 0 }
}

/// One direction of translation, from the contents of its three files.
#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Translation_load(mut env: JNIEnv, _: JClass, model: JByteArray, lexicon: JByteArray, pieces: JByteArray, to_persian: jboolean) -> jlong {
    let read = |a: &JByteArray| env.convert_byte_array(a).map_err(|e| e.to_string());
    let files = read(&model).and_then(|m| Ok((m, read(&lexicon)?, read(&pieces)?)));
    let t = files.and_then(|(m, l, p)| catch_unwind(|| Translator::read(&m, &l, &p, to_persian != 0)).unwrap_or_else(|_| Err("translation model".into())));
    match t {
        Ok(t) => Box::into_raw(Box::new(t)) as jlong,
        Err(e) => {
            fail(&mut env, &e);
            0
        }
    }
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Translation_translate(mut env: JNIEnv, _: JClass, t: jlong, s: JString, threads: jint) -> jstring {
    let s = text(&mut env, &s);
    let t = unsafe { &*(t as *const Translator) };
    match catch_unwind(AssertUnwindSafe(|| t.text(&s, threads.max(1) as usize))) {
        Ok(o) => env.new_string(o).map(|s| s.into_raw()).unwrap_or(std::ptr::null_mut()),
        Err(_) => {
            fail(&mut env, "translation error");
            std::ptr::null_mut()
        }
    }
}

#[unsafe(no_mangle)]
pub extern "system" fn Java_ir_minevisamapp_Translation_free(_: JNIEnv, _: JClass, t: jlong) {
    if t != 0 {
        drop(unsafe { Box::from_raw(t as *mut Translator) });
    }
}
