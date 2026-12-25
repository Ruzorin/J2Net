// java.lang.reflect.Proxy: the proxy class is generated with Reflection.Emit (needs a JIT; under native AOT it throws UnsupportedOperationException).
using System.Reflection;
using System.Reflection.Emit;
using J2Net;

namespace java.lang.reflect
{
    public interface InvocationHandler
    {
        object? invoke(object proxy, Method method, object?[]? args);
        static object? invokeDefault(object proxy, Method method, object?[]? args) => Rt.Invoke.OfMM(method.M, true).Call((args ?? System.Array.Empty<object?>()).Prepend(proxy).ToArray());
    }

    public class Proxy : java.io.Serializable
    {
        protected InvocationHandler h;
        protected Proxy(InvocationHandler h) { this.h = h ?? throw new java.lang.NullPointerException(); }

        static readonly System.Collections.Generic.Dictionary<string, Type> Cache = new();
        static ModuleBuilder? _mod; static int _n;
        public static bool isProxyClass(Type c) => c != typeof(Proxy) && typeof(Proxy).IsAssignableFrom(c) && c.Assembly.IsDynamic;
        public static InvocationHandler getInvocationHandler(object proxy) => proxy is Proxy p && isProxyClass(p.GetType()) ? p.h : throw new java.lang.IllegalArgumentException("not a proxy instance");
        public static object newProxyInstance(object? loader, Type[] interfaces, InvocationHandler h)
        {
            Rt.Nn(h);
            return Activator.CreateInstance(getProxyClass(loader, interfaces), h)!;
        }
        /// target of every generated method
        public static object? Dispatch(Proxy p, Method m, object?[]? args)
        {
            try { return p.h.invoke(p, m, args); }
            catch (System.Exception e) when (e is not java.lang.RuntimeException and not java.lang.Error && Rt.Exc.J(e) is var t && t is not java.lang.RuntimeException and not java.lang.Error && !Declared(m, t)) { throw new UndeclaredThrowableException(t); }
        }
        static bool Declared(Method m, java.lang.Throwable t) => true;   // the translator does not keep the 'throws' clause: checked exceptions pass through
        public static object? Unbox(object? v, Type t) => v is null ? throw new java.lang.NullPointerException() : t.IsInstanceOfType(v) ? v : throw new java.lang.ClassCastException(Rt.Exc.CastMessage(v.GetType().FullName!, t.FullName!));

        public static Type getProxyClass(object? loader, Type[] itfs)
        {
            foreach (var i in itfs) if (!i.IsInterface) throw new java.lang.IllegalArgumentException(Rt.JClass.getName(i) + " is not an interface");
            if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported) throw new java.lang.UnsupportedOperationException("java.lang.reflect.Proxy (" + string.Join(", ", itfs.Select(i => Rt.JClass.getName(i))) + ") needs code generation at run time, which this application does not have (native AOT). See docs/AOT.md of J2Net.");
            var key = string.Join("|", itfs.Select(i => i.AssemblyQualifiedName + "#" + i.Assembly.GetHashCode()));
            lock (Cache)
            {
                if (Cache.TryGetValue(key, out var have)) return have;
                _mod ??= AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("j2net.proxies"), AssemblyBuilderAccess.Run).DefineDynamicModule("p");
                var tb = _mod.DefineType("jdk.proxy1.$Proxy" + _n++, TypeAttributes.Public | TypeAttributes.Sealed, typeof(Proxy), itfs);
                var ctor = tb.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, new[] { typeof(InvocationHandler) });
                var cil = ctor.GetILGenerator(); cil.Emit(OpCodes.Ldarg_0); cil.Emit(OpCodes.Ldarg_1);
                cil.Emit(OpCodes.Call, typeof(Proxy).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, new[] { typeof(InvocationHandler) })!); cil.Emit(OpCodes.Ret);
                var ms = tb.DefineField("ms", typeof(Method[]), FieldAttributes.Public | FieldAttributes.Static);
                var list = new System.Collections.Generic.List<Method>(); var done = new HashSet<string>();
                void Emit(Method jm, MethodInfo[] slots, MethodInfo? over, string name, Type ret, Type[] ps)
                {
                    int idx = list.Count; list.Add(jm);
                    var mb = tb.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | (over is null ? MethodAttributes.NewSlot : 0), ret, ps);
                    var il = mb.GetILGenerator();
                    il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldsfld, ms); il.Emit(OpCodes.Ldc_I4, idx); il.Emit(OpCodes.Ldelem_Ref);
                    if (ps.Length == 0) il.Emit(OpCodes.Ldnull);
                    else
                    {
                        il.Emit(OpCodes.Ldc_I4, ps.Length); il.Emit(OpCodes.Newarr, typeof(object));
                        for (int i = 0; i < ps.Length; i++) { il.Emit(OpCodes.Dup); il.Emit(OpCodes.Ldc_I4, i); il.Emit(OpCodes.Ldarg, i + 1); if (ps[i].IsValueType) il.Emit(OpCodes.Box, ps[i]); il.Emit(OpCodes.Stelem_Ref); }
                    }
                    il.Emit(OpCodes.Call, typeof(Proxy).GetMethod(nameof(Dispatch))!);
                    if (ret == typeof(void)) il.Emit(OpCodes.Pop);
                    else if (ret.IsValueType) { il.Emit(OpCodes.Ldtoken, ret); il.Emit(OpCodes.Call, typeof(Type).GetMethod("GetTypeFromHandle")!); il.Emit(OpCodes.Call, typeof(Proxy).GetMethod(nameof(Unbox))!); il.Emit(OpCodes.Unbox_Any, ret); }
                    else if (ret != typeof(object)) il.Emit(OpCodes.Castclass, ret);
                    il.Emit(OpCodes.Ret);
                    foreach (var s in slots) tb.DefineMethodOverride(mb, s);
                    if (over is not null) tb.DefineMethodOverride(mb, over);
                }
                foreach (var (n, net, ps) in new[] { ("hashCode", "GetHashCode", Type.EmptyTypes), ("equals", "Equals", new[] { typeof(object) }), ("toString", "ToString", Type.EmptyTypes) })
                {
                    var o = typeof(object).GetMethod(net, ps)!; done.Add(n + string.Join(",", ps.Select(p => p.FullName)));
                    var slots = itfs.SelectMany(i => i.GetInterfaces().Prepend(i)).Distinct().Select(i => i.GetMethod(n, ps)).Where(m => m is { IsVirtual: true }).Select(m => m!).ToArray();
                    Emit(new Method(Rt.Refl.ObjectMM(n)), slots, o, n, o.ReturnType, ps);
                }
                foreach (var g in itfs.SelectMany(i => i.GetInterfaces().Prepend(i)).Distinct().SelectMany(i => i.GetMethods().Where(m => m is { IsVirtual: true, IsStatic: false } && !m.IsFinal)).GroupBy(m => m.Name + string.Join(",", m.GetParameters().Select(p => p.ParameterType.FullName)) + "/" + m.ReturnType.FullName))
                {
                    var m = g.First();
                    if (done.Contains(m.Name + string.Join(",", m.GetParameters().Select(p => p.ParameterType.FullName)))) continue;
                    if (Rt.Refl.MMOf(m) is not { } mm) continue;
                    Emit(new Method(mm), g.ToArray(), null, m.Name, m.ReturnType, m.GetParameters().Select(p => p.ParameterType).ToArray());
                }
                var t = tb.CreateType(); t.GetField("ms")!.SetValue(null, list.ToArray());
                return Cache[key] = t;
            }
        }
    }
}
