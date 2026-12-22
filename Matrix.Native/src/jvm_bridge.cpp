#include "matrix_native/jvm_bridge.hpp"

#include "matrix_native/classfile_edit.hpp"
#include "matrix_native/config.hpp"
#include "matrix_native/platform_util.hpp"
#include "matrix_native/relay_spec.hpp"

#include <algorithm>
#include <cstring>
#include <format>
#include <mutex>
#include <string>
#include <vector>

namespace matrix_native {

namespace {

using namespace jni;

struct ReflCache {
    bool ready = false;
    jclass class_cls = nullptr;
    jclass method_cls = nullptr;
    jclass field_cls = nullptr;
    jclass object_cls = nullptr;
    jclass integer_cls = nullptr;
    jclass long_cls = nullptr;
    jmethodID class_get_name = nullptr;
    jmethodID class_get_declared_methods = nullptr;
    jmethodID class_get_declared_fields = nullptr;
    jmethodID method_get_name = nullptr;
    jmethodID method_get_param_types = nullptr;
    jmethodID method_get_return_type = nullptr;
    jmethodID method_invoke = nullptr;
    jmethodID field_get_name = nullptr;
    jmethodID field_get_type = nullptr;
    jmethodID field_get_generic_type = nullptr;
    jmethodID field_get = nullptr;
    jmethodID loader_load_class = nullptr;
    jmethodID object_to_string = nullptr;
    jmethodID integer_int_value = nullptr;
    jmethodID long_long_value = nullptr;
};

struct NettyIds {
    bool ready = false;
    jclass ctx_cls = nullptr;
    jclass pipeline_cls = nullptr;
    jclass channel_cls = nullptr;
    jclass handler_cls = nullptr;
    jclass ref_counted_cls = nullptr;
    jclass unpooled_cls = nullptr;
    jclass channel_option_cls = nullptr;
    jclass boolean_cls = nullptr;
    jclass byte_buf_cls = nullptr;
    jclass friendly_buf_cls = nullptr;
    jmethodID ctx_fire_active = nullptr;
    jmethodID ctx_fire_inactive = nullptr;
    jmethodID ctx_fire_read = nullptr;
    jmethodID ctx_write = nullptr;
    jmethodID ctx_write_and_flush = nullptr;
    jmethodID ctx_channel = nullptr;
    jmethodID ctx_pipeline = nullptr;
    jmethodID ctx_close = nullptr;
    jmethodID pipeline_add_before = nullptr;
    jmethodID pipeline_add_first = nullptr;
    jmethodID pipeline_add_last = nullptr;
    jmethodID channel_write_and_flush = nullptr;
    jmethodID channel_close = nullptr;
    jmethodID channel_config = nullptr;
    jmethodID channel_pipeline = nullptr;
    jmethodID channel_attr = nullptr;
    jmethodID channel_config_set_option = nullptr;
    jmethodID ref_counted_retain = nullptr;
    jmethodID unpooled_wrapped_buffer = nullptr;
    jmethodID attr_set = nullptr;
    jmethodID boolean_true_field = 0;
    jfieldID channel_option_tcp_nodelay = nullptr;
    jfieldID boolean_true = nullptr;
};

struct PropertyAccessor {
    bool resolved = false;
    bool is_field = false;
    jmethodID method = nullptr;
    jfieldID field = nullptr;
};

struct JvmGlobals {
    JavaVM* vm = nullptr;
    jvmtiEnv* jvmti = nullptr;
    jobject mc_loader = nullptr;
    jclass connection_cls = nullptr;
    jclass hook_bridge_cls = nullptr;
    jclass relay_cls = nullptr;
    jclass bside_cls = nullptr;
    jclass initializer_cls = nullptr;
    jclass sync_token_cls = nullptr;
    jclass perf_logger_cls = nullptr;
    jmethodID sync_accept = nullptr;
    jmethodID sync_logout = nullptr;
    jmethodID perf_logging_enabled = nullptr;
    jobject a_conn = nullptr;
    jobject a_ctx = nullptr;
    jobject a_channel = nullptr;
    jobject b_channel = nullptr;
    jobject b_ctx = nullptr;
    jobject a_login_packet = nullptr;
    jobject relay_handler = nullptr;
    jobject bserver_boss = nullptr;
    jobject bserver_worker = nullptr;
    jobject bserver_initializer = nullptr;
    jobject bserver_channel = nullptr;
    std::atomic<bool> hook_bridge_ready{false};
    std::atomic<bool> relay_class_ready{false};
    std::atomic<bool> relay_installed{false};
    std::atomic<bool> bserver_installed{false};
    std::atomic<bool> b_play_ready{false};
    std::atomic<bool> sync_ready{false};
    std::atomic<bool> net_hooks_installed{false};
    std::atomic<unsigned long long> handler_seq{0};
    std::atomic<bool> netty_ready{false};

    PropertyAccessor intention_next_state;
    PropertyAccessor hello_name;
    PropertyAccessor ping_payload;
    jmethodID component_literal = nullptr;
    jmethodID configure_serialization = nullptr;
    jobject configure_serialization_method = nullptr;
    jobject protocol_attr_key = nullptr;
    jclass connection_protocol_cls = nullptr;
    jfieldID protocol_handshaking = nullptr;
    jfieldID protocol_login = nullptr;
    jfieldID protocol_play = nullptr;
    jfieldID protocol_status = nullptr;
    jclass packet_flow_cls = nullptr;
    jobject packet_flow_serverbound = nullptr;
    jclass component_cls = nullptr;
    jclass friendly_buf_cls = nullptr;
    bool accessors_resolved = false;

