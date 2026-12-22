#pragma once

#include <cstddef>
#include <cstdint>

#ifndef JNICALL
#define JNICALL __stdcall
#endif

namespace matrix_native::jni {

using jboolean = std::uint8_t;
using jbyte = std::int8_t;
using jchar = std::uint16_t;
using jshort = std::int16_t;
using jint = std::int32_t;
using jlong = std::int64_t;
using jfloat = float;
using jdouble = double;
using jsize = jint;

using jobject = void*;
using jclass = jobject;
using jstring = jobject;
using jarray = jobject;
using jobjectArray = jarray;
using jbyteArray = jarray;
using jthrowable = jobject;
using jthread = jobject;
using jfieldID = void*;
using jmethodID = void*;

union jvalue {
    jboolean z;
    jbyte b;
    jchar c;
    jshort s;
    jint i;
    jlong j;
    jfloat f;
    jdouble d;
    jobject l;
};

struct JNINativeInterface;
struct JNIInvokeInterface;

struct JNIEnv {
    const JNINativeInterface* functions;
};

struct JavaVM {
    const JNIInvokeInterface* functions;
};

inline constexpr jint kVersion1_8 = 0x00010008;
inline constexpr jint kOk = 0;
inline constexpr jint kErr = -1;
inline constexpr jboolean kFalse = 0;
inline constexpr jboolean kTrue = 1;
inline constexpr jint kCommit = 1;
inline constexpr jint kAbort = 2;

struct NativeMethod {
    const char* name;
    const char* signature;
    void* fnPtr;
};
using JNINativeMethod = NativeMethod;

template <typename Fn> Fn JniSlot(JNIEnv* env, std::size_t index) noexcept {
    const auto* table = reinterpret_cast<const void* const*>(env->functions);
    return reinterpret_cast<Fn>(const_cast<void*>(table[index]));
}

template <typename Fn> Fn VmSlot(JavaVM* vm, std::size_t index) noexcept {
    const auto* table = reinterpret_cast<const void* const*>(vm->functions);
    return reinterpret_cast<Fn>(const_cast<void*>(table[index]));
}

inline constexpr std::size_t kDefineClass = 5;
inline constexpr std::size_t kFindClass = 6;
inline constexpr std::size_t kFromReflectedMethod = 7;
inline constexpr std::size_t kFromReflectedField = 8;
inline constexpr std::size_t kExceptionOccurred = 15;
inline constexpr std::size_t kExceptionDescribe = 16;
inline constexpr std::size_t kExceptionClear = 17;
inline constexpr std::size_t kPushLocalFrame = 19;
inline constexpr std::size_t kPopLocalFrame = 20;
inline constexpr std::size_t kNewGlobalRef = 21;
inline constexpr std::size_t kDeleteGlobalRef = 22;
inline constexpr std::size_t kDeleteLocalRef = 23;
inline constexpr std::size_t kIsSameObject = 24;
inline constexpr std::size_t kAllocObject = 27;
inline constexpr std::size_t kNewObjectA = 30;
inline constexpr std::size_t kGetObjectClass = 31;
inline constexpr std::size_t kIsInstanceOf = 32;
inline constexpr std::size_t kGetMethodID = 33;
inline constexpr std::size_t kCallObjectMethodA = 36;
inline constexpr std::size_t kCallBooleanMethodA = 39;
inline constexpr std::size_t kCallIntMethodA = 51;
inline constexpr std::size_t kCallVoidMethodA = 63;
inline constexpr std::size_t kCallLongMethodA = 54;
inline constexpr std::size_t kGetFieldID = 94;
inline constexpr std::size_t kGetObjectField = 95;
inline constexpr std::size_t kGetShortField = 99;
inline constexpr std::size_t kGetIntField = 100;
inline constexpr std::size_t kSetObjectField = 104;
inline constexpr std::size_t kSetShortField = 108;
inline constexpr std::size_t kSetIntField = 109;
inline constexpr std::size_t kGetStaticMethodID = 113;
inline constexpr std::size_t kCallStaticObjectMethodA = 116;
inline constexpr std::size_t kCallStaticBooleanMethodA = 119;
inline constexpr std::size_t kCallStaticIntMethodA = 131;
inline constexpr std::size_t kCallStaticLongMethodA = 134;
inline constexpr std::size_t kCallStaticVoidMethodA = 143;
inline constexpr std::size_t kGetStaticFieldID = 144;
inline constexpr std::size_t kGetStaticObjectField = 145;
inline constexpr std::size_t kNewString = 163;
inline constexpr std::size_t kGetStringLength = 164;
inline constexpr std::size_t kGetStringChars = 165;
inline constexpr std::size_t kReleaseStringChars = 166;
inline constexpr std::size_t kNewStringUTF = 167;
inline constexpr std::size_t kGetStringUTFChars = 169;
inline constexpr std::size_t kReleaseStringUTFChars = 170;
inline constexpr std::size_t kGetArrayLength = 171;
inline constexpr std::size_t kNewObjectArray = 172;
inline constexpr std::size_t kGetObjectArrayElement = 173;
inline constexpr std::size_t kSetObjectArrayElement = 174;
inline constexpr std::size_t kNewByteArray = 176;
inline constexpr std::size_t kGetByteArrayElements = 184;
inline constexpr std::size_t kReleaseByteArrayElements = 192;
inline constexpr std::size_t kGetByteArrayRegion = 200;
inline constexpr std::size_t kSetByteArrayRegion = 208;
inline constexpr std::size_t kRegisterNatives = 215;
inline constexpr std::size_t kGetJavaVM = 219;
inline constexpr std::size_t kExceptionCheck = 228;

inline jclass DefineClass(JNIEnv* env, const char* name, jobject loader, const jbyte* buf, jsize len) {
    using Fn = jclass (*)(JNIEnv*, const char*, jobject, const jbyte*, jsize);
    return JniSlot<Fn>(env, kDefineClass)(env, name, loader, buf, len);
}
inline jclass FindClass(JNIEnv* env, const char* name) {
    using Fn = jclass (*)(JNIEnv*, const char*);
    return JniSlot<Fn>(env, kFindClass)(env, name);
}
inline jmethodID FromReflectedMethod(JNIEnv* env, jobject method) {
    using Fn = jmethodID (*)(JNIEnv*, jobject);
    return JniSlot<Fn>(env, kFromReflectedMethod)(env, method);
}
inline jfieldID FromReflectedField(JNIEnv* env, jobject field) {
    using Fn = jfieldID (*)(JNIEnv*, jobject);
    return JniSlot<Fn>(env, kFromReflectedField)(env, field);
}
inline jthrowable ExceptionOccurred(JNIEnv* env) {
    using Fn = jthrowable (*)(JNIEnv*);
    return JniSlot<Fn>(env, kExceptionOccurred)(env);
}
inline void ExceptionDescribe(JNIEnv* env) {
    using Fn = void (*)(JNIEnv*);
    JniSlot<Fn>(env, kExceptionDescribe)(env);
}
inline void ExceptionClear(JNIEnv* env) {
    using Fn = void (*)(JNIEnv*);
    JniSlot<Fn>(env, kExceptionClear)(env);
}
inline jboolean ExceptionCheck(JNIEnv* env) {
    using Fn = jboolean (*)(JNIEnv*);
    return JniSlot<Fn>(env, kExceptionCheck)(env);
}
inline jint PushLocalFrame(JNIEnv* env, jint capacity) {
    using Fn = jint (*)(JNIEnv*, jint);
    return JniSlot<Fn>(env, kPushLocalFrame)(env, capacity);
}
inline jobject PopLocalFrame(JNIEnv* env, jobject result) {
    using Fn = jobject (*)(JNIEnv*, jobject);
    return JniSlot<Fn>(env, kPopLocalFrame)(env, result);
}
inline jobject NewGlobalRef(JNIEnv* env, jobject obj) {
    using Fn = jobject (*)(JNIEnv*, jobject);
    return JniSlot<Fn>(env, kNewGlobalRef)(env, obj);
}
inline void DeleteGlobalRef(JNIEnv* env, jobject ref) {
    using Fn = void (*)(JNIEnv*, jobject);
    JniSlot<Fn>(env, kDeleteGlobalRef)(env, ref);
}
inline void DeleteLocalRef(JNIEnv* env, jobject ref) {
    using Fn = void (*)(JNIEnv*, jobject);
    JniSlot<Fn>(env, kDeleteLocalRef)(env, ref);
}
inline jboolean IsSameObject(JNIEnv* env, jobject a, jobject b) {
    using Fn = jboolean (*)(JNIEnv*, jobject, jobject);
    return JniSlot<Fn>(env, kIsSameObject)(env, a, b);
}
inline jobject AllocObject(JNIEnv* env, jclass cls) {
    using Fn = jobject (*)(JNIEnv*, jclass);
    return JniSlot<Fn>(env, kAllocObject)(env, cls);
}
inline jobject NewObjectA(JNIEnv* env, jclass cls, jmethodID method, const jvalue* args) {
    using Fn = jobject (*)(JNIEnv*, jclass, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kNewObjectA)(env, cls, method, args);
}
inline jclass GetObjectClass(JNIEnv* env, jobject obj) {
    using Fn = jclass (*)(JNIEnv*, jobject);
    return JniSlot<Fn>(env, kGetObjectClass)(env, obj);
}
inline jboolean IsInstanceOf(JNIEnv* env, jobject obj, jclass cls) {
    using Fn = jboolean (*)(JNIEnv*, jobject, jclass);
    return JniSlot<Fn>(env, kIsInstanceOf)(env, obj, cls);
}
inline jmethodID GetMethodID(JNIEnv* env, jclass cls, const char* name, const char* sig) {
    using Fn = jmethodID (*)(JNIEnv*, jclass, const char*, const char*);
    return JniSlot<Fn>(env, kGetMethodID)(env, cls, name, sig);
}
inline jobject CallObjectMethodA(JNIEnv* env, jobject obj, jmethodID method, const jvalue* args) {
    using Fn = jobject (*)(JNIEnv*, jobject, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallObjectMethodA)(env, obj, method, args);
}
inline jboolean CallBooleanMethodA(JNIEnv* env, jobject obj, jmethodID method, const jvalue* args) {
    using Fn = jboolean (*)(JNIEnv*, jobject, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallBooleanMethodA)(env, obj, method, args);
}
inline jint CallIntMethodA(JNIEnv* env, jobject obj, jmethodID method, const jvalue* args) {
    using Fn = jint (*)(JNIEnv*, jobject, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallIntMethodA)(env, obj, method, args);
}
inline jlong CallLongMethodA(JNIEnv* env, jobject obj, jmethodID method, const jvalue* args) {
    using Fn = jlong (*)(JNIEnv*, jobject, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallLongMethodA)(env, obj, method, args);
}
inline void CallVoidMethodA(JNIEnv* env, jobject obj, jmethodID method, const jvalue* args) {
    using Fn = void (*)(JNIEnv*, jobject, jmethodID, const jvalue*);
    JniSlot<Fn>(env, kCallVoidMethodA)(env, obj, method, args);
}
inline jfieldID GetFieldID(JNIEnv* env, jclass cls, const char* name, const char* sig) {
    using Fn = jfieldID (*)(JNIEnv*, jclass, const char*, const char*);
    return JniSlot<Fn>(env, kGetFieldID)(env, cls, name, sig);
}
inline jobject GetObjectField(JNIEnv* env, jobject obj, jfieldID field) {
    using Fn = jobject (*)(JNIEnv*, jobject, jfieldID);
    return JniSlot<Fn>(env, kGetObjectField)(env, obj, field);
}
inline jint GetIntField(JNIEnv* env, jobject obj, jfieldID field) {
    using Fn = jint (*)(JNIEnv*, jobject, jfieldID);
    return JniSlot<Fn>(env, kGetIntField)(env, obj, field);
}
inline jshort GetShortField(JNIEnv* env, jobject obj, jfieldID field) {
    using Fn = jshort (*)(JNIEnv*, jobject, jfieldID);
    return JniSlot<Fn>(env, kGetShortField)(env, obj, field);
}
inline void SetObjectField(JNIEnv* env, jobject obj, jfieldID field, jobject value) {
    using Fn = void (*)(JNIEnv*, jobject, jfieldID, jobject);
    JniSlot<Fn>(env, kSetObjectField)(env, obj, field, value);
}
inline void SetIntField(JNIEnv* env, jobject obj, jfieldID field, jint value) {
    using Fn = void (*)(JNIEnv*, jobject, jfieldID, jint);
    JniSlot<Fn>(env, kSetIntField)(env, obj, field, value);
}
inline void SetShortField(JNIEnv* env, jobject obj, jfieldID field, jshort value) {
    using Fn = void (*)(JNIEnv*, jobject, jfieldID, jshort);
    JniSlot<Fn>(env, kSetShortField)(env, obj, field, value);
}
inline jmethodID GetStaticMethodID(JNIEnv* env, jclass cls, const char* name, const char* sig) {
    using Fn = jmethodID (*)(JNIEnv*, jclass, const char*, const char*);
    return JniSlot<Fn>(env, kGetStaticMethodID)(env, cls, name, sig);
}
inline jobject CallStaticObjectMethodA(JNIEnv* env, jclass cls, jmethodID method, const jvalue* args) {
    using Fn = jobject (*)(JNIEnv*, jclass, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallStaticObjectMethodA)(env, cls, method, args);
}
inline jboolean CallStaticBooleanMethodA(JNIEnv* env, jclass cls, jmethodID method, const jvalue* args) {
    using Fn = jboolean (*)(JNIEnv*, jclass, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallStaticBooleanMethodA)(env, cls, method, args);
}
inline jint CallStaticIntMethodA(JNIEnv* env, jclass cls, jmethodID method, const jvalue* args) {
    using Fn = jint (*)(JNIEnv*, jclass, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallStaticIntMethodA)(env, cls, method, args);
}
inline jlong CallStaticLongMethodA(JNIEnv* env, jclass cls, jmethodID method, const jvalue* args) {
    using Fn = jlong (*)(JNIEnv*, jclass, jmethodID, const jvalue*);
    return JniSlot<Fn>(env, kCallStaticLongMethodA)(env, cls, method, args);
}
inline void CallStaticVoidMethodA(JNIEnv* env, jclass cls, jmethodID method, const jvalue* args) {
    using Fn = void (*)(JNIEnv*, jclass, jmethodID, const jvalue*);
    JniSlot<Fn>(env, kCallStaticVoidMethodA)(env, cls, method, args);
}
inline jfieldID GetStaticFieldID(JNIEnv* env, jclass cls, const char* name, const char* sig) {
    using Fn = jfieldID (*)(JNIEnv*, jclass, const char*, const char*);
    return JniSlot<Fn>(env, kGetStaticFieldID)(env, cls, name, sig);
}
inline jobject GetStaticObjectField(JNIEnv* env, jclass cls, jfieldID field) {
    using Fn = jobject (*)(JNIEnv*, jclass, jfieldID);
    return JniSlot<Fn>(env, kGetStaticObjectField)(env, cls, field);
}
inline jstring NewString(JNIEnv* env, const jchar* chars, jsize len) {
    using Fn = jstring (*)(JNIEnv*, const jchar*, jsize);
    return JniSlot<Fn>(env, kNewString)(env, chars, len);
}
inline jsize GetStringLength(JNIEnv* env, jstring str) {
    using Fn = jsize (*)(JNIEnv*, jstring);
    return JniSlot<Fn>(env, kGetStringLength)(env, str);
}
inline const jchar* GetStringChars(JNIEnv* env, jstring str, jboolean* isCopy) {
    using Fn = const jchar* (*)(JNIEnv*, jstring, jboolean*);
    return JniSlot<Fn>(env, kGetStringChars)(env, str, isCopy);
}
inline void ReleaseStringChars(JNIEnv* env, jstring str, const jchar* chars) {
    using Fn = void (*)(JNIEnv*, jstring, const jchar*);
    JniSlot<Fn>(env, kReleaseStringChars)(env, str, chars);
}
inline jstring NewStringUTF(JNIEnv* env, const char* utf) {
    using Fn = jstring (*)(JNIEnv*, const char*);
    return JniSlot<Fn>(env, kNewStringUTF)(env, utf);
}
inline const char* GetStringUTFChars(JNIEnv* env, jstring str, jboolean* isCopy) {
    using Fn = const char* (*)(JNIEnv*, jstring, jboolean*);
    return JniSlot<Fn>(env, kGetStringUTFChars)(env, str, isCopy);
}
inline void ReleaseStringUTFChars(JNIEnv* env, jstring str, const char* chars) {
    using Fn = void (*)(JNIEnv*, jstring, const char*);
    JniSlot<Fn>(env, kReleaseStringUTFChars)(env, str, chars);
}
inline jsize GetArrayLength(JNIEnv* env, jarray arr) {
    using Fn = jsize (*)(JNIEnv*, jarray);
    return JniSlot<Fn>(env, kGetArrayLength)(env, arr);
}
inline jobjectArray NewObjectArray(JNIEnv* env, jsize len, jclass cls, jobject init) {
    using Fn = jobjectArray (*)(JNIEnv*, jsize, jclass, jobject);
    return JniSlot<Fn>(env, kNewObjectArray)(env, len, cls, init);
}
inline jobject GetObjectArrayElement(JNIEnv* env, jobjectArray arr, jsize index) {
    using Fn = jobject (*)(JNIEnv*, jobjectArray, jsize);
    return JniSlot<Fn>(env, kGetObjectArrayElement)(env, arr, index);
}
inline void SetObjectArrayElement(JNIEnv* env, jobjectArray arr, jsize index, jobject value) {
    using Fn = void (*)(JNIEnv*, jobjectArray, jsize, jobject);
    JniSlot<Fn>(env, kSetObjectArrayElement)(env, arr, index, value);
}
inline jbyteArray NewByteArray(JNIEnv* env, jsize len) {
    using Fn = jbyteArray (*)(JNIEnv*, jsize);
    return JniSlot<Fn>(env, kNewByteArray)(env, len);
}
inline jbyte* GetByteArrayElements(JNIEnv* env, jbyteArray arr, jboolean* isCopy) {
    using Fn = jbyte* (*)(JNIEnv*, jbyteArray, jboolean*);
    return JniSlot<Fn>(env, kGetByteArrayElements)(env, arr, isCopy);
}
inline void ReleaseByteArrayElements(JNIEnv* env, jbyteArray arr, jbyte* elems, jint mode) {
    using Fn = void (*)(JNIEnv*, jbyteArray, jbyte*, jint);
    JniSlot<Fn>(env, kReleaseByteArrayElements)(env, arr, elems, mode);
}
inline void GetByteArrayRegion(JNIEnv* env, jbyteArray arr, jsize start, jsize len, jbyte* buf) {
    using Fn = void (*)(JNIEnv*, jbyteArray, jsize, jsize, jbyte*);
    JniSlot<Fn>(env, kGetByteArrayRegion)(env, arr, start, len, buf);
}
inline void SetByteArrayRegion(JNIEnv* env, jbyteArray arr, jsize start, jsize len, const jbyte* buf) {
    using Fn = void (*)(JNIEnv*, jbyteArray, jsize, jsize, const jbyte*);
    JniSlot<Fn>(env, kSetByteArrayRegion)(env, arr, start, len, buf);
}
inline jint RegisterNatives(JNIEnv* env, jclass cls, const NativeMethod* methods, jint count) {
    using Fn = jint (*)(JNIEnv*, jclass, const NativeMethod*, jint);
    return JniSlot<Fn>(env, kRegisterNatives)(env, cls, methods, count);
}
inline jint GetJavaVM(JNIEnv* env, JavaVM** vm) {
    using Fn = jint (*)(JNIEnv*, JavaVM**);
    return JniSlot<Fn>(env, kGetJavaVM)(env, vm);
}

inline jint AttachCurrentThreadAsDaemon(JavaVM* vm, void** env, void* args) {
    using Fn = jint (*)(JavaVM*, void**, void*);
    return VmSlot<Fn>(vm, 7)(vm, env, args);
}
inline jint AttachCurrentThread(JavaVM* vm, void** env, void* args) {
    using Fn = jint (*)(JavaVM*, void**, void*);
    return VmSlot<Fn>(vm, 4)(vm, env, args);
}
inline jint DetachCurrentThread(JavaVM* vm) {
    using Fn = jint (*)(JavaVM*);
    return VmSlot<Fn>(vm, 5)(vm);
}
inline jint GetEnv(JavaVM* vm, void** env, jint version) {
    using Fn = jint (*)(JavaVM*, void**, jint);
    return VmSlot<Fn>(vm, 6)(vm, env, version);
}

using jvmtiError = std::int32_t;
using jlocation = std::int64_t;
using jvmtiEventMode = std::int32_t;

inline constexpr jvmtiError kJvmtiErrorNone = 0;
inline constexpr jvmtiEventMode kJvmtiEnable = 1;
inline constexpr jvmtiEventMode kJvmtiDisable = 0;
inline constexpr jint kJvmtiVersion1_1 = 0x30010100;
inline constexpr jint kJvmtiVersion1_2 = 0x30010200;
inline constexpr jint kJvmtiEventClassFileLoadHook = 54;

struct jvmtiInterface_1_;
struct jvmtiEnv {
    const jvmtiInterface_1_* functions;
};

template <typename Fn> Fn JvmtiSlot(jvmtiEnv* env, std::size_t index) noexcept {
    const auto* table = reinterpret_cast<const void* const*>(env->functions);
    return reinterpret_cast<Fn>(const_cast<void*>(table[index]));
}

struct JvmtiCapabilities {
    std::uint8_t bits[16]{};
};
static_assert(sizeof(JvmtiCapabilities) == 16);

inline void SetJvmtiCapability(JvmtiCapabilities& caps, unsigned bit) noexcept {
    caps.bits[bit / 8u] |= static_cast<std::uint8_t>(1u << (bit % 8u));
}
inline bool HasJvmtiCapability(const JvmtiCapabilities& caps, unsigned bit) noexcept {
    return (caps.bits[bit / 8u] & static_cast<std::uint8_t>(1u << (bit % 8u))) != 0;
}
inline constexpr unsigned kJvmtiCapRedefineClasses = 9;
inline constexpr unsigned kJvmtiCapRetransformClasses = 37;
inline constexpr unsigned kJvmtiCapGetBytecodes = 3;

using JvmtiClassFileLoadHookFn = void (*)(jvmtiEnv*, JNIEnv*, jclass, jobject, const char*, jobject, jint,
                                          const unsigned char*, jint*, unsigned char**);

struct JvmtiEventCallbacks {
    void* VMInit = nullptr;
    void* VMDeath = nullptr;
    void* ThreadStart = nullptr;
    void* ThreadEnd = nullptr;
    JvmtiClassFileLoadHookFn ClassFileLoadHook = nullptr;
    void* ClassLoad = nullptr;
    void* ClassPrepare = nullptr;
    void* VMStart = nullptr;
    void* Exception = nullptr;
    void* ExceptionCatch = nullptr;
    void* SingleStep = nullptr;
    void* FramePop = nullptr;
    void* Breakpoint = nullptr;
    void* FieldAccess = nullptr;
    void* FieldModification = nullptr;
    void* MethodEntry = nullptr;
    void* MethodExit = nullptr;
    void* NativeMethodBind = nullptr;
    void* CompiledMethodLoad = nullptr;
    void* CompiledMethodUnload = nullptr;
    void* DynamicCodeGenerated = nullptr;
    void* DataDumpRequest = nullptr;
    void* reserved72 = nullptr;
    void* MonitorWait = nullptr;
    void* MonitorWaited = nullptr;
    void* MonitorContendedEnter = nullptr;
    void* MonitorContendedEntered = nullptr;
    void* reserved77 = nullptr;
    void* reserved78 = nullptr;
    void* reserved79 = nullptr;
    void* ResourceExhausted = nullptr;
    void* GarbageCollectionStart = nullptr;
    void* GarbageCollectionFinish = nullptr;
    void* ObjectFree = nullptr;
    void* VMObjectAlloc = nullptr;
    void* reserved85 = nullptr;
    void* SampledObjectAlloc = nullptr;
};
static_assert(sizeof(JvmtiEventCallbacks) == 37 * sizeof(void*));

inline jvmtiError SetEventNotificationMode(jvmtiEnv* env, jvmtiEventMode mode, jint event, jthread thread) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jvmtiEventMode, jint, jthread, ...);
    return JvmtiSlot<Fn>(env, 1)(env, mode, event, thread);
}
inline jvmtiError GetAllThreads(jvmtiEnv* env, jint* count, jthread** threads) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jint*, jthread**);
    return JvmtiSlot<Fn>(env, 3)(env, count, threads);
}
inline jvmtiError Allocate(jvmtiEnv* env, jlong size, unsigned char** mem) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jlong, unsigned char**);
    return JvmtiSlot<Fn>(env, 45)(env, size, mem);
}
inline jvmtiError Deallocate(jvmtiEnv* env, unsigned char* mem) {
    using Fn = jvmtiError (*)(jvmtiEnv*, unsigned char*);
    return JvmtiSlot<Fn>(env, 46)(env, mem);
}
inline jvmtiError GetClassSignature(jvmtiEnv* env, jclass cls, char** sig, char** generic) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jclass, char**, char**);
    return JvmtiSlot<Fn>(env, 47)(env, cls, sig, generic);
}
inline jvmtiError GetClassLoader(jvmtiEnv* env, jclass cls, jobject* loader) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jclass, jobject*);
    return JvmtiSlot<Fn>(env, 56)(env, cls, loader);
}
inline jvmtiError GetLoadedClasses(jvmtiEnv* env, jint* count, jclass** classes) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jint*, jclass**);
    return JvmtiSlot<Fn>(env, 77)(env, count, classes);
}
inline jvmtiError GetCapabilities(jvmtiEnv* env, JvmtiCapabilities* caps) {
    using Fn = jvmtiError (*)(jvmtiEnv*, JvmtiCapabilities*);
    return JvmtiSlot<Fn>(env, 88)(env, caps);
}
inline jvmtiError SetEventCallbacks(jvmtiEnv* env, const JvmtiEventCallbacks* callbacks, jint size) {
    using Fn = jvmtiError (*)(jvmtiEnv*, const JvmtiEventCallbacks*, jint);
    return JvmtiSlot<Fn>(env, 121)(env, callbacks, size);
}
inline jvmtiError DisposeEnvironment(jvmtiEnv* env) {
    using Fn = jvmtiError (*)(jvmtiEnv*);
    return JvmtiSlot<Fn>(env, 126)(env);
}
inline jvmtiError GetPotentialCapabilities(jvmtiEnv* env, JvmtiCapabilities* caps) {
    using Fn = jvmtiError (*)(jvmtiEnv*, JvmtiCapabilities*);
    return JvmtiSlot<Fn>(env, 139)(env, caps);
}
inline jvmtiError AddCapabilities(jvmtiEnv* env, const JvmtiCapabilities* caps) {
    using Fn = jvmtiError (*)(jvmtiEnv*, const JvmtiCapabilities*);
    return JvmtiSlot<Fn>(env, 141)(env, caps);
}
inline jvmtiError RetransformClasses(jvmtiEnv* env, jint count, const jclass* classes) {
    using Fn = jvmtiError (*)(jvmtiEnv*, jint, const jclass*);
    return JvmtiSlot<Fn>(env, 151)(env, count, classes);
}

}