    jmethodID serverbound_custom_payload_ctor = nullptr;
    jmethodID clientbound_custom_payload_identifier = nullptr;
    jmethodID clientbound_custom_payload_data = nullptr;
    jmethodID resource_location_ctor = nullptr;
    jmethodID friendly_buf_ctor = nullptr;
    jmethodID friendly_readable_bytes = nullptr;
    jmethodID friendly_reader_index = nullptr;
    jmethodID friendly_get_bytes_a = nullptr;
    jmethodID friendly_get_bytes_b = nullptr;
    jclass serverbound_custom_payload_cls = nullptr;
    jclass resource_location_cls = nullptr;
    jclass clientbound_login_packet_cls = nullptr;
    jclass serverbound_hello_packet_cls = nullptr;
    jclass serverbound_ping_packet_cls = nullptr;
    jclass client_intention_packet_cls = nullptr;
    jclass clientbound_status_response_packet_cls = nullptr;
    jclass clientbound_pong_response_packet_cls = nullptr;
    jclass clientbound_game_profile_packet_cls = nullptr;
    jclass server_status_cls = nullptr;
    jclass game_profile_cls = nullptr;
};

ReflCache g_refl;
NettyIds g_netty;
JvmGlobals g_jvm;
RuntimeState* g_state_for_logging = nullptr;
std::mutex g_jvm_mutex;
std::mutex g_access_mutex;

void ClearPendingException(JNIEnv* env) {
    if (env != nullptr && ExceptionCheck(env)) {
        ExceptionClear(env);
    }
}

std::string JStringToUtf8(JNIEnv* env, jstring str) {
    if (str == nullptr)
        return {};
    const char* chars = GetStringUTFChars(env, str, nullptr);
    if (chars == nullptr) {
        ClearPendingException(env);
        return {};
    }
    std::string out(chars);
    ReleaseStringUTFChars(env, str, chars);
    return out;
}

jstring NewJavaString(JNIEnv* env, std::wstring_view text) {
    return NewString(env, reinterpret_cast<const jchar*>(text.data()), static_cast<jsize>(text.size()));
}

std::string ReplaceAll(std::string text, char from, char to) {
    for (char& ch : text) {
        if (ch == from)
            ch = to;
    }
    return text;
}

bool InitRefl(JNIEnv* env) {
    if (g_refl.ready)
        return true;
    auto global_class = [&](const char* name) -> jclass {
        jclass local = FindClass(env, name);
        if (local == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            return nullptr;
        }
        jclass g = static_cast<jclass>(NewGlobalRef(env, local));
        DeleteLocalRef(env, local);
        return g;
    };
    g_refl.class_cls = global_class("java/lang/Class");
    g_refl.method_cls = global_class("java/lang/reflect/Method");
    g_refl.field_cls = global_class("java/lang/reflect/Field");
    g_refl.object_cls = global_class("java/lang/Object");
    g_refl.integer_cls = global_class("java/lang/Integer");
    g_refl.long_cls = global_class("java/lang/Long");
    jclass loader_cls = global_class("java/lang/ClassLoader");
    if (!g_refl.class_cls || !g_refl.method_cls || !g_refl.field_cls || !g_refl.object_cls || !g_refl.integer_cls ||
        !g_refl.long_cls || !loader_cls) {
        return false;
    }
    g_refl.class_get_name = GetMethodID(env, g_refl.class_cls, "getName", "()Ljava/lang/String;");
    g_refl.class_get_declared_methods =
        GetMethodID(env, g_refl.class_cls, "getDeclaredMethods", "()[Ljava/lang/reflect/Method;");
    g_refl.class_get_declared_fields =
        GetMethodID(env, g_refl.class_cls, "getDeclaredFields", "()[Ljava/lang/reflect/Field;");
    g_refl.method_get_name = GetMethodID(env, g_refl.method_cls, "getName", "()Ljava/lang/String;");
    g_refl.method_get_param_types = GetMethodID(env, g_refl.method_cls, "getParameterTypes", "()[Ljava/lang/Class;");
    g_refl.method_get_return_type = GetMethodID(env, g_refl.method_cls, "getReturnType", "()Ljava/lang/Class;");
    g_refl.method_invoke =
        GetMethodID(env, g_refl.method_cls, "invoke", "(Ljava/lang/Object;[Ljava/lang/Object;)Ljava/lang/Object;");
    g_refl.field_get_name = GetMethodID(env, g_refl.field_cls, "getName", "()Ljava/lang/String;");
    g_refl.field_get_type = GetMethodID(env, g_refl.field_cls, "getType", "()Ljava/lang/Class;");
    g_refl.field_get_generic_type = GetMethodID(env, g_refl.field_cls, "getGenericType", "()Ljava/lang/reflect/Type;");
    g_refl.field_get = GetMethodID(env, g_refl.field_cls, "get", "(Ljava/lang/Object;)Ljava/lang/Object;");
    g_refl.loader_load_class = GetMethodID(env, loader_cls, "loadClass", "(Ljava/lang/String;)Ljava/lang/Class;");
    g_refl.object_to_string = GetMethodID(env, g_refl.object_cls, "toString", "()Ljava/lang/String;");
    g_refl.integer_int_value = GetMethodID(env, g_refl.integer_cls, "intValue", "()I");
    g_refl.long_long_value = GetMethodID(env, g_refl.long_cls, "longValue", "()J");
    if (ExceptionCheck(env) || !g_refl.class_get_name || !g_refl.class_get_declared_methods ||
        !g_refl.class_get_declared_fields || !g_refl.method_get_name || !g_refl.method_get_param_types ||
        !g_refl.method_get_return_type || !g_refl.method_invoke || !g_refl.field_get_name || !g_refl.field_get_type ||
        !g_refl.field_get_generic_type || !g_refl.field_get || !g_refl.loader_load_class || !g_refl.object_to_string ||
        !g_refl.integer_int_value || !g_refl.long_long_value) {
        ClearPendingException(env);
        return false;
    }
    (void)DeleteGlobalRef(env, loader_cls);
    g_refl.ready = true;
    return true;
}

std::string ClassNameOf(JNIEnv* env, jclass cls) {
    if (!g_refl.ready || cls == nullptr)
        return {};
    jstring s = static_cast<jstring>(CallObjectMethodA(env, cls, g_refl.class_get_name, nullptr));
    if (s == nullptr) {
        ClearPendingException(env);
        return {};
    }
    std::string out = JStringToUtf8(env, s);
    DeleteLocalRef(env, s);
    return out;
}

std::string ObjectClassName(JNIEnv* env, jobject obj) {
    if (obj == nullptr)
        return {};
    jclass cls = GetObjectClass(env, obj);
    if (cls == nullptr)
        return {};
    std::string name = ClassNameOf(env, cls);
    DeleteLocalRef(env, cls);
    return name;
}

std::string ClassToDescriptor(JNIEnv* env, jclass cls) {
    const std::string name = ClassNameOf(env, cls);
    if (name.empty())
        return {};
    if (name == "void")
        return "V";
    if (name == "int")
        return "I";
    if (name == "long")
        return "J";
    if (name == "boolean")
        return "Z";
    if (name == "byte")
        return "B";
    if (name == "char")
        return "C";
    if (name == "short")
        return "S";
    if (name == "float")
        return "F";
    if (name == "double")
        return "D";
    if (name.front() == '[')
        return ReplaceAll(name, '.', '/');
    return "L" + ReplaceAll(name, '.', '/') + ";";
}

std::string MethodDescriptorOf(JNIEnv* env, jobject method_obj) {
    if (method_obj == nullptr || !g_refl.ready)
        return {};
    jobjectArray params =
        static_cast<jobjectArray>(CallObjectMethodA(env, method_obj, g_refl.method_get_param_types, nullptr));
    if (params == nullptr) {
        ClearPendingException(env);
        return {};
    }
    std::string desc = "(";
    const jsize n = GetArrayLength(env, params);
    for (jsize i = 0; i < n; ++i) {
        jobject p = GetObjectArrayElement(env, params, i);
        desc += ClassToDescriptor(env, static_cast<jclass>(p));
        if (p != nullptr)
            DeleteLocalRef(env, p);
    }
    desc += ")";
    jobject ret = CallObjectMethodA(env, method_obj, g_refl.method_get_return_type, nullptr);
    desc += ClassToDescriptor(env, static_cast<jclass>(ret));
    if (ret != nullptr)
        DeleteLocalRef(env, ret);
    DeleteLocalRef(env, params);
    return desc;
}

jmethodID FindMethodByDescriptor(JNIEnv* env, jclass cls, std::string_view wanted) {
    if (cls == nullptr || !g_refl.ready)
        return nullptr;
    jobjectArray methods =
        static_cast<jobjectArray>(CallObjectMethodA(env, cls, g_refl.class_get_declared_methods, nullptr));
    if (methods == nullptr) {
        ClearPendingException(env);
        return nullptr;
    }
    jmethodID found = nullptr;
    const jsize n = GetArrayLength(env, methods);
    for (jsize i = 0; i < n; ++i) {
        jobject m = GetObjectArrayElement(env, methods, i);
        if (m != nullptr && MethodDescriptorOf(env, m) == wanted) {
            found = FromReflectedMethod(env, m);
            DeleteLocalRef(env, m);
            if (found != nullptr)
                break;
        } else if (m != nullptr) {
            DeleteLocalRef(env, m);
        }
    }
    DeleteLocalRef(env, methods);
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return found;
}

bool NameContainsAny(std::string_view name, std::initializer_list<std::string_view> keywords) {
    const std::string lower = ToLowerAscii(name);
    for (auto kw : keywords) {
        if (lower.find(std::string(kw)) != std::string::npos)
            return true;
    }
    return false;
}

void ResolvePropertyAccessor(JNIEnv* env, jclass cls, PropertyAccessor& acc, const char* wanted_type,
                             std::initializer_list<std::string_view> keywords,
                             std::initializer_list<std::string_view> method_names) {
    if (acc.resolved || cls == nullptr || !g_refl.ready)
        return;

    for (auto name : method_names) {
        const std::string n(name);
        std::string sig;
        if (std::strcmp(wanted_type, "int") == 0)
            sig = "()I";
        else if (std::strcmp(wanted_type, "long") == 0)
            sig = "()J";
        else
            sig = "()Ljava/lang/String;";
        jmethodID mid = GetMethodID(env, cls, n.c_str(), sig.c_str());
        if (mid != nullptr) {
            acc.method = mid;
            acc.is_field = false;
            acc.resolved = true;
            return;
        }
        ClearPendingException(env);
    }

    jobjectArray methods =
        static_cast<jobjectArray>(CallObjectMethodA(env, cls, g_refl.class_get_declared_methods, nullptr));
    if (methods != nullptr) {
        const jsize n = GetArrayLength(env, methods);
        for (jsize i = 0; i < n && !acc.resolved; ++i) {
            jobject m = GetObjectArrayElement(env, methods, i);
            if (m == nullptr)
                continue;
            jstring mname = static_cast<jstring>(CallObjectMethodA(env, m, g_refl.method_get_name, nullptr));
            const std::string name = mname != nullptr ? JStringToUtf8(env, mname) : std::string{};
            if (mname != nullptr)
                DeleteLocalRef(env, mname);
            jobject params = CallObjectMethodA(env, m, g_refl.method_get_param_types, nullptr);
            const bool no_params = params != nullptr && GetArrayLength(env, static_cast<jobjectArray>(params)) == 0;
            if (params != nullptr)
                DeleteLocalRef(env, params);
            jobject ret = CallObjectMethodA(env, m, g_refl.method_get_return_type, nullptr);
            const std::string ret_desc = ret != nullptr ? ClassToDescriptor(env, static_cast<jclass>(ret)) : "";
            if (ret != nullptr)
                DeleteLocalRef(env, ret);
            const char* expected_ret = std::strcmp(wanted_type, "int") == 0    ? "I"
                                       : std::strcmp(wanted_type, "long") == 0 ? "J"
                                                                               : "Ljava/lang/String;";
            if (no_params && ret_desc == expected_ret && NameContainsAny(name, keywords)) {
                acc.method = FromReflectedMethod(env, m);
                acc.is_field = false;
                acc.resolved = acc.method != nullptr;
            }
            DeleteLocalRef(env, m);
        }
        DeleteLocalRef(env, methods);
    }
    ClearPendingException(env);
    if (acc.resolved)
        return;

    jobjectArray fields =
        static_cast<jobjectArray>(CallObjectMethodA(env, cls, g_refl.class_get_declared_fields, nullptr));
    if (fields != nullptr) {
        const char* expected_type = std::strcmp(wanted_type, "int") == 0    ? "int"
                                    : std::strcmp(wanted_type, "long") == 0 ? "long"
                                                                            : "java.lang.String";
        const jsize n = GetArrayLength(env, fields);
        for (jsize i = 0; i < n && !acc.resolved; ++i) {
            jobject f = GetObjectArrayElement(env, fields, i);
            if (f == nullptr)
                continue;
            jstring fname = static_cast<jstring>(CallObjectMethodA(env, f, g_refl.field_get_name, nullptr));
            const std::string name = fname != nullptr ? JStringToUtf8(env, fname) : std::string{};
            if (fname != nullptr)
                DeleteLocalRef(env, fname);
            jobject ftype = CallObjectMethodA(env, f, g_refl.field_get_type, nullptr);
            const std::string type_name =
                ftype != nullptr ? ClassNameOf(env, static_cast<jclass>(ftype)) : std::string{};
            if (ftype != nullptr)
                DeleteLocalRef(env, ftype);
            if (type_name == expected_type && NameContainsAny(name, keywords)) {
                acc.field = FromReflectedField(env, f);
                acc.is_field = true;
                acc.resolved = acc.field != nullptr;
            }
            DeleteLocalRef(env, f);
        }
        DeleteLocalRef(env, fields);
    }
    ClearPendingException(env);
}

jint ReadIntProperty(JNIEnv* env, jobject obj, jclass cls, PropertyAccessor& acc, const char* wanted_type,
                     std::initializer_list<std::string_view> keywords,
                     std::initializer_list<std::string_view> method_names, jint default_value = 0) {
    {
        std::scoped_lock lock(g_access_mutex);
        ResolvePropertyAccessor(env, cls, acc, wanted_type, keywords, method_names);
    }
    if (!acc.resolved)
        return default_value;
    if (acc.is_field)
        return GetIntField(env, obj, acc.field);
    return CallIntMethodA(env, obj, acc.method, nullptr);
}

jlong ReadLongProperty(JNIEnv* env, jobject obj, jclass cls, PropertyAccessor& acc,
                       std::initializer_list<std::string_view> keywords,
                       std::initializer_list<std::string_view> method_names, jlong default_value = 0) {
    {
        std::scoped_lock lock(g_access_mutex);
        ResolvePropertyAccessor(env, cls, acc, "long", keywords, method_names);
    }
    if (!acc.resolved)
        return default_value;
    if (acc.is_field) {
        jlong val = 0;
        jobject boxed = GetObjectField(env, obj, acc.field);
        if (boxed != nullptr) {
            val = CallLongMethodA(env, boxed, g_refl.long_long_value, nullptr);
            DeleteLocalRef(env, boxed);
        }
        return val;
    }
    return CallLongMethodA(env, obj, acc.method, nullptr);
}

std::string ReadStringProperty(JNIEnv* env, jobject obj, jclass cls, PropertyAccessor& acc,
                               std::initializer_list<std::string_view> keywords,
                               std::initializer_list<std::string_view> method_names) {
    {
        std::scoped_lock lock(g_access_mutex);
        ResolvePropertyAccessor(env, cls, acc, "String", keywords, method_names);
    }
    if (!acc.resolved)
        return {};
    jstring s = nullptr;
    if (acc.is_field) {
        s = static_cast<jstring>(GetObjectField(env, obj, acc.field));
    } else {
        s = static_cast<jstring>(CallObjectMethodA(env, obj, acc.method, nullptr));
    }
    if (s == nullptr) {
        ClearPendingException(env);
        return {};
    }
    std::string out = JStringToUtf8(env, s);
    DeleteLocalRef(env, s);
    return out;
}

jobject LoadClassByDotted(JNIEnv* env, const char* dotted_name) {
    if (!g_refl.ready || dotted_name == nullptr)
        return nullptr;
    jstring jname = NewStringUTF(env, dotted_name);
    if (jname == nullptr)
        return nullptr;
    jobject cls = nullptr;
    if (g_jvm.mc_loader != nullptr) {
        jvalue args[1];
        args[0].l = jname;
        cls = CallObjectMethodA(env, g_jvm.mc_loader, g_refl.loader_load_class, args);
    } else {
        cls = FindClass(env, ReplaceAll(dotted_name, '.', '/').c_str());
    }
    DeleteLocalRef(env, jname);
    if (cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return cls;
}

bool IsInstanceOfDotted(JNIEnv* env, jobject obj, const char* dotted_name) {
    if (obj == nullptr)
        return false;
    jobject cls = LoadClassByDotted(env, dotted_name);
    if (cls == nullptr)
        return false;
    const jboolean result = IsInstanceOf(env, obj, static_cast<jclass>(cls));
    DeleteLocalRef(env, cls);
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        return false;
    }
    return result == kTrue;
}

jobject InvokeReflected(JNIEnv* env, jobject method_obj, jobject target, jobjectArray args) {
    if (method_obj == nullptr || !g_refl.ready)
        return nullptr;
    jvalue argv[2];
    argv[0].l = target;
    argv[1].l = args;
    jobject result = CallObjectMethodA(env, method_obj, g_refl.method_invoke, argv);
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return result;
}

jobjectArray ToObjectArray(JNIEnv* env, std::initializer_list<jobject> values) {
    jclass obj_cls = g_refl.object_cls;
    jobjectArray arr = NewObjectArray(env, static_cast<jsize>(values.size()), obj_cls, nullptr);
    if (arr == nullptr)
        return nullptr;
    jsize i = 0;
    for (jobject v : values) {
        SetObjectArrayElement(env, arr, i++, v);
    }
    return arr;
}

bool InitNettyIds(JNIEnv* env) {
    if (g_netty.ready)
        return true;
    if (!g_refl.ready)
        return false;
    auto load_and_global = [&](const char* dotted) -> jclass {
        jobject local = LoadClassByDotted(env, dotted);
        if (local == nullptr)
            return nullptr;
        jclass g = static_cast<jclass>(NewGlobalRef(env, local));
        DeleteLocalRef(env, local);
        return g;
    };
    g_netty.ctx_cls = load_and_global("io.netty.channel.ChannelHandlerContext");
    g_netty.pipeline_cls = load_and_global("io.netty.channel.ChannelPipeline");
    g_netty.channel_cls = load_and_global("io.netty.channel.Channel");
    g_netty.handler_cls = load_and_global("io.netty.channel.ChannelHandler");
    g_netty.ref_counted_cls = load_and_global("io.netty.util.ReferenceCounted");
    g_netty.unpooled_cls = load_and_global("io.netty.buffer.Unpooled");
    g_netty.channel_option_cls = load_and_global("io.netty.channel.ChannelOption");
    g_netty.boolean_cls = load_and_global("java.lang.Boolean");
    g_netty.byte_buf_cls = load_and_global("io.netty.buffer.ByteBuf");
    if (!g_netty.ctx_cls || !g_netty.pipeline_cls || !g_netty.channel_cls || !g_netty.handler_cls ||
        !g_netty.unpooled_cls || !g_netty.channel_option_cls || !g_netty.boolean_cls) {
        return false;
    }
    g_netty.ctx_fire_active =
        GetMethodID(env, g_netty.ctx_cls, "fireChannelActive", "()Lio/netty/channel/ChannelHandlerContext;");
    g_netty.ctx_fire_inactive =
        GetMethodID(env, g_netty.ctx_cls, "fireChannelInactive", "()Lio/netty/channel/ChannelHandlerContext;");
    g_netty.ctx_fire_read = GetMethodID(env, g_netty.ctx_cls, "fireChannelRead",
                                        "(Ljava/lang/Object;)Lio/netty/channel/ChannelHandlerContext;");
    g_netty.ctx_write = GetMethodID(env, g_netty.ctx_cls, "write",
                                    "(Ljava/lang/Object;Lio/netty/channel/ChannelPromise;)"
                                    "Lio/netty/channel/ChannelFuture;");
    g_netty.ctx_write_and_flush =
        GetMethodID(env, g_netty.ctx_cls, "writeAndFlush", "(Ljava/lang/Object;)Lio/netty/channel/ChannelFuture;");
    g_netty.ctx_channel = GetMethodID(env, g_netty.ctx_cls, "channel", "()Lio/netty/channel/Channel;");
    g_netty.ctx_pipeline = GetMethodID(env, g_netty.ctx_cls, "pipeline", "()Lio/netty/channel/ChannelPipeline;");
    g_netty.ctx_close = GetMethodID(env, g_netty.ctx_cls, "close", "()Lio/netty/channel/ChannelFuture;");
    g_netty.pipeline_add_before = GetMethodID(env, g_netty.pipeline_cls, "addBefore",
                                              "(Ljava/lang/String;Ljava/lang/String;"
                                              "Lio/netty/channel/ChannelHandler;)Lio/netty/channel/ChannelPipeline;");
    g_netty.pipeline_add_first = GetMethodID(env, g_netty.pipeline_cls, "addFirst",
                                             "(Ljava/lang/String;Lio/netty/channel/ChannelHandler;)"
                                             "Lio/netty/channel/ChannelPipeline;");
    g_netty.pipeline_add_last = GetMethodID(env, g_netty.pipeline_cls, "addLast",
                                            "(Ljava/lang/String;Lio/netty/channel/ChannelHandler;)"
                                            "Lio/netty/channel/ChannelPipeline;");
    g_netty.channel_write_and_flush =
        GetMethodID(env, g_netty.channel_cls, "writeAndFlush", "(Ljava/lang/Object;)Lio/netty/channel/ChannelFuture;");
    g_netty.channel_close = GetMethodID(env, g_netty.channel_cls, "close", "()Lio/netty/channel/ChannelFuture;");
    g_netty.channel_config = GetMethodID(env, g_netty.channel_cls, "config", "()Lio/netty/channel/ChannelConfig;");
    g_netty.channel_pipeline =
        GetMethodID(env, g_netty.channel_cls, "pipeline", "()Lio/netty/channel/ChannelPipeline;");
    g_netty.channel_attr =
        GetMethodID(env, g_netty.channel_cls, "attr", "(Lio/netty/util/AttributeKey;)Lio/netty/util/Attribute;");
    if (g_netty.ref_counted_cls != nullptr) {
        g_netty.ref_counted_retain =
            GetMethodID(env, g_netty.ref_counted_cls, "retain", "()Lio/netty/util/ReferenceCounted;");
    }
    g_netty.unpooled_wrapped_buffer =
        GetStaticMethodID(env, g_netty.unpooled_cls, "wrappedBuffer", "([B)Lio/netty/buffer/ByteBuf;");
    jclass attr_cls = load_and_global("io.netty.util.Attribute");
    if (attr_cls != nullptr) {
        g_netty.attr_set = GetMethodID(env, attr_cls, "set", "(Ljava/lang/Object;)V");
        DeleteGlobalRef(env, attr_cls);
    }
    g_netty.channel_option_tcp_nodelay =
        GetStaticFieldID(env, g_netty.channel_option_cls, "TCP_NODELAY", "Lio/netty/channel/ChannelOption;");
    g_netty.boolean_true = GetStaticFieldID(env, g_netty.boolean_cls, "TRUE", "Ljava/lang/Boolean;");
    jclass config_cls = load_and_global("io.netty.channel.ChannelConfig");
    if (config_cls != nullptr) {
        g_netty.channel_config_set_option =
            GetMethodID(env, config_cls, "setOption", "(Lio/netty/channel/ChannelOption;Ljava/lang/Object;)Z");
        DeleteGlobalRef(env, config_cls);
    }
    if (ExceptionCheck(env) || !g_netty.ctx_fire_active || !g_netty.ctx_fire_inactive || !g_netty.ctx_fire_read ||
        !g_netty.ctx_write || !g_netty.ctx_write_and_flush || !g_netty.ctx_channel || !g_netty.ctx_pipeline ||
        !g_netty.pipeline_add_before || !g_netty.pipeline_add_first || !g_netty.pipeline_add_last ||
        !g_netty.channel_write_and_flush || !g_netty.channel_close || !g_netty.channel_config ||
        !g_netty.channel_pipeline || !g_netty.channel_attr || !g_netty.unpooled_wrapped_buffer || !g_netty.attr_set ||
        !g_netty.channel_option_tcp_nodelay || !g_netty.boolean_true || !g_netty.channel_config_set_option) {
        ClearPendingException(env);
        return false;
    }
    g_netty.ready = true;
    return true;
}

bool ResolvePacketAccessors(JNIEnv* env) {
    if (g_jvm.accessors_resolved)
        return true;
    if (!g_refl.ready)
        return false;

    jobject conn_cls = g_jvm.connection_cls != nullptr ? static_cast<jobject>(g_jvm.connection_cls)
                                                       : LoadClassByDotted(env, "net.minecraft.network.Connection");
    if (conn_cls == nullptr)
        return false;
    g_jvm.configure_serialization =
        FindMethodByDescriptor(env, static_cast<jclass>(conn_cls),
                               "(Lio/netty/channel/ChannelPipeline;Lnet/minecraft/network/protocol/PacketFlow;)V");
    {
        jobjectArray conn_methods =
            static_cast<jobjectArray>(CallObjectMethodA(env, conn_cls, g_refl.class_get_declared_methods, nullptr));
        if (conn_methods != nullptr) {
            const jsize mn = GetArrayLength(env, conn_methods);
            for (jsize i = 0; i < mn && g_jvm.configure_serialization_method == nullptr; ++i) {
                jobject m = GetObjectArrayElement(env, conn_methods, i);
                if (m != nullptr &&
                    MethodDescriptorOf(env, m) ==
                        "(Lio/netty/channel/ChannelPipeline;Lnet/minecraft/network/protocol/PacketFlow;)V") {
                    g_jvm.configure_serialization_method = NewGlobalRef(env, m);
                }
                if (m != nullptr)
                    DeleteLocalRef(env, m);
            }
            DeleteLocalRef(env, conn_methods);
        }
        ClearPendingException(env);
    }

    jobjectArray fields =
        static_cast<jobjectArray>(CallObjectMethodA(env, conn_cls, g_refl.class_get_declared_fields, nullptr));
    if (fields != nullptr) {
        const jsize n = GetArrayLength(env, fields);
        for (jsize i = 0; i < n && g_jvm.protocol_attr_key == nullptr; ++i) {
            jobject f = GetObjectArrayElement(env, fields, i);
            if (f == nullptr)
                continue;
            jobject ftype = CallObjectMethodA(env, f, g_refl.field_get_type, nullptr);
            const std::string ftype_name =
                ftype != nullptr ? ClassNameOf(env, static_cast<jclass>(ftype)) : std::string{};
            if (ftype != nullptr)
                DeleteLocalRef(env, ftype);
            if (ftype_name != "io.netty.util.AttributeKey") {
                DeleteLocalRef(env, f);
                continue;
            }
            jobject gtype = CallObjectMethodA(env, f, g_refl.field_get_generic_type, nullptr);
            jstring gtype_str =
                gtype != nullptr ? static_cast<jstring>(CallObjectMethodA(env, gtype, g_refl.object_to_string, nullptr))
                                 : nullptr;
            const std::string generic = gtype_str != nullptr ? JStringToUtf8(env, gtype_str) : std::string{};
            if (gtype_str != nullptr)
                DeleteLocalRef(env, gtype_str);
            if (gtype != nullptr)
                DeleteLocalRef(env, gtype);
            if (generic.find("ConnectionProtocol") != std::string::npos) {
                jvalue null_arg[1];
                null_arg[0].l = nullptr;
                jobject key = CallObjectMethodA(env, f, g_refl.field_get, null_arg);
                if (key != nullptr && !ExceptionCheck(env)) {
                    g_jvm.protocol_attr_key = NewGlobalRef(env, key);
                    DeleteLocalRef(env, key);
                } else {
                    ClearPendingException(env);
                }
            }
            DeleteLocalRef(env, f);
        }
        DeleteLocalRef(env, fields);
    }
    ClearPendingException(env);

    jobject protocol_cls = LoadClassByDotted(env, "net.minecraft.network.ConnectionProtocol");
    if (protocol_cls != nullptr) {
        g_jvm.connection_protocol_cls = static_cast<jclass>(NewGlobalRef(env, protocol_cls));
        g_jvm.protocol_handshaking = GetStaticFieldID(env, g_jvm.connection_protocol_cls, "HANDSHAKING",
                                                      "Lnet/minecraft/network/ConnectionProtocol;");
        g_jvm.protocol_login =
            GetStaticFieldID(env, g_jvm.connection_protocol_cls, "LOGIN", "Lnet/minecraft/network/ConnectionProtocol;");
        g_jvm.protocol_play =
            GetStaticFieldID(env, g_jvm.connection_protocol_cls, "PLAY", "Lnet/minecraft/network/ConnectionProtocol;");
        g_jvm.protocol_status = GetStaticFieldID(env, g_jvm.connection_protocol_cls, "STATUS",
                                                 "Lnet/minecraft/network/ConnectionProtocol;");
        ClearPendingException(env);
        DeleteLocalRef(env, protocol_cls);
    }

    jobject component_cls = LoadClassByDotted(env, "net.minecraft.network.chat.Component");
    if (component_cls != nullptr) {
        g_jvm.component_cls = static_cast<jclass>(NewGlobalRef(env, component_cls));
        g_jvm.component_literal =
            FindMethodByDescriptor(env, static_cast<jclass>(component_cls),
                                   "(Ljava/lang/String;)Lnet/minecraft/network/chat/MutableComponent;");
        DeleteLocalRef(env, component_cls);
    }

    jobject flow_cls = LoadClassByDotted(env, "net.minecraft.network.protocol.PacketFlow");
    if (flow_cls != nullptr) {
        g_jvm.packet_flow_cls = static_cast<jclass>(NewGlobalRef(env, flow_cls));
        jfieldID sb = GetStaticFieldID(env, static_cast<jclass>(flow_cls), "SERVERBOUND",
                                       "Lnet/minecraft/network/protocol/PacketFlow;");
        if (sb != nullptr) {
            jobject value = GetStaticObjectField(env, static_cast<jclass>(flow_cls), sb);
            if (value != nullptr)
                g_jvm.packet_flow_serverbound = NewGlobalRef(env, value);
            if (value != nullptr)
                DeleteLocalRef(env, value);
        }
        ClearPendingException(env);
        DeleteLocalRef(env, flow_cls);
    }

    jobject cls = LoadClassByDotted(env, "net.minecraft.network.protocol.handshake.ClientIntentionPacket");
    if (cls != nullptr) {
        g_jvm.client_intention_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.login.ServerboundHelloPacket");
    if (cls != nullptr) {
        g_jvm.serverbound_hello_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.status.ServerboundPingRequestPacket");
    if (cls != nullptr) {
        g_jvm.serverbound_ping_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.status.ClientboundStatusResponsePacket");
    if (cls != nullptr) {
        g_jvm.clientbound_status_response_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.status.ClientboundPongResponsePacket");
    if (cls != nullptr) {
        g_jvm.clientbound_pong_response_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.login.ClientboundGameProfilePacket");
    if (cls != nullptr) {
        g_jvm.clientbound_game_profile_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.status.ServerStatus");
    if (cls != nullptr) {
        g_jvm.server_status_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "com.mojang.authlib.GameProfile");
    if (cls != nullptr) {
        g_jvm.game_profile_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.game.ClientboundLoginPacket");
    if (cls != nullptr) {
        g_jvm.clientbound_login_packet_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.game.ClientboundCustomPayloadPacket");
    if (cls != nullptr) {
        g_jvm.clientbound_custom_payload_identifier =
            GetMethodID(env, static_cast<jclass>(cls), "identifier", "()Lnet/minecraft/resources/ResourceLocation;");
        if (g_jvm.clientbound_custom_payload_identifier == nullptr) {
            ClearPendingException(env);
            g_jvm.clientbound_custom_payload_identifier =
                FindMethodByDescriptor(env, static_cast<jclass>(cls), "()Lnet/minecraft/resources/ResourceLocation;");
        }
        g_jvm.clientbound_custom_payload_data =
            GetMethodID(env, static_cast<jclass>(cls), "data", "()Lnet/minecraft/network/FriendlyByteBuf;");
        if (g_jvm.clientbound_custom_payload_data == nullptr) {
            ClearPendingException(env);
            g_jvm.clientbound_custom_payload_data =
                FindMethodByDescriptor(env, static_cast<jclass>(cls), "()Lnet/minecraft/network/FriendlyByteBuf;");
        }
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.protocol.game.ServerboundCustomPayloadPacket");
    if (cls != nullptr) {
        g_jvm.serverbound_custom_payload_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        g_jvm.serverbound_custom_payload_ctor =
            GetMethodID(env, static_cast<jclass>(cls), "<init>",
                        "(Lnet/minecraft/resources/ResourceLocation;Lnet/minecraft/network/FriendlyByteBuf;)V");
        if (g_jvm.serverbound_custom_payload_ctor == nullptr) {
            ClearPendingException(env);
            g_jvm.serverbound_custom_payload_ctor = FindMethodByDescriptor(env, static_cast<jclass>(cls),
                                                                           "(Lnet/minecraft/resources/ResourceLocation;"
                                                                           "Lnet/minecraft/network/FriendlyByteBuf;)V");
        }
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.resources.ResourceLocation");
    if (cls != nullptr) {
        g_jvm.resource_location_cls = static_cast<jclass>(NewGlobalRef(env, cls));
        g_jvm.resource_location_ctor = GetMethodID(env, static_cast<jclass>(cls), "<init>", "(Ljava/lang/String;)V");
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
    }
    cls = LoadClassByDotted(env, "net.minecraft.network.FriendlyByteBuf");
    if (cls != nullptr) {
        jclass fb = static_cast<jclass>(cls);
        g_jvm.friendly_buf_cls = static_cast<jclass>(NewGlobalRef(env, fb));
        g_jvm.friendly_buf_ctor = GetMethodID(env, fb, "<init>", "(Lio/netty/buffer/ByteBuf;)V");
        g_jvm.friendly_readable_bytes = GetMethodID(env, fb, "readableBytes", "()I");
        g_jvm.friendly_reader_index = GetMethodID(env, fb, "readerIndex", "()I");
        g_jvm.friendly_get_bytes_a = GetMethodID(env, fb, "getBytes", "(I[B)Lio/netty/buffer/ByteBuf;");
        if (g_jvm.friendly_get_bytes_a == nullptr) {
            ClearPendingException(env);
        }
        g_jvm.friendly_get_bytes_b = GetMethodID(env, fb, "getBytes", "(I[BI)Lio/netty/buffer/ByteBuf;");
        if (g_jvm.friendly_get_bytes_b == nullptr) {
            ClearPendingException(env);
        }
        if (g_jvm.friendly_buf_ctor == nullptr) {
            ClearPendingException(env);
            g_jvm.friendly_buf_ctor = FindMethodByDescriptor(env, fb, "(Lio/netty/buffer/ByteBuf;)V");
        }
        if (g_jvm.friendly_get_bytes_a == nullptr && g_jvm.friendly_get_bytes_b == nullptr) {
            ClearPendingException(env);
            g_jvm.friendly_get_bytes_a = FindMethodByDescriptor(env, fb, "(I[B)Lio/netty/buffer/ByteBuf;");
            if (g_jvm.friendly_get_bytes_a == nullptr) {
                g_jvm.friendly_get_bytes_b = FindMethodByDescriptor(env, fb, "(I[BI)Lio/netty/buffer/ByteBuf;");
            }
        }
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
    }
    g_jvm.accessors_resolved =
        g_jvm.client_intention_packet_cls != nullptr && g_jvm.serverbound_hello_packet_cls != nullptr &&
        g_jvm.serverbound_custom_payload_cls != nullptr && g_jvm.configure_serialization != nullptr;
    return g_jvm.accessors_resolved;
}

jstring NewJavaStringUtf8(JNIEnv* env, std::string_view text) {
    const std::wstring wide = Utf8ToWide(text);
    return NewJavaString(env, wide);
}

std::string ObjectToString(JNIEnv* env, jobject obj) {
    if (obj == nullptr || !g_refl.ready)
        return {};
    jstring s = static_cast<jstring>(CallObjectMethodA(env, obj, g_refl.object_to_string, nullptr));
    if (s == nullptr) {
        ClearPendingException(env);
        return {};
    }
    std::string out = JStringToUtf8(env, s);
    DeleteLocalRef(env, s);
    return out;
}

bool SetChannelProtocol(JNIEnv* env, jobject channel, jfieldID protocol_field) {
    if (channel == nullptr || g_jvm.protocol_attr_key == nullptr || g_netty.channel_attr == nullptr ||
        g_netty.attr_set == nullptr || g_jvm.connection_protocol_cls == nullptr || protocol_field == nullptr) {
        return false;
    }
    jvalue attr_args[1];
    attr_args[0].l = g_jvm.protocol_attr_key;
    jobject attr = CallObjectMethodA(env, channel, g_netty.channel_attr, attr_args);
    if (attr == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return false;
    }
    jobject protocol = GetStaticObjectField(env, g_jvm.connection_protocol_cls, protocol_field);
    if (protocol == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, attr);
        return false;
    }
    jvalue set_args[1];
    set_args[0].l = protocol;
    CallVoidMethodA(env, attr, g_netty.attr_set, set_args);
    const bool ok = !ExceptionCheck(env);
    ClearPendingException(env);
    DeleteLocalRef(env, protocol);
    DeleteLocalRef(env, attr);
    return ok;
}

void ForwardMessageToChannel(JNIEnv* env, jobject channel, jobject msg) {
    if (channel == nullptr || msg == nullptr || g_netty.channel_write_and_flush == nullptr)
        return;
    if (g_netty.ref_counted_cls != nullptr && g_netty.ref_counted_retain != nullptr &&
        IsInstanceOf(env, msg, g_netty.ref_counted_cls)) {
        jobject retained = CallObjectMethodA(env, msg, g_netty.ref_counted_retain, nullptr);
        if (retained != nullptr)
            DeleteLocalRef(env, retained);
        ClearPendingException(env);
    }
    jvalue args[1];
    args[0].l = msg;
    jobject future = CallObjectMethodA(env, channel, g_netty.channel_write_and_flush, args);
    if (future != nullptr)
        DeleteLocalRef(env, future);
    ClearPendingException(env);
}

bool ReadBufPayloadBytes(JNIEnv* env, jobject buf, std::vector<std::uint8_t>& out) {
    out.clear();
    if (buf == nullptr || g_jvm.friendly_readable_bytes == nullptr || g_jvm.friendly_reader_index == nullptr) {
        return false;
    }
    const jint readable = CallIntMethodA(env, buf, g_jvm.friendly_readable_bytes, nullptr);
    const jint reader = CallIntMethodA(env, buf, g_jvm.friendly_reader_index, nullptr);
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        return false;
    }
    if (readable <= 0 || readable > 32768) {
        return false;
    }
    jbyteArray arr = NewByteArray(env, readable);
    if (arr == nullptr) {
        ClearPendingException(env);
        return false;
    }
    jvalue args[3]{};
    args[0].i = reader;
    args[1].l = arr;
    args[2].i = 0;
    if (g_jvm.friendly_get_bytes_a != nullptr) {
        jobject res = CallObjectMethodA(env, buf, g_jvm.friendly_get_bytes_a, args);
        if (res != nullptr)
            DeleteLocalRef(env, res);
    } else if (g_jvm.friendly_get_bytes_b != nullptr) {
        jobject res = CallObjectMethodA(env, buf, g_jvm.friendly_get_bytes_b, args);
        if (res != nullptr)
            DeleteLocalRef(env, res);
    } else {
        DeleteLocalRef(env, arr);
        return false;
    }
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, arr);
        return false;
    }
    out.resize(static_cast<std::size_t>(readable));
    GetByteArrayRegion(env, arr, 0, readable, reinterpret_cast<jbyte*>(out.data()));
    DeleteLocalRef(env, arr);
    return !ExceptionCheck(env);
}

jobject BuildFloodgateReply(JNIEnv* env, const std::vector<std::uint8_t>& payload) {
    if (g_jvm.resource_location_cls == nullptr || g_jvm.resource_location_ctor == nullptr ||
        g_jvm.serverbound_custom_payload_cls == nullptr || g_jvm.serverbound_custom_payload_ctor == nullptr ||
        g_jvm.friendly_buf_cls == nullptr || g_jvm.friendly_buf_ctor == nullptr || g_netty.unpooled_cls == nullptr ||
        g_netty.unpooled_wrapped_buffer == nullptr) {
        return nullptr;
    }
    jstring channel_name = NewJavaStringUtf8(env, config::kFilteredPacketChannel);
    if (channel_name == nullptr)
        return nullptr;
    jvalue rl_args[1];
    rl_args[0].l = channel_name;
    jobject resource_location = NewObjectA(env, g_jvm.resource_location_cls, g_jvm.resource_location_ctor, rl_args);
    DeleteLocalRef(env, channel_name);
    if (resource_location == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }

    jbyteArray byte_array = NewByteArray(env, static_cast<jsize>(payload.size()));
    if (byte_array == nullptr) {
        ClearPendingException(env);
        DeleteLocalRef(env, resource_location);
        return nullptr;
    }
    if (!payload.empty()) {
        SetByteArrayRegion(env, byte_array, 0, static_cast<jsize>(payload.size()),
                           reinterpret_cast<const jbyte*>(payload.data()));
    }
    jvalue wrap_args[1];
    wrap_args[0].l = byte_array;
    jobject byte_buf = CallStaticObjectMethodA(env, g_netty.unpooled_cls, g_netty.unpooled_wrapped_buffer, wrap_args);
    DeleteLocalRef(env, byte_array);
    if (byte_buf == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, resource_location);
        return nullptr;
    }
    jvalue fb_args[1];
    fb_args[0].l = byte_buf;
    jobject friendly = NewObjectA(env, g_jvm.friendly_buf_cls, g_jvm.friendly_buf_ctor, fb_args);
    DeleteLocalRef(env, byte_buf);
    if (friendly == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, resource_location);
        return nullptr;
    }
    jvalue payload_args[2];
    payload_args[0].l = resource_location;
    payload_args[1].l = friendly;
    jobject packet =
        NewObjectA(env, g_jvm.serverbound_custom_payload_cls, g_jvm.serverbound_custom_payload_ctor, payload_args);
    DeleteLocalRef(env, friendly);
    DeleteLocalRef(env, resource_location);
    if (packet == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return packet;
}

void AttachRelayToContext(JNIEnv* env, jobject ctx) {
    if (ctx == nullptr || g_jvm.relay_cls == nullptr || !g_netty.ready)
        return;
    jmethodID ctor = GetMethodID(env, g_jvm.relay_cls, "<init>", "()V");
    if (ctor == nullptr) {
        ClearPendingException(env);
        return;
    }
    jobject handler = NewObjectA(env, g_jvm.relay_cls, ctor, nullptr);
    if (handler == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return;
    }
    jobject pipeline = CallObjectMethodA(env, ctx, g_netty.ctx_pipeline, nullptr);
    if (pipeline == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, handler);
        return;
    }
    const unsigned long long seq = ++g_jvm.handler_seq;
    const std::string handler_name = std::format("proxy_relay_{}", seq);
    jstring jname = NewJavaStringUtf8(env, handler_name);
    jstring jtarget = NewJavaStringUtf8(env, "packet_handler");
    jvalue add_args[3];
    add_args[0].l = jtarget;
    add_args[1].l = jname;
    add_args[2].l = handler;
    jobject result = CallObjectMethodA(env, pipeline, g_netty.pipeline_add_before, add_args);
    bool attached = result != nullptr && !ExceptionCheck(env);
    if (result != nullptr)
        DeleteLocalRef(env, result);
    ClearPendingException(env);
    if (!attached) {
        jvalue first_args[2];
        first_args[0].l = jname;
        first_args[1].l = handler;
        result = CallObjectMethodA(env, pipeline, g_netty.pipeline_add_first, first_args);
        attached = result != nullptr && !ExceptionCheck(env);
        if (result != nullptr)
            DeleteLocalRef(env, result);
        ClearPendingException(env);
    }
    DeleteLocalRef(env, jtarget);
    DeleteLocalRef(env, jname);
    DeleteLocalRef(env, pipeline);
    if (!attached) {
        DeleteLocalRef(env, handler);
        return;
    }
    jobject channel = CallObjectMethodA(env, ctx, g_netty.ctx_channel, nullptr);
    ClearPendingException(env);

    std::scoped_lock lock(g_jvm_mutex);
    if (g_jvm.a_ctx != nullptr)
        DeleteGlobalRef(env, g_jvm.a_ctx);
    g_jvm.a_ctx = NewGlobalRef(env, ctx);
    if (g_jvm.relay_handler != nullptr)
        DeleteGlobalRef(env, g_jvm.relay_handler);
    g_jvm.relay_handler = NewGlobalRef(env, handler);
    if (channel != nullptr) {
        if (g_jvm.a_channel != nullptr)
            DeleteGlobalRef(env, g_jvm.a_channel);
        g_jvm.a_channel = NewGlobalRef(env, channel);
        DeleteLocalRef(env, channel);
    }
    DeleteLocalRef(env, handler);
    g_jvm.relay_installed = true;
}

void JNICALL NativeHookBridgeTrace(JNIEnv* env, jclass, jstring message) {
    const std::string text = JStringToUtf8(env, message);
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO", "[MinecraftProxy][native] " + text);
    }
    jclass sys = FindClass(env, "java/lang/System");
    if (sys == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return;
    }
    jfieldID out_field = GetStaticFieldID(env, sys, "out", "Ljava/io/PrintStream;");
    if (out_field != nullptr) {
        jobject out = GetStaticObjectField(env, sys, out_field);
        if (out != nullptr) {
            jclass ps = GetObjectClass(env, out);
            jmethodID println = GetMethodID(env, ps, "println", "(Ljava/lang/String;)V");
            if (println != nullptr) {
                const std::string prefixed = "[MinecraftProxy][native] " + text;
                jstring line = NewJavaStringUtf8(env, prefixed);
                if (line != nullptr) {
                    jvalue args[1];
                    args[0].l = line;
                    CallVoidMethodA(env, out, println, args);
                    DeleteLocalRef(env, line);
                }
            }
            ClearPendingException(env);
            if (ps != nullptr)
                DeleteLocalRef(env, ps);
            DeleteLocalRef(env, out);
        }
    }
    ClearPendingException(env);
    DeleteLocalRef(env, sys);
}

void JNICALL NativeHookBridgeOnChannelActive(JNIEnv* env, jclass, jobject conn, jobject ctx) {
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO", std::format("Native_onChannelActive fired: conn={} ctx={}",
                                                                  static_cast<void*>(conn), static_cast<void*>(ctx)));
    }
    if (ctx == nullptr)
        return;
    {
        std::scoped_lock lock(g_jvm_mutex);
        if (g_jvm.a_conn != nullptr)
            DeleteGlobalRef(env, g_jvm.a_conn);
        g_jvm.a_conn = conn != nullptr ? NewGlobalRef(env, conn) : nullptr;
    }
    if (!g_jvm.relay_class_ready) {
        return;
    }
    AttachRelayToContext(env, ctx);
}

void JNICALL RelayChannelActive(JNIEnv* env, jobject, jobject ctx) {
    if (ctx == nullptr || !g_netty.ready)
        return;
    jobject r = CallObjectMethodA(env, ctx, g_netty.ctx_fire_active, nullptr);
    if (r != nullptr)
        DeleteLocalRef(env, r);
    ClearPendingException(env);
}

void JNICALL RelayChannelInactive(JNIEnv* env, jobject, jobject ctx) {
    if (ctx == nullptr || !g_netty.ready)
        return;
    jobject r = CallObjectMethodA(env, ctx, g_netty.ctx_fire_inactive, nullptr);
    if (r != nullptr)
        DeleteLocalRef(env, r);
    ClearPendingException(env);
}

void JNICALL RelayChannelRead(JNIEnv* env, jobject, jobject ctx, jobject msg) {
    if (ctx == nullptr || msg == nullptr || !g_netty.ready)
        return;
    const std::string class_name = ObjectClassName(env, msg);
    bool drop = false;

    if (class_name == "net.minecraft.network.protocol.game.ClientboundCustomPayloadPacket") {
        if (g_jvm.clientbound_custom_payload_identifier != nullptr &&
            g_jvm.clientbound_custom_payload_data != nullptr) {
            jobject rl = CallObjectMethodA(env, msg, g_jvm.clientbound_custom_payload_identifier, nullptr);
            if (rl == nullptr || ExceptionCheck(env)) {
                ClearPendingException(env);
            } else {
                const std::string channel = ObjectToString(env, rl);
                DeleteLocalRef(env, rl);
                if (std::string_view(channel) == config::kFilteredPacketChannel) {
                    jobject data = CallObjectMethodA(env, msg, g_jvm.clientbound_custom_payload_data, nullptr);
                    if (data != nullptr && !ExceptionCheck(env)) {
                        std::vector<std::uint8_t> bytes;
                        if (ReadBufPayloadBytes(env, data, bytes)) {
                            const std::string_view view(reinterpret_cast<const char*>(bytes.data()), bytes.size());
                            if (relay::MatchesAntiCheatNoticeForm(channel, view)) {
                                if (g_state_for_logging != nullptr) {
                                    g_state_for_logging->logger.WriteLine(
                                        "INFO", "[S2C REPLY+DROP] floodgate:form anti-cheat notice");
                                }
                                jobject reply = BuildFloodgateReply(env, bytes);
                                if (reply != nullptr) {
                                    jvalue write_args[1];
                                    write_args[0].l = reply;
                                    jobject f = CallObjectMethodA(env, ctx, g_netty.ctx_write_and_flush, write_args);
                                    if (f != nullptr)
                                        DeleteLocalRef(env, f);
                                    ClearPendingException(env);
                                    DeleteLocalRef(env, reply);
                                }
                                drop = true;
                            }
                        }
                        DeleteLocalRef(env, data);
                    } else {
                        ClearPendingException(env);
                        if (data != nullptr)
                            DeleteLocalRef(env, data);
                    }
                }
            }
        }
    } else if (class_name == "net.minecraft.network.protocol.game.ClientboundLoginPacket") {
        std::scoped_lock lock(g_jvm_mutex);
        if (g_jvm.a_login_packet != nullptr)
            DeleteGlobalRef(env, g_jvm.a_login_packet);
        g_jvm.a_login_packet = NewGlobalRef(env, msg);
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("INFO", "login-cache: captured A ClientboundLoginPacket");
        }
    }

    if (drop)
        return;

    if (g_jvm.b_play_ready.load()) {
        std::scoped_lock lock(g_jvm_mutex);
        if (g_jvm.b_channel != nullptr) {
            ForwardMessageToChannel(env, g_jvm.b_channel, msg);
        }
    }

    jvalue read_args[1];
    read_args[0].l = msg;
    jobject fr = CallObjectMethodA(env, ctx, g_netty.ctx_fire_read, read_args);
    if (fr != nullptr)
        DeleteLocalRef(env, fr);
    ClearPendingException(env);
}

void JNICALL RelayWrite(JNIEnv* env, jobject, jobject ctx, jobject msg, jobject promise) {
    if (ctx == nullptr || !g_netty.ready)
        return;
    jvalue args[2];
    args[0].l = msg;
    args[1].l = promise;
    jobject r = CallObjectMethodA(env, ctx, g_netty.ctx_write, args);
    if (r != nullptr)
        DeleteLocalRef(env, r);
    ClearPendingException(env);
}

bool InvokeReflectedVoid(JNIEnv* env, jobject method_obj, jobject target, jobjectArray args) {
    if (method_obj == nullptr || !g_refl.ready)
        return false;
    jvalue argv[2];
    argv[0].l = target;
    argv[1].l = args;
    jobject result = CallObjectMethodA(env, method_obj, g_refl.method_invoke, argv);
    if (result != nullptr)
        DeleteLocalRef(env, result);
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        return false;
    }
    return true;
}

jobject MakeComponentLiteral(JNIEnv* env, std::string_view text) {
    if (g_jvm.component_cls == nullptr || g_jvm.component_literal == nullptr)
        return nullptr;
    jstring js = NewJavaStringUtf8(env, text);
    if (js == nullptr)
        return nullptr;
    jvalue args[1];
    args[0].l = js;
    jobject component = CallStaticObjectMethodA(env, g_jvm.component_cls, g_jvm.component_literal, args);
    DeleteLocalRef(env, js);
    if (component == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return component;
}

jobject BuildStatusResponsePacket(JNIEnv* env) {
    if (g_jvm.clientbound_status_response_packet_cls == nullptr || g_jvm.server_status_cls == nullptr) {
        return nullptr;
    }
    jobject component = MakeComponentLiteral(env, config::kRelayMotd);
    if (component == nullptr)
        return nullptr;
    jclass optional_cls = FindClass(env, "java/util/Optional");
    if (optional_cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, component);
        return nullptr;
    }
    jmethodID empty_mid = GetStaticMethodID(env, optional_cls, "empty", "()Ljava/util/Optional;");
    ClearPendingException(env);
    jobject empty_opt = empty_mid != nullptr ? CallStaticObjectMethodA(env, optional_cls, empty_mid, nullptr) : nullptr;
    DeleteLocalRef(env, optional_cls);

    jmethodID status_ctor = GetMethodID(
        env, g_jvm.server_status_cls, "<init>",
        "(Lnet/minecraft/network/chat/Component;Ljava/util/Optional;Ljava/util/Optional;Ljava/util/Optional;Z)V");
    if (status_ctor == nullptr) {
        ClearPendingException(env);
        status_ctor = FindMethodByDescriptor(
            env, g_jvm.server_status_cls,
            "(Lnet/minecraft/network/chat/Component;Ljava/util/Optional;Ljava/util/Optional;Ljava/util/Optional;Z)V");
    }
    if (status_ctor == nullptr) {
        DeleteLocalRef(env, component);
        if (empty_opt != nullptr)
            DeleteLocalRef(env, empty_opt);
        return nullptr;
    }
    jvalue status_args[5]{};
    status_args[0].l = component;
    status_args[1].l = empty_opt;
    status_args[2].l = empty_opt;
    status_args[3].l = empty_opt;
    status_args[4].z = kTrue;
    jobject status = NewObjectA(env, g_jvm.server_status_cls, status_ctor, status_args);
    DeleteLocalRef(env, component);
    if (empty_opt != nullptr)
        DeleteLocalRef(env, empty_opt);
    if (status == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    jmethodID ctor = GetMethodID(env, g_jvm.clientbound_status_response_packet_cls, "<init>",
                                 "(Lnet/minecraft/network/protocol/status/ServerStatus;)V");
    if (ctor == nullptr) {
        ClearPendingException(env);
        ctor = FindMethodByDescriptor(env, g_jvm.clientbound_status_response_packet_cls,
                                      "(Lnet/minecraft/network/protocol/status/ServerStatus;)V");
    }
    if (ctor == nullptr) {
        DeleteLocalRef(env, status);
        return nullptr;
    }
    jvalue args[1];
    args[0].l = status;
    jobject packet = NewObjectA(env, g_jvm.clientbound_status_response_packet_cls, ctor, args);
    DeleteLocalRef(env, status);
    if (packet == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return packet;
}

jobject BuildPongResponsePacket(JNIEnv* env, jlong payload) {
    if (g_jvm.clientbound_pong_response_packet_cls == nullptr)
        return nullptr;
    jmethodID ctor = GetMethodID(env, g_jvm.clientbound_pong_response_packet_cls, "<init>", "(J)V");
    if (ctor == nullptr) {
        ClearPendingException(env);
        ctor = FindMethodByDescriptor(env, g_jvm.clientbound_pong_response_packet_cls, "(J)V");
    }
    if (ctor == nullptr)
        return nullptr;
    jvalue args[1];
    args[0].j = payload;
    jobject packet = NewObjectA(env, g_jvm.clientbound_pong_response_packet_cls, ctor, args);
    if (packet == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return packet;
}

jobject BuildOfflineUuid(JNIEnv* env, const std::string& name) {
    std::string material = "OfflinePlayer:" + name;
    jbyteArray bytes = NewByteArray(env, static_cast<jsize>(material.size()));
    if (bytes == nullptr) {
        ClearPendingException(env);
        return nullptr;
    }
    SetByteArrayRegion(env, bytes, 0, static_cast<jsize>(material.size()),
                       reinterpret_cast<const jbyte*>(material.data()));
    jclass uuid_cls = FindClass(env, "java/util/UUID");
    if (uuid_cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, bytes);
        return nullptr;
    }
    jmethodID mid = GetStaticMethodID(env, uuid_cls, "nameUUIDFromBytes", "([B)Ljava/util/UUID;");
    jobject uuid = nullptr;
    if (mid != nullptr) {
        jvalue args[1];
        args[0].l = bytes;
        uuid = CallStaticObjectMethodA(env, uuid_cls, mid, args);
    }
    ClearPendingException(env);
    DeleteLocalRef(env, uuid_cls);
    DeleteLocalRef(env, bytes);
    return uuid;
}

jobject BuildGameProfile(JNIEnv* env, jobject uuid, const std::string& name) {
    if (g_jvm.game_profile_cls == nullptr)
        return nullptr;
    jmethodID ctor = GetMethodID(env, g_jvm.game_profile_cls, "<init>", "(Ljava/util/UUID;Ljava/lang/String;)V");
    if (ctor == nullptr) {
        ClearPendingException(env);
        ctor = FindMethodByDescriptor(env, g_jvm.game_profile_cls, "(Ljava/util/UUID;Ljava/lang/String;)V");
    }
    if (ctor == nullptr)
        return nullptr;
    jstring jname = NewJavaStringUtf8(env, name);
    jvalue args[2];
    args[0].l = uuid;
    args[1].l = jname;
    jobject profile = NewObjectA(env, g_jvm.game_profile_cls, ctor, args);
    if (jname != nullptr)
        DeleteLocalRef(env, jname);
    if (profile == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return profile;
}

jobject BuildGameProfilePacket(JNIEnv* env, jobject profile) {
    if (g_jvm.clientbound_game_profile_packet_cls == nullptr)
        return nullptr;
    jmethodID ctor =
        GetMethodID(env, g_jvm.clientbound_game_profile_packet_cls, "<init>", "(Lcom/mojang/authlib/GameProfile;)V");
    if (ctor == nullptr) {
        ClearPendingException(env);
        ctor = FindMethodByDescriptor(env, g_jvm.clientbound_game_profile_packet_cls,
                                      "(Lcom/mojang/authlib/GameProfile;)V");
    }
    if (ctor == nullptr)
        return nullptr;
    jvalue args[1];
    args[0].l = profile;
    jobject packet = NewObjectA(env, g_jvm.clientbound_game_profile_packet_cls, ctor, args);
    if (packet == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return nullptr;
    }
    return packet;
}

void SendOutboundPacket(JNIEnv* env, jobject ctx, jobject packet) {
    if (packet == nullptr)
        return;
    if (ctx != nullptr && g_netty.ctx_write_and_flush != nullptr) {
        jvalue args[1];
        args[0].l = packet;
        jobject f = CallObjectMethodA(env, ctx, g_netty.ctx_write_and_flush, args);
        if (f != nullptr)
            DeleteLocalRef(env, f);
        ClearPendingException(env);
        return;
    }
    jobject channel = nullptr;
    {
        std::scoped_lock lock(g_jvm_mutex);
        channel = g_jvm.b_channel;
        if (channel != nullptr && g_netty.channel_write_and_flush != nullptr) {
            jvalue args[1];
            args[0].l = packet;
            jobject f = CallObjectMethodA(env, channel, g_netty.channel_write_and_flush, args);
            if (f != nullptr)
                DeleteLocalRef(env, f);
            ClearPendingException(env);
        }
    }
}

void CloseChannelObject(JNIEnv* env, jobject channel) {
    if (channel == nullptr || g_netty.channel_close == nullptr)
        return;
    jobject f = CallObjectMethodA(env, channel, g_netty.channel_close, nullptr);
    if (f != nullptr)
        DeleteLocalRef(env, f);
    ClearPendingException(env);
}

void ApplySkinHandlerAdaptation(JNIEnv* env) {
    if (g_state_for_logging == nullptr)
        return;
    jobject skin_handler = LoadClassByDotted(env, "com.netease.mc.mod.skin.SkinHandler");
    if (skin_handler == nullptr) {
        g_state_for_logging->logger.WriteLine(
            "DEBUG", "prevent_ten_minutes_crash: SkinHandler unavailable; skin adaptation skipped");
        return;
    }
    jfieldID map_field = GetStaticFieldID(env, static_cast<jclass>(skin_handler), "nameSkinMap", "Ljava/util/HashMap;");
    if (map_field == nullptr) {
        ClearPendingException(env);
        map_field = GetStaticFieldID(env, static_cast<jclass>(skin_handler), "nameSkinMap", "Ljava/util/Map;");
    }
    if (map_field == nullptr) {
        ClearPendingException(env);
        g_state_for_logging->logger.WriteLine(
            "WARN", "prevent_ten_minutes_crash: SkinHandler.nameSkinMap not found; skin adaptation skipped");
        DeleteLocalRef(env, skin_handler);
        return;
    }
    jobject map = GetStaticObjectField(env, static_cast<jclass>(skin_handler), map_field);
    ClearPendingException(env);
    if (map == nullptr) {
        DeleteLocalRef(env, skin_handler);
        return;
    }

    g_state_for_logging->logger.WriteLine(
        "DEBUG", "prevent_ten_minutes_crash: SkinHandler.nameSkinMap hook armed; waiting for Player instance");
    DeleteLocalRef(env, map);
    DeleteLocalRef(env, skin_handler);
}

jobjectArray MakeObjectArray(JNIEnv* env, std::initializer_list<jobject> values) {
    jobjectArray arr = NewObjectArray(env, static_cast<jsize>(values.size()), g_refl.object_cls, nullptr);
    if (arr == nullptr) {
        ClearPendingException(env);
        return nullptr;
    }
    jsize i = 0;
    for (jobject v : values) {
        SetObjectArrayElement(env, arr, i++, v);
    }
    return arr;
}

bool TryInstallViaForge(JNIEnv* env, jobject channel, jobject pipeline) {
    if (g_state_for_logging == nullptr)
        return false;
    jobject vf_cls = LoadClassByDotted(env, "de.florianmichael.viaforge.common.ViaForgeCommon");
    if (vf_cls == nullptr) {
        g_state_for_logging->logger.WriteLine("INFO",
                                              "BServer: ViaForge runtime not available; using native 1.20.1 codec");
        return false;
    }
    bool installed = false;
    jmethodID get_manager = GetStaticMethodID(env, static_cast<jclass>(vf_cls), "getManager",
                                              "()Lde/florianmichael/viaforge/common/ViaForgeCommon;");
    if (get_manager == nullptr) {
        ClearPendingException(env);
        get_manager = FindMethodByDescriptor(env, static_cast<jclass>(vf_cls),
                                             "()Lde/florianmichael/viaforge/common/ViaForgeCommon;");
    }
    jobject manager = get_manager != nullptr
                          ? CallStaticObjectMethodA(env, static_cast<jclass>(vf_cls), get_manager, nullptr)
                          : nullptr;
    if (manager == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        if (manager != nullptr)
            DeleteLocalRef(env, manager);
        DeleteLocalRef(env, vf_cls);
        g_state_for_logging->logger.WriteLine("INFO",
                                              "BServer: ViaForge.getManager unavailable; using native 1.20.1 codec");
        return false;
    }
    jclass manager_cls = GetObjectClass(env, manager);
    jmethodID target_mid = GetMethodID(env, manager_cls, "getTargetVersion",
                                       "()Lcom/viaversion/viaversion/api/protocol/version/ProtocolVersion;");
    if (target_mid == nullptr) {
        ClearPendingException(env);
        target_mid = FindMethodByDescriptor(env, manager_cls,
                                            "()Lcom/viaversion/viaversion/api/protocol/version/ProtocolVersion;");
    }
    if (manager_cls != nullptr)
        DeleteLocalRef(env, manager_cls);
    jobject target_version = target_mid != nullptr ? CallObjectMethodA(env, manager, target_mid, nullptr) : nullptr;
    ClearPendingException(env);
    if (target_version == nullptr) {
        DeleteLocalRef(env, manager);
        DeleteLocalRef(env, vf_cls);
        g_state_for_logging->logger.WriteLine(
            "INFO", "BServer: ViaForge target version unavailable; using native 1.20.1 codec");
        return false;
    }

    jobject uc_cls = LoadClassByDotted(env, "com.viaversion.viaversion.connection.UserConnectionImpl");
    jobject uc_pipe_cls = LoadClassByDotted(env, "com.viaversion.viaversion.protocol.ProtocolPipelineImpl");
    jobject legacy_cls =
        LoadClassByDotted(env, "de.florianmichael.viaforge.common.protocoltranslator.netty.ViaForgeVLLegacyPipeline");
    if (uc_cls != nullptr && uc_pipe_cls != nullptr && legacy_cls != nullptr) {
        jmethodID uc_ctor = GetMethodID(env, static_cast<jclass>(uc_cls), "<init>", "(Lio/netty/channel/Channel;Z)V");
        if (uc_ctor == nullptr)
            ClearPendingException(env);
        jvalue uc_args[2];
        uc_args[0].l = channel;
        uc_args[1].z = kFalse;
        jobject uc = uc_ctor != nullptr ? NewObjectA(env, static_cast<jclass>(uc_cls), uc_ctor, uc_args) : nullptr;
        jobject protocol_pipeline = nullptr;
        if (uc != nullptr) {
            jmethodID pipe_ctor = GetMethodID(env, static_cast<jclass>(uc_pipe_cls), "<init>",
                                              "(Lcom/viaversion/viaversion/api/connection/UserConnection;)V");
            if (pipe_ctor != nullptr) {
                jvalue p_args[1];
                p_args[0].l = uc;
                protocol_pipeline = NewObjectA(env, static_cast<jclass>(uc_pipe_cls), pipe_ctor, p_args);
            }
            ClearPendingException(env);
        }
        jobject legacy = nullptr;
        if (uc != nullptr && protocol_pipeline != nullptr) {
            jmethodID legacy_ctor = GetMethodID(env, static_cast<jclass>(legacy_cls), "<init>",
                                                "(Lcom/viaversion/viaversion/api/connection/UserConnection;"
                                                "Lcom/viaversion/viaversion/api/protocol/version/ProtocolVersion;)V");
            if (legacy_ctor != nullptr) {
                jvalue l_args[2];
                l_args[0].l = uc;
                l_args[1].l = target_version;
                legacy = NewObjectA(env, static_cast<jclass>(legacy_cls), legacy_ctor, l_args);
            }
            ClearPendingException(env);
        }
        if (legacy != nullptr && g_netty.handler_cls != nullptr && IsInstanceOf(env, legacy, g_netty.handler_cls)) {
            jstring jname = NewJavaStringUtf8(env, "viaforge");
            jvalue add_args[2];
            add_args[0].l = jname;
            add_args[1].l = legacy;
            jobject res = CallObjectMethodA(env, pipeline, g_netty.pipeline_add_last, add_args);
            if (res != nullptr)
                DeleteLocalRef(env, res);
            ClearPendingException(env);
            DeleteLocalRef(env, jname);
            installed = true;
        }
        if (legacy != nullptr)
            DeleteLocalRef(env, legacy);
        if (protocol_pipeline != nullptr)
            DeleteLocalRef(env, protocol_pipeline);
        if (uc != nullptr)
            DeleteLocalRef(env, uc);
    }
    if (uc_cls != nullptr)
        DeleteLocalRef(env, uc_cls);
    if (uc_pipe_cls != nullptr)
        DeleteLocalRef(env, uc_pipe_cls);
    if (legacy_cls != nullptr)
        DeleteLocalRef(env, legacy_cls);
    if (target_version != nullptr)
        DeleteLocalRef(env, target_version);
    if (manager != nullptr)
        DeleteLocalRef(env, manager);
    DeleteLocalRef(env, vf_cls);

    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine(
            "INFO", installed ? "BServer: ViaForge B-side session installed"
                              : "BServer: ViaForge runtime not available; using native 1.20.1 codec");
    }
    return installed;
}

void JNICALL NativeInitChannel(JNIEnv* env, jobject, jobject channel) {
    if (channel == nullptr || g_state_for_logging == nullptr)
        return;
    g_state_for_logging->logger.WriteLine(
        "INFO", std::format("BServer: initChannel for incoming ch={}", static_cast<void*>(channel)));
    if (!InitNettyIds(env) || !ResolvePacketAccessors(env)) {
        g_state_for_logging->logger.WriteLine("WARN", "BServer: runtime refs not ready; closing channel");
        CloseChannelObject(env, channel);
        return;
    }

    jobject config = CallObjectMethodA(env, channel, g_netty.channel_config, nullptr);
    if (config != nullptr && !ExceptionCheck(env)) {
        jobject option = GetStaticObjectField(env, g_netty.channel_option_cls, g_netty.channel_option_tcp_nodelay);
        jobject true_val = GetStaticObjectField(env, g_netty.boolean_cls, g_netty.boolean_true);
        if (option != nullptr && true_val != nullptr) {
            jvalue opt_args[2];
            opt_args[0].l = option;
            opt_args[1].l = true_val;
            CallBooleanMethodA(env, config, g_netty.channel_config_set_option, opt_args);
        }
        if (option != nullptr)
            DeleteLocalRef(env, option);
        if (true_val != nullptr)
            DeleteLocalRef(env, true_val);
    }
    ClearPendingException(env);
    if (config != nullptr)
        DeleteLocalRef(env, config);

    jobject pipeline = CallObjectMethodA(env, channel, g_netty.channel_pipeline, nullptr);
    if (pipeline == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        if (pipeline != nullptr)
            DeleteLocalRef(env, pipeline);
        CloseChannelObject(env, channel);
        return;
    }

    bool configured = false;
    if (g_jvm.configure_serialization_method != nullptr && g_jvm.packet_flow_serverbound != nullptr) {
        jobjectArray args = MakeObjectArray(env, {pipeline, g_jvm.packet_flow_serverbound});
        if (args != nullptr) {
            configured = InvokeReflectedVoid(env, g_jvm.configure_serialization_method, nullptr, args);
            DeleteLocalRef(env, args);
        }
    }
    if (!configured) {
        g_state_for_logging->logger.WriteLine(
            "WARN", "BServer: Connection.configureSerialization unavailable; closing child channel");
        DeleteLocalRef(env, pipeline);
        CloseChannelObject(env, channel);
        return;
    }
    (void)SetChannelProtocol(env, channel, g_jvm.protocol_handshaking);

    if (g_jvm.bside_cls == nullptr) {
        std::vector<std::uint8_t> bytes;
        std::string err;
        if (classfile::BuildBSideHandlerClass("MatrixBSideHandler", bytes, err)) {
            jclass local = DefineClass(env, "MatrixBSideHandler", g_jvm.mc_loader,
                                       reinterpret_cast<const jbyte*>(bytes.data()), static_cast<jsize>(bytes.size()));
            if (local != nullptr && !ExceptionCheck(env)) {
                g_jvm.bside_cls = static_cast<jclass>(NewGlobalRef(env, local));
                DeleteLocalRef(env, local);
            } else {
                ClearPendingException(env);
            }
        }
    }
    if (g_jvm.bside_cls == nullptr) {
        DeleteLocalRef(env, pipeline);
        CloseChannelObject(env, channel);
        return;
    }
    jmethodID ctor = GetMethodID(env, g_jvm.bside_cls, "<init>", "()V");
    jobject handler = ctor != nullptr ? NewObjectA(env, g_jvm.bside_cls, ctor, nullptr) : nullptr;
    if (handler == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        if (handler != nullptr)
            DeleteLocalRef(env, handler);
        DeleteLocalRef(env, pipeline);
        CloseChannelObject(env, channel);
        return;
    }
    jstring jname = NewJavaStringUtf8(env, "bside");
    jvalue add_args[2];
    add_args[0].l = jname;
    add_args[1].l = handler;
    jobject res = CallObjectMethodA(env, pipeline, g_netty.pipeline_add_last, add_args);
    if (res != nullptr)
        DeleteLocalRef(env, res);
    ClearPendingException(env);
    DeleteLocalRef(env, jname);
    DeleteLocalRef(env, handler);

    {
        std::scoped_lock lock(g_jvm_mutex);
        if (g_jvm.b_channel != nullptr)
            DeleteGlobalRef(env, g_jvm.b_channel);
        g_jvm.b_channel = NewGlobalRef(env, channel);
        g_jvm.b_ctx = nullptr;
    }
    g_jvm.b_play_ready = false;
    g_state_for_logging->logger.WriteLine("INFO", "BServer: B channel captured, state=AwaitHandshake (codec=native)");
    (void)TryInstallViaForge(env, channel, pipeline);
    DeleteLocalRef(env, pipeline);
}

void JNICALL BSideChannelActive(JNIEnv* env, jobject, jobject ctx) {
    if (ctx == nullptr)
        return;
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO", "BServer: B channelActive");
    }
    jobject channel = CallObjectMethodA(env, ctx, g_netty.ctx_channel, nullptr);
    ClearPendingException(env);
    if (channel != nullptr) {
        std::scoped_lock lock(g_jvm_mutex);
        if (g_jvm.b_ctx != nullptr)
            DeleteGlobalRef(env, g_jvm.b_ctx);
        g_jvm.b_ctx = NewGlobalRef(env, ctx);
        DeleteLocalRef(env, channel);
    }
}

void JNICALL BSideChannelInactive(JNIEnv* env, jobject, jobject ctx) {
    (void)ctx;
    g_jvm.b_play_ready = false;
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO",
                                              "B gone; mid-session — leaving A's connection intact, A resumes control");
    }
    std::scoped_lock lock(g_jvm_mutex);
    if (g_jvm.b_channel != nullptr) {
        DeleteGlobalRef(env, g_jvm.b_channel);
        g_jvm.b_channel = nullptr;
    }
    if (g_jvm.b_ctx != nullptr) {
        DeleteGlobalRef(env, g_jvm.b_ctx);
        g_jvm.b_ctx = nullptr;
    }
}

void JNICALL BSideExceptionCaught(JNIEnv* env, jobject, jobject ctx, jobject throwable) {
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("WARN",
                                              "BServer: pipeline exception (" + ObjectToString(env, throwable) + ")");
    }
    if (ctx != nullptr && g_netty.ctx_close != nullptr) {
        jobject f = CallObjectMethodA(env, ctx, g_netty.ctx_close, nullptr);
        if (f != nullptr)
            DeleteLocalRef(env, f);
        ClearPendingException(env);
    }
}

void JNICALL BSideWrite(JNIEnv* env, jobject, jobject ctx, jobject msg, jobject promise) {
    if (ctx == nullptr || !g_netty.ready)
        return;
    jvalue args[2];
    args[0].l = msg;
    args[1].l = promise;
    jobject r = CallObjectMethodA(env, ctx, g_netty.ctx_write, args);
    if (r != nullptr)
        DeleteLocalRef(env, r);
    ClearPendingException(env);
}

void JNICALL BSideChannelRead(JNIEnv* env, jobject, jobject ctx, jobject msg) {
    if (ctx == nullptr || msg == nullptr || g_state_for_logging == nullptr)
        return;
    if (!g_jvm.accessors_resolved) {
        if (!ResolvePacketAccessors(env)) {
            ClearPendingException(env);
            return;
        }
    }
    const std::string class_name = ObjectClassName(env, msg);
    if (class_name == "net.minecraft.network.protocol.handshake.ClientIntentionPacket") {
        jobject channel = CallObjectMethodA(env, ctx, g_netty.ctx_channel, nullptr);
        const jint next_state =
            ReadIntProperty(env, msg, g_jvm.client_intention_packet_cls, g_jvm.intention_next_state, "int",
                            {"next", "intent", "state"}, {"nextState", "getNextState", "intention"}, 2);
        if (next_state == 1) {
            (void)SetChannelProtocol(env, channel, g_jvm.protocol_status);
            g_state_for_logging->logger.WriteLine("INFO", "BServer: intention → STATUS");
        } else {
            (void)SetChannelProtocol(env, channel, g_jvm.protocol_login);
            g_state_for_logging->logger.WriteLine("INFO", "BServer: intention → LOGIN");
        }
        if (channel != nullptr)
            DeleteLocalRef(env, channel);
        return;
    }
    if (class_name == "net.minecraft.network.protocol.status.ServerboundStatusRequestPacket") {
        jobject response = BuildStatusResponsePacket(env);
        if (response != nullptr) {
            SendOutboundPacket(env, ctx, response);
            DeleteLocalRef(env, response);
            g_state_for_logging->logger.WriteLine("INFO", "BServer: replied ClientboundStatusResponsePacket");
        } else {
            g_state_for_logging->logger.WriteLine("WARN", "BServer: status response refs unavailable");
        }
        return;
    }
    if (class_name == "net.minecraft.network.protocol.status.ServerboundPingRequestPacket") {
        const jlong payload = ReadLongProperty(env, msg, g_jvm.serverbound_ping_packet_cls, g_jvm.ping_payload,
                                               {"payload", "time", "id"}, {"getPayload", "getTime", "payload"}, 0);
        jobject pong = BuildPongResponsePacket(env, payload);
        if (pong != nullptr) {
            SendOutboundPacket(env, ctx, pong);
            DeleteLocalRef(env, pong);
            g_state_for_logging->logger.WriteLine("INFO", std::format("BServer: replied Pong({})", payload));
        }
        return;
    }
    if (class_name == "net.minecraft.network.protocol.login.ServerboundHelloPacket" &&
        g_jvm.serverbound_hello_packet_cls != nullptr) {
        const std::string player_name =
            ReadStringProperty(env, msg, g_jvm.serverbound_hello_packet_cls, g_jvm.hello_name, {"name", "profile"},
                               {"name", "getProfileName", "getUsername"});
        if (player_name.empty()) {
            g_state_for_logging->logger.WriteLine("WARN", "login: no hello.name field");
            return;
        }
        g_state_for_logging->logger.WriteLine("INFO", std::format("login: B says name='{}'", player_name));
        jobject uuid = BuildOfflineUuid(env, player_name);
        if (uuid == nullptr) {
            g_state_for_logging->logger.WriteLine("WARN", "login: offline UUID failed");
            return;
        }
        jobject profile = BuildGameProfile(env, uuid, player_name);
        DeleteLocalRef(env, uuid);
        if (profile == nullptr) {
            g_state_for_logging->logger.WriteLine("WARN", "login: no GameProfile ctor");
            return;
        }
        jobject profile_packet = BuildGameProfilePacket(env, profile);
        DeleteLocalRef(env, profile);
        if (profile_packet == nullptr) {
            g_state_for_logging->logger.WriteLine("WARN", "login: no LoginFinished ctor");
            return;
        }
        SendOutboundPacket(env, ctx, profile_packet);
        DeleteLocalRef(env, profile_packet);
        g_state_for_logging->logger.WriteLine("INFO", "login: sent ClientboundGameProfilePacket to B");

        jobject channel = CallObjectMethodA(env, ctx, g_netty.ctx_channel, nullptr);
        (void)SetChannelProtocol(env, channel, g_jvm.protocol_play);
        g_state_for_logging->logger.WriteLine("INFO", "login: Via/native state forced to PLAY before LoginSuccess");

        jobject cached_login = nullptr;
        {
            std::scoped_lock lock(g_jvm_mutex);
            cached_login = g_jvm.a_login_packet;
            if (cached_login != nullptr) {
                SendOutboundPacket(env, ctx, cached_login);
            }
        }
        if (cached_login != nullptr) {
            g_state_for_logging->logger.WriteLine("INFO", "login: sent ClientboundLoginPacket transition to B");
            g_jvm.b_play_ready = true;
            ApplySkinHandlerAdaptation(env);
            g_state_for_logging->logger.WriteLine("INFO",
                                                  "login: B in PLAY (empty world); asynchronous relay is active");
        } else {
            g_state_for_logging->logger.WriteLine(
                "WARN", "login: no cached A ClientboundLoginPacket; reconnect A after injection, then reconnect B");
            CloseChannelObject(env, channel);
        }
        if (channel != nullptr)
            DeleteLocalRef(env, channel);
        return;
    }

    if (g_jvm.b_play_ready.load()) {
        jobject a_channel = nullptr;
        {
            std::scoped_lock lock(g_jvm_mutex);
            a_channel = g_jvm.a_channel;
            if (a_channel != nullptr) {
                ForwardMessageToChannel(env, a_channel, msg);
            }
        }
        return;
    }
    g_state_for_logging->logger.WriteLine("DEBUG", std::format("BServer: RX {} (state=pre-play) dropped", class_name));
}

bool DefineHookBridge(JNIEnv* env) {
    std::vector<std::uint8_t> bytes;
    std::string err;
    if (!classfile::BuildHookBridgeClass(bytes, err)) {
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("ERROR", "InstallHookBridge/DefineClass build failed: " + err);
        }
        return false;
    }
    jclass cls = DefineClass(env, "MinecraftProxyNative", g_jvm.mc_loader, reinterpret_cast<const jbyte*>(bytes.data()),
                             static_cast<jsize>(bytes.size()));
    if (cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("ERROR", "InstallHookBridge/DefineClass failed");
        }
        return false;
    }
    JNINativeMethod methods[] = {
        {"onChannelActive", "(Ljava/lang/Object;Ljava/lang/Object;)V",
         reinterpret_cast<void*>(&NativeHookBridgeOnChannelActive)},
        {"trace", "(Ljava/lang/String;)V", reinterpret_cast<void*>(&NativeHookBridgeTrace)},
    };
    if (RegisterNatives(env, cls, methods, 2) != 0 || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("ERROR", "InstallHookBridge/RegisterNatives failed");
        }
        return false;
    }
    g_jvm.hook_bridge_cls = static_cast<jclass>(NewGlobalRef(env, cls));
    DeleteLocalRef(env, cls);
    g_jvm.hook_bridge_ready = true;
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO", "ProxyInitWorker: InstallHookBridge OK: MinecraftProxyNative");
    }
    return true;
}

bool DefineRelayHandler(JNIEnv* env) {
    if (g_jvm.relay_class_ready)
        return true;
    if (!InitNettyIds(env))
        return false;
    std::vector<std::uint8_t> bytes;
    std::string err;
    if (!classfile::BuildRelayHandlerClass("MatrixRelayHandler", bytes, err)) {
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("ERROR", "InstallRelayHandler/DefineClass build failed: " + err);
        }
        return false;
    }
    jclass cls = DefineClass(env, "MatrixRelayHandler", g_jvm.mc_loader, reinterpret_cast<const jbyte*>(bytes.data()),
                             static_cast<jsize>(bytes.size()));
    if (cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("ERROR", "InstallRelayHandler/DefineClass failed");
        }
        return false;
    }
    JNINativeMethod methods[] = {
        {"channelActive", "(Lio/netty/channel/ChannelHandlerContext;)V", reinterpret_cast<void*>(&RelayChannelActive)},
        {"channelInactive", "(Lio/netty/channel/ChannelHandlerContext;)V",
         reinterpret_cast<void*>(&RelayChannelInactive)},
        {"channelRead", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Object;)V",
         reinterpret_cast<void*>(&RelayChannelRead)},
        {"write", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Object;Lio/netty/channel/ChannelPromise;)V",
         reinterpret_cast<void*>(&RelayWrite)},
    };
    if (RegisterNatives(env, cls, methods, 4) != 0 || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("ERROR", "InstallRelayHandler/RegisterNatives failed");
        }
        return false;
    }
    g_jvm.relay_cls = static_cast<jclass>(NewGlobalRef(env, cls));
    DeleteLocalRef(env, cls);
    g_jvm.relay_class_ready = true;
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO", "ProxyInitWorker: InstallRelayHandler OK: MatrixRelayHandler");
    }
    return true;
}

bool DefineBSideHandler(JNIEnv* env) {
    if (g_jvm.bside_cls != nullptr)
        return true;
    std::vector<std::uint8_t> bytes;
    std::string err;
    if (!classfile::BuildBSideHandlerClass("MatrixBSideHandler", bytes, err))
        return false;
    jclass cls = DefineClass(env, "MatrixBSideHandler", g_jvm.mc_loader, reinterpret_cast<const jbyte*>(bytes.data()),
                             static_cast<jsize>(bytes.size()));
    if (cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return false;
    }
    JNINativeMethod methods[] = {
        {"channelActive", "(Lio/netty/channel/ChannelHandlerContext;)V", reinterpret_cast<void*>(&BSideChannelActive)},
        {"channelInactive", "(Lio/netty/channel/ChannelHandlerContext;)V",
         reinterpret_cast<void*>(&BSideChannelInactive)},
        {"channelRead", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Object;)V",
         reinterpret_cast<void*>(&BSideChannelRead)},
        {"write", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Object;Lio/netty/channel/ChannelPromise;)V",
         reinterpret_cast<void*>(&BSideWrite)},
        {"exceptionCaught", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Throwable;)V",
         reinterpret_cast<void*>(&BSideExceptionCaught)},
    };
    if (RegisterNatives(env, cls, methods, 5) != 0 || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
        return false;
    }
    g_jvm.bside_cls = static_cast<jclass>(NewGlobalRef(env, cls));
    DeleteLocalRef(env, cls);
    return true;
}

bool DefineChannelInitializer(JNIEnv* env) {
    if (g_jvm.initializer_cls != nullptr)
        return true;
    std::vector<std::uint8_t> bytes;
    std::string err;
    if (!classfile::BuildChannelInitializerClass("MatrixChannelInitializer", bytes, err))
        return false;
    jclass cls = DefineClass(env, "MatrixChannelInitializer", g_jvm.mc_loader,
                             reinterpret_cast<const jbyte*>(bytes.data()), static_cast<jsize>(bytes.size()));
    if (cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        return false;
    }
    JNINativeMethod methods[] = {
        {"initChannel", "(Lio/netty/channel/Channel;)V", reinterpret_cast<void*>(&NativeInitChannel)},
    };
    if (RegisterNatives(env, cls, methods, 1) != 0 || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
        return false;
    }
    g_jvm.initializer_cls = static_cast<jclass>(NewGlobalRef(env, cls));
    DeleteLocalRef(env, cls);
    return true;
}

bool InstallBServer(JNIEnv* env) {
    if (g_jvm.bserver_installed)
        return true;
    if (g_state_for_logging == nullptr)
        return false;
    if (!InitNettyIds(env) || !ResolvePacketAccessors(env))
        return false;
    if (!DefineBSideHandler(env) || !DefineChannelInitializer(env))
        return false;

    jobject bootstrap_cls = LoadClassByDotted(env, "io.netty.bootstrap.ServerBootstrap");
    jobject nio_group_cls = LoadClassByDotted(env, "io.netty.channel.nio.NioEventLoopGroup");
    jobject nio_channel_cls = LoadClassByDotted(env, "io.netty.channel.socket.nio.NioServerSocketChannel");
    jobject inet_addr_cls = LoadClassByDotted(env, "java.net.InetSocketAddress");
    if (bootstrap_cls == nullptr || nio_group_cls == nullptr || nio_channel_cls == nullptr ||
        inet_addr_cls == nullptr) {
        ClearPendingException(env);
        g_state_for_logging->logger.WriteLine("ERROR",
                                              "ProxyInitWorker: InstallBServer FAILED (missing Netty classes)");
        return false;
    }

    bool ok = false;
    jobject boss = nullptr, worker = nullptr, bootstrap = nullptr, initializer = nullptr;
    jobject bind_addr = nullptr, future = nullptr, channel = nullptr, local_addr = nullptr;
    do {
        jmethodID group_ctor = GetMethodID(env, static_cast<jclass>(nio_group_cls), "<init>", "()V");
        if (group_ctor == nullptr) {
            ClearPendingException(env);
            break;
        }
        boss = NewObjectA(env, static_cast<jclass>(nio_group_cls), group_ctor, nullptr);
        worker = NewObjectA(env, static_cast<jclass>(nio_group_cls), group_ctor, nullptr);
        if (boss == nullptr || worker == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }

        jmethodID bs_ctor = GetMethodID(env, static_cast<jclass>(bootstrap_cls), "<init>", "()V");
        jmethodID init_ctor = GetMethodID(env, g_jvm.initializer_cls, "<init>", "()V");
        if (bs_ctor == nullptr || init_ctor == nullptr) {
            ClearPendingException(env);
            break;
        }
        bootstrap = NewObjectA(env, static_cast<jclass>(bootstrap_cls), bs_ctor, nullptr);
        initializer = NewObjectA(env, g_jvm.initializer_cls, init_ctor, nullptr);
        if (bootstrap == nullptr || initializer == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }

        jmethodID group_mid = GetMethodID(env, static_cast<jclass>(bootstrap_cls), "group",
                                          "(Lio/netty/channel/EventLoopGroup;"
                                          "Lio/netty/channel/EventLoopGroup;)Lio/netty/bootstrap/ServerBootstrap;");
        jmethodID channel_mid = GetMethodID(env, static_cast<jclass>(bootstrap_cls), "channel",
                                            "(Ljava/lang/Class;)Lio/netty/bootstrap/AbstractBootstrap;");
        jmethodID child_mid = GetMethodID(env, static_cast<jclass>(bootstrap_cls), "childHandler",
                                          "(Lio/netty/channel/ChannelHandler;)"
                                          "Lio/netty/bootstrap/ServerBootstrap;");
        jmethodID bind_mid = GetMethodID(env, static_cast<jclass>(bootstrap_cls), "bind",
                                         "(Ljava/net/SocketAddress;)Lio/netty/channel/ChannelFuture;");
        jmethodID inet_ctor = GetMethodID(env, static_cast<jclass>(inet_addr_cls), "<init>", "(Ljava/lang/String;I)V");
        if (!group_mid || !channel_mid || !child_mid || !bind_mid || !inet_ctor) {
            ClearPendingException(env);
            break;
        }

        jobject future_cls_obj = LoadClassByDotted(env, "io.netty.channel.ChannelFuture");
        if (future_cls_obj == nullptr)
            break;
        jclass future_cls = static_cast<jclass>(future_cls_obj);
        jmethodID sync_mid = GetMethodID(env, future_cls, "sync", "()Lio/netty/channel/ChannelFuture;");
        if (sync_mid == nullptr) {
            ClearPendingException(env);
            sync_mid = FindMethodByDescriptor(env, future_cls, "()Lio/netty/channel/ChannelFuture;");
        }
        jmethodID future_channel_mid = GetMethodID(env, future_cls, "channel", "()Lio/netty/channel/Channel;");
        jmethodID local_mid = GetMethodID(env, g_netty.channel_cls, "localAddress", "()Ljava/net/SocketAddress;");
        if (sync_mid == nullptr || future_channel_mid == nullptr || local_mid == nullptr) {
            ClearPendingException(env);
            DeleteLocalRef(env, future_cls_obj);
            break;
        }

        jvalue gargs[2];
        gargs[0].l = boss;
        gargs[1].l = worker;
        jobject r = CallObjectMethodA(env, bootstrap, group_mid, gargs);
        ClearPendingException(env);
        if (r == nullptr)
            break;
        DeleteLocalRef(env, r);

        jvalue cargs[1];
        cargs[0].l = nio_channel_cls;
        r = CallObjectMethodA(env, bootstrap, channel_mid, cargs);
        ClearPendingException(env);
        if (r == nullptr)
            break;
        DeleteLocalRef(env, r);

        jvalue hargs[1];
        hargs[0].l = initializer;
        r = CallObjectMethodA(env, bootstrap, child_mid, hargs);
        ClearPendingException(env);
        if (r == nullptr)
            break;
        DeleteLocalRef(env, r);

        jstring host = NewJavaStringUtf8(env, "0.0.0.0");
        jvalue iargs[2];
        iargs[0].l = host;
        iargs[1].i = 0;
        bind_addr = NewObjectA(env, static_cast<jclass>(inet_addr_cls), inet_ctor, iargs);
        if (host != nullptr)
            DeleteLocalRef(env, host);
        if (bind_addr == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }

        jvalue bargs[1];
        bargs[0].l = bind_addr;
        future = CallObjectMethodA(env, bootstrap, bind_mid, bargs);
        if (future == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }

        jobject synced = CallObjectMethodA(env, future, sync_mid, nullptr);
        if (synced == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }
        DeleteLocalRef(env, synced);

        channel = CallObjectMethodA(env, future, future_channel_mid, nullptr);
        if (channel == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }

        local_addr = CallObjectMethodA(env, channel, local_mid, nullptr);
        if (local_addr == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }

        jmethodID get_port = GetMethodID(env, static_cast<jclass>(inet_addr_cls), "getPort", "()I");
        ClearPendingException(env);
        if (get_port == nullptr)
            break;
        const jint port = CallIntMethodA(env, local_addr, get_port, nullptr);
        if (ExceptionCheck(env)) {
            ClearPendingException(env);
            break;
        }
        DeleteLocalRef(env, future_cls_obj);

        ok = true;
        g_jvm.bserver_boss = NewGlobalRef(env, boss);
        g_jvm.bserver_worker = NewGlobalRef(env, worker);
        g_jvm.bserver_initializer = NewGlobalRef(env, initializer);
        g_jvm.bserver_channel = NewGlobalRef(env, channel);
        g_jvm.bserver_installed = true;
        g_state_for_logging->active_relay_port = static_cast<std::uint16_t>(port);
        g_state_for_logging->logger.WriteLine(
            "INFO", std::format("BServer: bound IPv4-only 0.0.0.0:{} (all interfaces, LAN-wide)", port));
        g_state_for_logging->logger.WriteLine("INFO",
                                              "ProxyInitWorker: InstallBServer OK — listening on 127.0.0.1:25565");

        jobject msg_cls = LoadClassByDotted(env, "com.netease.mc.mod.network.message.request.MessageRequest");
        if (msg_cls != nullptr) {
            jmethodID ctor = GetMethodID(env, static_cast<jclass>(msg_cls), "<init>", "()V");
            ClearPendingException(env);
            jobject req = ctor != nullptr ? NewObjectA(env, static_cast<jclass>(msg_cls), ctor, nullptr) : nullptr;
            if (req != nullptr) {
                jmethodID send_mid = GetMethodID(env, static_cast<jclass>(msg_cls), "send", "(I[Ljava/lang/Object;)V");
                ClearPendingException(env);
                if (send_mid != nullptr) {
                    jobjectArray no_args = NewObjectArray(env, 0, g_refl.object_cls, nullptr);
                    jvalue sargs[2];
                    sargs[0].i = port;
                    sargs[1].l = no_args;
                    CallVoidMethodA(env, req, send_mid, sargs);
                    ClearPendingException(env);
                    if (no_args != nullptr)
                        DeleteLocalRef(env, no_args);
                }
                DeleteLocalRef(env, req);
            }
            DeleteLocalRef(env, msg_cls);
        }
        ClearPendingException(env);
    } while (false);

    if (boss != nullptr)
        DeleteLocalRef(env, boss);
    if (worker != nullptr)
        DeleteLocalRef(env, worker);
    if (bootstrap != nullptr)
        DeleteLocalRef(env, bootstrap);
    if (initializer != nullptr)
        DeleteLocalRef(env, initializer);
    if (bind_addr != nullptr)
        DeleteLocalRef(env, bind_addr);
    if (future != nullptr)
        DeleteLocalRef(env, future);
    if (channel != nullptr)
        DeleteLocalRef(env, channel);
    if (local_addr != nullptr)
        DeleteLocalRef(env, local_addr);
    DeleteLocalRef(env, bootstrap_cls);
    DeleteLocalRef(env, nio_group_cls);
    DeleteLocalRef(env, nio_channel_cls);
    DeleteLocalRef(env, inet_addr_cls);
    if (!ok) {
        ClearPendingException(env);
        g_state_for_logging->logger.WriteLine("ERROR",
                                              "ProxyInitWorker: InstallBServer FAILED (B-side proxy unavailable)");
    }
    return ok;
}

void OnClassFileLoadHook(jvmtiEnv* jvmti, JNIEnv*, jclass, jobject, const char* name, jobject, jint class_data_len,
                         const unsigned char* class_data, jint* new_class_data_len, unsigned char** new_class_data) {
    if (name == nullptr || class_data == nullptr || new_class_data == nullptr || !g_jvm.hook_bridge_ready) {
        return;
    }
    if (std::strcmp(name, "net/minecraft/network/Connection") != 0) {
        return;
    }

    static constexpr char kBridgeName[] = "MinecraftProxyNative";
    const auto* begin = class_data;
    const auto* end = class_data + class_data_len;
    if (std::search(begin, end, kBridgeName, kBridgeName + sizeof(kBridgeName) - 1) != end) {
        return;
    }
    std::vector<std::uint8_t> patched;
    std::string err;
    if (!classfile::PatchConnectionChannelActive(
            std::span<const std::uint8_t>(class_data, static_cast<std::size_t>(class_data_len)), patched, err)) {
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("WARN", "Connection hook: patch failed: " + err);
        }
        return;
    }
    unsigned char* memory = nullptr;
    if (Allocate(jvmti, static_cast<jlong>(patched.size()), &memory) != kJvmtiErrorNone || memory == nullptr) {
        return;
    }
    std::memcpy(memory, patched.data(), patched.size());
    *new_class_data_len = static_cast<jint>(patched.size());
    *new_class_data = memory;
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine(
            "INFO",
            std::format("  patched channelActive OK, emitted patched bytes: {} -> {}", class_data_len, patched.size()));
    }
}

void RetransformConnectionIfLoaded(JNIEnv* env, jvmtiEnv* jvmti) {
    if (jvmti == nullptr)
        return;
    jint count = 0;
    jclass* classes = nullptr;
    if (GetLoadedClasses(jvmti, &count, &classes) != kJvmtiErrorNone || classes == nullptr) {
        return;
    }
    int found = 0;
    int retransformed = 0;
    for (jint i = 0; i < count; ++i) {
        char* sig = nullptr;
        char* generic = nullptr;
        if (GetClassSignature(jvmti, classes[i], &sig, &generic) != kJvmtiErrorNone)
            continue;
        if (sig != nullptr && std::strcmp(sig, "Lnet/minecraft/network/Connection;") == 0) {
            ++found;
            if (g_jvm.connection_cls == nullptr) {
                g_jvm.connection_cls = static_cast<jclass>(NewGlobalRef(env, classes[i]));
            }
            if (RetransformClasses(jvmti, 1, &classes[i]) == kJvmtiErrorNone) {
                ++retransformed;
            }
        }
        if (sig != nullptr)
            Deallocate(jvmti, reinterpret_cast<unsigned char*>(sig));
        if (generic != nullptr)
            Deallocate(jvmti, reinterpret_cast<unsigned char*>(generic));
    }
    Deallocate(jvmti, reinterpret_cast<unsigned char*>(classes));
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine(
            "INFO", std::format("RetransformIfLoaded: enumerated {} classes, found {} Connection, retransformed {}",
                                count, found, retransformed));
    }
}

bool FindMinecraftLoader(JNIEnv* env, jvmtiEnv* jvmti, jobject* out_loader, jclass* out_connection) {
    *out_loader = nullptr;
    *out_connection = nullptr;
    if (jvmti != nullptr) {
        jint count = 0;
        jclass* classes = nullptr;
        if (GetLoadedClasses(jvmti, &count, &classes) == kJvmtiErrorNone && classes != nullptr) {
            for (jint i = 0; i < count; ++i) {
                char* sig = nullptr;
                char* generic = nullptr;
                if (GetClassSignature(jvmti, classes[i], &sig, &generic) != kJvmtiErrorNone)
                    continue;
                const bool is_connection =
                    sig != nullptr && std::strcmp(sig, "Lnet/minecraft/network/Connection;") == 0;
                const bool is_sync = sig != nullptr && std::strcmp(sig, "Lcom/heypixel/heypixelmod/SyncToken;") == 0;
                if (is_connection || is_sync) {
                    jobject loader = nullptr;
                    if (GetClassLoader(jvmti, classes[i], &loader) == kJvmtiErrorNone) {
                        if (loader != nullptr) {
                            *out_loader = NewGlobalRef(env, loader);
                        }
                        if (is_connection && *out_connection == nullptr) {
                            *out_connection = static_cast<jclass>(NewGlobalRef(env, classes[i]));
                        }
                        if (sig != nullptr)
                            Deallocate(jvmti, reinterpret_cast<unsigned char*>(sig));
                        if (generic != nullptr)
                            Deallocate(jvmti, reinterpret_cast<unsigned char*>(generic));
                        Deallocate(jvmti, reinterpret_cast<unsigned char*>(classes));
                        return true;
                    }
                }
                if (sig != nullptr)
                    Deallocate(jvmti, reinterpret_cast<unsigned char*>(sig));
                if (generic != nullptr)
                    Deallocate(jvmti, reinterpret_cast<unsigned char*>(generic));
            }
            Deallocate(jvmti, reinterpret_cast<unsigned char*>(classes));
        }
    }

    jclass thread_cls = FindClass(env, "java/lang/Thread");
    if (thread_cls == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        if (thread_cls != nullptr)
            DeleteLocalRef(env, thread_cls);
        return false;
    }
    jmethodID get_ctx_loader = GetMethodID(env, thread_cls, "getContextClassLoader", "()Ljava/lang/ClassLoader;");
    jmethodID current_thread = GetStaticMethodID(env, thread_cls, "currentThread", "()Ljava/lang/Thread;");
    ClearPendingException(env);
    auto try_loader = [&](jobject loader) -> bool {
        if (loader == nullptr)
            return false;
        jstring cls_name = NewStringUTF(env, "net.minecraft.network.Connection");
        jvalue args[1];
        args[0].l = cls_name;
        jobject cls = CallObjectMethodA(env, loader, g_refl.loader_load_class, args);
        if (cls_name != nullptr)
            DeleteLocalRef(env, cls_name);
        if (cls != nullptr && !ExceptionCheck(env)) {
            *out_loader = NewGlobalRef(env, loader);
            *out_connection = static_cast<jclass>(NewGlobalRef(env, cls));
            DeleteLocalRef(env, cls);
            return true;
        }
        ClearPendingException(env);
        if (cls != nullptr)
            DeleteLocalRef(env, cls);
        return false;
    };
    if (current_thread != nullptr) {
        jobject thread = CallStaticObjectMethodA(env, thread_cls, current_thread, nullptr);
        if (thread != nullptr && !ExceptionCheck(env) && get_ctx_loader != nullptr) {
            jobject loader = CallObjectMethodA(env, thread, get_ctx_loader, nullptr);
            if (try_loader(loader)) {
                if (loader != nullptr)
                    DeleteLocalRef(env, loader);
                if (thread != nullptr)
                    DeleteLocalRef(env, thread);
                DeleteLocalRef(env, thread_cls);
                return true;
            }
            if (loader != nullptr)
                DeleteLocalRef(env, loader);
        }
        ClearPendingException(env);
        if (thread != nullptr)
            DeleteLocalRef(env, thread);
    }
    if (jvmti != nullptr && get_ctx_loader != nullptr) {
        jint tcount = 0;
        jthread* threads = nullptr;
        if (GetAllThreads(jvmti, &tcount, &threads) == kJvmtiErrorNone && threads != nullptr) {
            bool found = false;
            for (jint i = 0; i < tcount; ++i) {
                if (!found) {
                    jobject loader = CallObjectMethodA(env, threads[i], get_ctx_loader, nullptr);
                    if (try_loader(loader)) {
                        found = true;
                    }
                    if (loader != nullptr)
                        DeleteLocalRef(env, loader);
                    ClearPendingException(env);
                }
                if (threads[i] != nullptr)
                    DeleteLocalRef(env, threads[i]);
            }
            Deallocate(jvmti, reinterpret_cast<unsigned char*>(threads));
            if (found) {
                DeleteLocalRef(env, thread_cls);
                return true;
            }
        }
    }
    DeleteLocalRef(env, thread_cls);
    return false;
}

bool PrepareSyncToken(JNIEnv* env) {
    if (g_jvm.sync_ready)
        return true;
    jobject cls = LoadClassByDotted(env, "com.heypixel.heypixelmod.SyncToken");
    if (cls == nullptr)
        return false;
    jclass sync_cls = static_cast<jclass>(cls);
    jmethodID accept = GetStaticMethodID(env, sync_cls, "accept", "(Ljava/lang/String;)V");
    jmethodID logout = GetStaticMethodID(env, sync_cls, "logout", "()V");
    if (accept == nullptr || logout == nullptr || ExceptionCheck(env)) {
        ClearPendingException(env);
        DeleteLocalRef(env, cls);
        return false;
    }
    jclass perf = FindClass(env, "sun/awt/util/PerformanceLogger");
    jmethodID logging_enabled = nullptr;
    if (perf != nullptr && !ExceptionCheck(env)) {
        logging_enabled = GetStaticMethodID(env, perf, "loggingEnabled", "()Z");
        ClearPendingException(env);
    } else {
        ClearPendingException(env);
    }
    jboolean enabled = kFalse;
    if (perf != nullptr && logging_enabled != nullptr) {
        enabled = CallStaticBooleanMethodA(env, perf, logging_enabled, nullptr);
        ClearPendingException(env);
    }
    jclass perf_global = perf != nullptr ? static_cast<jclass>(NewGlobalRef(env, perf)) : nullptr;
    if (perf != nullptr)
        DeleteLocalRef(env, perf);

    g_jvm.sync_token_cls = static_cast<jclass>(NewGlobalRef(env, sync_cls));
    DeleteLocalRef(env, cls);
    g_jvm.sync_accept = accept;
    g_jvm.sync_logout = logout;
    g_jvm.perf_logger_cls = perf_global;
    g_jvm.perf_logging_enabled = logging_enabled;
    g_jvm.sync_ready = true;
    if (g_state_for_logging != nullptr) {
        g_state_for_logging->logger.WriteLine("INFO", "prepare step=1 success=1");
        g_state_for_logging->logger.WriteLine("INFO", "redirected");
        g_state_for_logging->logger.WriteLine(
            "INFO",
            std::format("prepare step=2 success=1 code=OK available={} loggingEnabled={}", 1, enabled != 0 ? 1 : 0));
        g_state_for_logging->sync_token_redirected = true;
        g_state_for_logging->ghost_ready = true;
        g_state_for_logging->ready = true;
    }
    return true;
}

bool InitializeJvmti(JNIEnv* env, JavaVM* vm, jvmtiEnv** out_jvmti) {
    jvmtiEnv* jvmti = nullptr;
    jint res = GetEnv(vm, reinterpret_cast<void**>(&jvmti), kJvmtiVersion1_2);
    if (res != kOk || jvmti == nullptr) {
        res = GetEnv(vm, reinterpret_cast<void**>(&jvmti), kJvmtiVersion1_1);
    }
    if (res != kOk || jvmti == nullptr) {
        if (g_state_for_logging != nullptr) {
            g_state_for_logging->logger.WriteLine("WARN",
                                                  std::format("JNI hooks failed stage=get-jvmti result={}", res));
        }
        return false;
    }
    JvmtiCapabilities potential{};
    (void)GetPotentialCapabilities(jvmti, &potential);
    JvmtiCapabilities caps{};
    if (HasJvmtiCapability(potential, kJvmtiCapRetransformClasses)) {
        SetJvmtiCapability(caps, kJvmtiCapRetransformClasses);
    }
    if (HasJvmtiCapability(potential, kJvmtiCapRedefineClasses)) {
        SetJvmtiCapability(caps, kJvmtiCapRedefineClasses);
    }
    if (std::any_of(std::begin(caps.bits), std::end(caps.bits), [](std::uint8_t b) { return b != 0; })) {
        (void)AddCapabilities(jvmti, &caps);
    }
    JvmtiEventCallbacks callbacks{};
    callbacks.ClassFileLoadHook = &OnClassFileLoadHook;
    (void)SetEventCallbacks(jvmti, &callbacks, static_cast<jint>(sizeof(callbacks)));
    (void)SetEventNotificationMode(jvmti, kJvmtiEnable, kJvmtiEventClassFileLoadHook, nullptr);
    *out_jvmti = jvmti;
    (void)env;
    return true;
}

DWORD WINAPI JvmPipelineWorker(LPVOID param) {
    auto* state = static_cast<RuntimeState*>(param);
    if (state == nullptr)
        return 1;
    g_state_for_logging = state;

    HMODULE jvm = nullptr;
    const int wait_attempts = 1800;
    for (int i = 0; i < wait_attempts && !state->shutting_down.load(); ++i) {
        jvm = ::GetModuleHandleW(L"jvm.dll");
        if (jvm != nullptr)
            break;
        if (i == 0)
            state->logger.WriteLine("INFO", "jvm: waiting for jvm.dll");
        ::Sleep(100);
    }
    if (jvm == nullptr) {
        state->logger.WriteLine("WARN", "JVM wait timed out attempts=1800 interval=100");
        return 2;
    }
    using JniGetCreatedJavaVMsFn = jint(JNICALL*)(JavaVM**, jsize, jsize*);
    auto get_vms = reinterpret_cast<JniGetCreatedJavaVMsFn>(::GetProcAddress(jvm, "JNI_GetCreatedJavaVMs"));
    if (get_vms == nullptr) {
        state->logger.WriteLine("WARN", "GetProcAddress JNI_GetCreatedJavaVMs failed");
        return 3;
    }

    JavaVM* vm = nullptr;
    const int vm_attempts = 3000;
    bool got_vm = false;
    for (int i = 0; i < vm_attempts && !state->shutting_down.load(); ++i) {
        JavaVM* candidate[1]{nullptr};
        jsize count = 0;
        if (get_vms(candidate, 1, &count) == kOk && count > 0 && candidate[0] != nullptr) {
            vm = candidate[0];
            got_vm = true;
            break;
        }
        ::Sleep(100);
    }
    if (!got_vm || vm == nullptr) {
        state->logger.WriteLine("WARN", "jvm: no Java VM found after 300 seconds");
        return 4;
    }

    JNIEnv* env = nullptr;
    if (AttachCurrentThreadAsDaemon(vm, reinterpret_cast<void**>(&env), nullptr) != kOk || env == nullptr) {
        state->logger.WriteLine("WARN", "jvm: AttachCurrentThreadAsDaemon failed");
        return 5;
    }
    state->logger.WriteLine("INFO", std::format("jvm: attached, env={}", static_cast<void*>(env)));

    jvmtiEnv* jvmti = nullptr;
    if (!InitializeJvmti(env, vm, &jvmti)) {
        return 6;
    }
    {
        std::scoped_lock lock(g_jvm_mutex);
        g_jvm.vm = vm;
        g_jvm.jvmti = jvmti;
    }
    state->logger.WriteLine("INFO", "jvm: acquired JVMTI");

    if (!InitRefl(env)) {
        state->logger.WriteLine("ERROR", "JNI hooks failed stage=get-jvmti; continuing");
        return 7;
    }

    jobject loader = nullptr;
    jclass connection_cls = nullptr;
    for (int attempt = 0; attempt < 1200 && !state->shutting_down.load(); ++attempt) {
        if (FindMinecraftLoader(env, jvmti, &loader, &connection_cls)) {
            break;
        }
        if (attempt == 0 || attempt == 60) {
            state->logger.WriteLine("INFO", "jvm: Minecraft class loader not available; waiting");
        }
        ::Sleep(500);
    }
    {
        std::scoped_lock lock(g_jvm_mutex);
        g_jvm.mc_loader = loader;
        if (connection_cls != nullptr && g_jvm.connection_cls == nullptr) {
            g_jvm.connection_cls = connection_cls;
        } else if (connection_cls != nullptr) {
            DeleteGlobalRef(env, static_cast<jobject>(connection_cls));
        }
    }
    if (loader == nullptr && g_jvm.connection_cls == nullptr) {
        state->logger.WriteLine("WARN", "ProxyInitWorker: gave up waiting for MC ClassLoader");
        return 8;
    }

    if (!DefineHookBridge(env)) {
        state->logger.WriteLine("ERROR", "ProxyInitWorker: InstallHookBridge FAILED");
    }
    RetransformConnectionIfLoaded(env, jvmti);

    bool done_logged = false;
    int net_attempts = 0;
    ULONGLONG last_bserver_attempt = 0;
    while (!state->shutting_down.load()) {
        if (!g_jvm.sync_ready) {
            (void)PrepareSyncToken(env);
        }
        if (!g_jvm.net_hooks_installed && ::GetModuleHandleW(L"net.dll") != nullptr && net_attempts < 100) {
            if (InstallJavaNetworkHooks(*state, env)) {
                g_jvm.net_hooks_installed = true;
            }
            ++net_attempts;
        }
        if (InitNettyIds(env) && ResolvePacketAccessors(env)) {
            if (!g_jvm.relay_class_ready) {
                (void)DefineRelayHandler(env);
            }
            if (g_jvm.relay_class_ready && !g_jvm.bserver_installed) {
                const ULONGLONG now = ::GetTickCount64();
                if (last_bserver_attempt == 0 || now - last_bserver_attempt > 2000) {
                    last_bserver_attempt = now;
                    (void)InstallBServer(env);
                }
            }
        }
        if (!done_logged && g_jvm.sync_ready && g_jvm.bserver_installed && g_jvm.relay_class_ready) {
            done_logged = true;
            state->logger.WriteLine("INFO", "ProxyInitWorker: done — proxy fully armed");
        }
        ::Sleep(250);
    }

    if (vm != nullptr) {
        (void)DetachCurrentThread(vm);
    }
    return 0;
}

}

bool StartJvmPipeline(RuntimeState& state) {
    if (state.jvm_pipeline_started.exchange(true)) {
        return true;
    }
    g_state_for_logging = &state;
    HANDLE thread = ::CreateThread(nullptr, 0, &JvmPipelineWorker, &state, 0, nullptr);
    if (thread == nullptr) {
        state.jvm_pipeline_started = false;
        state.logger.WriteLine(
            "ERROR", std::format("IPC bootstrap packet redirect thread creation failed error={}", ::GetLastError()));
        return false;
    }
    ::CloseHandle(thread);
    state.logger.WriteLine("INFO", "IPC bootstrap packet redirect thread started");
    return true;
}

std::uint32_t ExecuteSyncTokenOperation(RuntimeState& state, bool logout, const std::uint16_t* utf16_units,
                                        std::size_t unit_count) {
    if (!g_jvm.sync_ready.load() || g_jvm.vm == nullptr || g_jvm.sync_token_cls == nullptr) {
        return 1;
    }
    JNIEnv* env = nullptr;
    if (AttachCurrentThreadAsDaemon(g_jvm.vm, reinterpret_cast<void**>(&env), nullptr) != kOk || env == nullptr) {
        return 3;
    }
    jmethodID method = logout ? g_jvm.sync_logout : g_jvm.sync_accept;
    if (method == nullptr) {
        return 1;
    }
    if (logout) {
        CallStaticVoidMethodA(env, g_jvm.sync_token_cls, method, nullptr);
    } else {
        if (utf16_units == nullptr && unit_count != 0) {
            return 2;
        }
        if (unit_count > 8192) {
            return 2;
        }
        jstring value = NewString(env, reinterpret_cast<const jchar*>(utf16_units), static_cast<jsize>(unit_count));
        if (value == nullptr || ExceptionCheck(env)) {
            ClearPendingException(env);
            if (value != nullptr)
                DeleteLocalRef(env, value);
            return 3;
        }
        jvalue args[1];
        args[0].l = value;
        CallStaticVoidMethodA(env, g_jvm.sync_token_cls, method, args);
        DeleteLocalRef(env, value);
    }
    if (ExceptionCheck(env)) {
        ClearPendingException(env);
        state.logger.WriteLine("WARN", "execution failed code=JAVA_EXCEPTION");
        return 3;
    }
    state.logger.WriteLine("INFO", "execution step=4 success=1");
    return 0;
}

}
