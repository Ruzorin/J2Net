// java.lang.invoke for translated code: MethodType, MethodHandle, MethodHandles(.Lookup), VarHandle, CallSite. Own implementation on
// .NET reflection and managed references; signature-polymorphic calls arrive as (handle, object[] args) from the translator.
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using J2Net;
using Refl = J2Net.Rt.Refl;

namespace java.lang.invoke
{
    public sealed class WrongMethodTypeException : java.lang.RuntimeException { public WrongMethodTypeException() { } public WrongMethodTypeException(string? m) : base(m) { } }

    public sealed class MethodType : java.io.Serializable
    {
        internal readonly Type R; internal readonly Type[] P;
        internal MethodType(Type r, Type[] p) { R = r; P = p; }
        public static MethodType methodType(Type r) => new(r, Type.EmptyTypes);
        public static MethodType methodType(Type r, Type p0) => new(r, new[] { p0 });
        public static MethodType methodType(Type r, Type p0, Type[] ps) => new(r, ps.Prepend(p0).ToArray());
        public static MethodType methodType(Type r, Type[] ps) => new(r, (Type[])ps.Clone());
        public static MethodType methodType(Type r, MethodType ps) => new(r, ps.P);
        public static MethodType genericMethodType(int n) => new(typeof(object), Enumerable.Repeat(typeof(object), n).ToArray());
        public static MethodType genericMethodType(int n, bool arr) => new(typeof(object), Enumerable.Repeat(typeof(object), n).Concat(arr ? new[] { typeof(object[]) } : Type.EmptyTypes).ToArray());
        public static MethodType fromMethodDescriptorString(string d, object? loader) => Rt.Invoke.TypeOf(d, null);
        public Type returnType() => R;
        public int parameterCount() => P.Length;
        public Type parameterType(int i) { Rt.CheckIndex(i, P.Length); return P[i]; }
        public Type[] parameterArray() => (Type[])P.Clone();
        public MethodType changeReturnType(Type r) => new(r, P);
        public MethodType changeParameterType(int i, Type t) { var p = parameterArray(); p[i] = t; return new(R, p); }
        public MethodType insertParameterTypes(int i, Type[] ts) => new(R, P.Take(i).Concat(ts).Concat(P.Skip(i)).ToArray());
        public MethodType appendParameterTypes(Type[] ts) => insertParameterTypes(P.Length, ts);
        public MethodType dropParameterTypes(int a, int b) => new(R, P.Take(a).Concat(P.Skip(b)).ToArray());
        public MethodType generic() => genericMethodType(P.Length);
        public MethodType erase() => new(E(R), P.Select(E).ToArray());
        static Type E(Type t) => Refl.IsPrimitiveClass(t) ? t : typeof(object);
        public MethodType wrap() => new(Rt.Invoke.Box(R), P.Select(Rt.Invoke.Box).ToArray());
        public MethodType unwrap() => new(Rt.Invoke.Unbox(R), P.Select(Rt.Invoke.Unbox).ToArray());
        public bool hasPrimitives() => P.Append(R).Any(Refl.IsPrimitiveClass);
        public string toMethodDescriptorString() => "(" + string.Concat(P.Select(Refl.DescOf)) + ")" + Refl.DescOf(R);
        public string descriptorString() => toMethodDescriptorString();
        public bool equals(object? o) => o is MethodType m && m.R == R && m.P.SequenceEqual(P);
        public int hashCode() { int h = 31 + Rt.Hash(R); foreach (var p in P) h = unchecked(31 * h + Rt.Hash(p)); return h; }
        public string toString() => "(" + string.Join(",", P.Select(Rt.JClass.getSimpleName)) + ")" + Rt.JClass.getSimpleName(R);
        public override bool Equals(object? o) => equals(o); public override int GetHashCode() => hashCode(); public override string ToString() => toString();
    }

    public class MethodHandle
    {
        internal readonly Func<object?[], object?> F; internal readonly MethodType T; internal bool VarArity;
        internal MethodBase? Target; internal string Name = "";
        internal MethodHandle(MethodType t, Func<object?[], object?> f) { T = t; F = f; }
        public MethodType type() => T;
        internal object? Call(object?[] a)
        {
            if (VarArity && !(a.Length == T.P.Length && (a[^1] is null || T.P[^1].IsInstanceOfType(a[^1])))) return invokeCollect(a);
            if (a.Length != T.P.Length) throw new WrongMethodTypeException("cannot convert MethodHandle" + T + " to a call with " + a.Length + " arguments");
            for (int i = 0; i < a.Length; i++) a[i] = Rt.Invoke.Conv(a[i], T.P[i]);
            return F(a);
        }
        object? invokeCollect(object?[] a)
        {
            int n = T.P.Length - 1; var arr = (Array)Rt.Invoke.Collect(a, n, T.P[n]);
            return F(a.Take(n).Append(arr).ToArray());
        }
        public object? invokeWithArguments(object?[] a) => Call((object?[])a.Clone());
        public object? invokeWithArguments(java.util.List l) => Call(l.toArray());
        public MethodHandle asType(MethodType t) => t.equals(T) ? this : new(t, a => Rt.Invoke.Conv(Call((object?[])a.Clone()), t.R));
        public MethodHandle bindTo(object? x) => MethodHandles.insertArguments(this, 0, new[] { x });
        public MethodHandle asSpreader(Type arr, int n) => new(new MethodType(T.R, T.P[..^n].Append(arr).ToArray()), a => Call(a[..^1].Concat(((Array?)a[^1])?.Cast<object?>() ?? System.Array.Empty<object?>()).ToArray()));
        public MethodHandle asCollector(Type arr, int n) => new(new MethodType(T.R, T.P[..^1].Concat(Enumerable.Repeat(Rt.JClass.getComponentType(arr)!, n)).ToArray()), a => Call(a[..^n].Append(Rt.Invoke.Collect(a, a.Length - n, arr)).ToArray()));
        public MethodHandle asVarargsCollector(Type arr) => new(T, F) { VarArity = true, Target = Target };
        public MethodHandle withVarargs(bool v) => v ? asVarargsCollector(T.P[^1]) : asFixedArity();
        public MethodHandle asFixedArity() => VarArity ? new(T, F) { Target = Target } : this;
        public bool isVarargsCollector() => VarArity;
        public string toString() => "MethodHandle" + T; public override string ToString() => toString();
    }

    public abstract class CallSite { public abstract MethodHandle getTarget(); public abstract void setTarget(MethodHandle t); public MethodType type() => getTarget().type(); public MethodHandle dynamicInvoker() => new(type(), a => getTarget().Call(a)); }
    public class ConstantCallSite : CallSite { readonly MethodHandle _t; public ConstantCallSite(MethodHandle t) { _t = t; } public override MethodHandle getTarget() => _t; public override void setTarget(MethodHandle t) => throw new java.lang.UnsupportedOperationException(); }
    public class MutableCallSite : CallSite { protected MethodHandle _t; public MutableCallSite(MethodHandle t) { _t = t; } public MutableCallSite(MethodType t) { _t = new(t, _ => throw new java.lang.IllegalStateException("uninitialized call site")); } public override MethodHandle getTarget() => _t; public override void setTarget(MethodHandle t) => _t = t; public static void syncAll(MutableCallSite[] s) { } }
    public class VolatileCallSite : MutableCallSite { public VolatileCallSite(MethodHandle t) : base(t) { } public VolatileCallSite(MethodType t) : base(t) { } }

    public static class ConstantBootstraps
    {
        public static object? nullConstant(MethodHandles.Lookup l, string n, Type t) => null;
        public static VarHandle fieldVarHandle(MethodHandles.Lookup l, string n, Type t, Type owner, Type field) => l.findVarHandle(owner, n, field);
        public static VarHandle staticFieldVarHandle(MethodHandles.Lookup l, string n, Type t, Type owner, Type field) => l.findStaticVarHandle(owner, n, field);
        public static VarHandle arrayVarHandle(MethodHandles.Lookup l, string n, Type t, Type arr) => VarHandle.OfArray(arr);
        public static java.lang.Enum enumConstant(MethodHandles.Lookup l, string n, Type t) => java.lang.Enum.valueOf(t, n);
        public static object? invoke(MethodHandles.Lookup l, string n, Type? t, MethodHandle h, object?[] args) => h.Call(args);
    }
    public static class MethodHandles
    {
        public static Lookup lookup() => new(typeof(object));
        public static Lookup publicLookup() => new(typeof(object));
        public static Lookup privateLookupIn(Type c, Lookup l) => new(c);
        public static VarHandle arrayElementVarHandle(Type arr) => VarHandle.OfArray(arr);
        public static VarHandle byteArrayViewVarHandle(Type viewArr, object order) => new ByteView(Rt.JClass.getComponentType(viewArr)!, Rt.Str(order) == "BIG_ENDIAN");
        public static MethodHandle constant(Type t, object? v) => new(new MethodType(t, Type.EmptyTypes), _ => v);
        public static MethodHandle identity(Type t) => new(new MethodType(t, new[] { t }), a => a[0]);
        public static MethodHandle zero(Type t) => constant(t, Rt.Invoke.Default(t));
        public static MethodHandle empty(MethodType t) { var d = Rt.Invoke.Default(t.R); return new(t, _ => d); }
        public static MethodHandle insertArguments(MethodHandle h, int pos, object?[] v)
        {
            var vals = v.Select((x, i) => Rt.Invoke.Conv(x, h.T.P[pos + i])).ToArray();
            return new(h.T.dropParameterTypes(pos, pos + v.Length), a => h.Call(a.Take(pos).Concat(vals).Concat(a.Skip(pos)).ToArray()));
        }
        public static MethodHandle dropArguments(MethodHandle h, int pos, Type[] ts) => new(h.T.insertParameterTypes(pos, ts), a => h.Call(a.Take(pos).Concat(a.Skip(pos + ts.Length)).ToArray()));
        public static MethodHandle dropArguments(MethodHandle h, int pos, java.util.List ts) => dropArguments(h, pos, ts.toArray().Cast<Type>().ToArray());
        public static MethodHandle filterReturnValue(MethodHandle h, MethodHandle f) => new(h.T.changeReturnType(f.T.R), a => { var r = h.Call(a); return f.Call(f.T.P.Length == 0 ? System.Array.Empty<object?>() : new[] { r }); });
        public static MethodHandle filterArguments(MethodHandle h, int pos, MethodHandle?[] fs)
        {
            var p = h.T.parameterArray(); for (int i = 0; i < fs.Length; i++) if (fs[i] is { } f) p[pos + i] = f.T.P[0];
            return new(new MethodType(h.T.R, p), a => { var b = (object?[])a.Clone(); for (int i = 0; i < fs.Length; i++) if (fs[i] is { } f) b[pos + i] = f.Call(new[] { b[pos + i] }); return h.Call(b); });
        }
        public static MethodHandle foldArguments(MethodHandle h, MethodHandle c) => new(c.T.R == typeof(Refl.PVoid) ? h.T : h.T.dropParameterTypes(0, 1),
            a => { var r = c.Call(a.Take(c.T.P.Length).ToArray()); return h.Call(c.T.R == typeof(Refl.PVoid) ? a : a.Prepend(r).ToArray()); });
        public static MethodHandle foldArguments(MethodHandle h, int pos, MethodHandle c)
        {
            if (pos == 0) return foldArguments(h, c);
            bool v = c.T.R == typeof(Refl.PVoid); int n = c.T.P.Length;
            return new(v ? h.T : h.T.dropParameterTypes(pos, pos + 1), a => { var r = c.Call(a.Skip(pos).Take(n).ToArray()); return h.Call(v ? a : a.Take(pos).Append(r).Concat(a.Skip(pos)).ToArray()); });
        }
        public static MethodHandle permuteArguments(MethodHandle h, MethodType t, int[] order) => new(t, a => h.Call(order.Select(i => a[i]).ToArray()));
        public static MethodHandle guardWithTest(MethodHandle test, MethodHandle a1, MethodHandle b1) => new(a1.T, a => (bool)test.Call(a.Take(test.T.P.Length).ToArray())! ? a1.Call(a) : b1.Call(a));
        public static MethodHandle catchException(MethodHandle h, Type ex, MethodHandle handler) => new(h.T, a =>
        {
            try { return h.Call((object?[])a.Clone()); }
            catch (System.Exception e) when (ex.IsInstanceOfType(Rt.Exc.J(e))) { return handler.Call(a.Prepend(Rt.Exc.J(e)).Take(handler.T.P.Length).ToArray()); }
        });
        public static MethodHandle throwException(Type r, Type ex) => new(new MethodType(r, new[] { ex }), a => throw (System.Exception)a[0]!);
        public static MethodHandle explicitCastArguments(MethodHandle h, MethodType t) => h.asType(t);
        public static MethodHandle arrayElementGetter(Type arr) => new(new MethodType(Rt.JClass.getComponentType(arr)!, new[] { arr, typeof(Refl.PInt) }), a => ((Array)a[0]!).GetValue((int)a[1]!));
        public static MethodHandle arrayElementSetter(Type arr) => new(new MethodType(typeof(Refl.PVoid), new[] { arr, typeof(Refl.PInt), Rt.JClass.getComponentType(arr)! }), a => { ((Array)a[0]!).SetValue(a[2], (int)a[1]!); return null; });
        public static MethodHandle arrayConstructor(Type arr) => new(new MethodType(arr, new[] { typeof(Refl.PInt) }), a => Array.CreateInstance(arr.GetElementType()!, (int)a[0]!));
        public static MethodHandle arrayLength(Type arr) => new(new MethodType(typeof(Refl.PInt), new[] { arr }), a => ((Array)a[0]!).Length);
        public static MethodHandle invoker(MethodType t) => new(t.insertParameterTypes(0, new[] { typeof(MethodHandle) }), a => ((MethodHandle)a[0]!).Call(a[1..]));
        public static MethodHandle exactInvoker(MethodType t) => invoker(t);
        public static MethodHandle collectArguments(MethodHandle h, int pos, MethodHandle f)
        {
            int n = f.T.P.Length; bool v = f.T.R == typeof(Refl.PVoid);
            var t = (v ? h.T : h.T.dropParameterTypes(pos, pos + 1)).insertParameterTypes(pos, f.T.P);
            return new(t, a => { var r = f.Call(a.Skip(pos).Take(n).ToArray()); return h.Call(a.Take(pos).Concat(v ? System.Array.Empty<object?>() : new[] { r }).Concat(a.Skip(pos + n)).ToArray()); });
        }

        public sealed class Lookup
        {
            readonly Type _c;
            internal Lookup(Type c) { _c = c; }
            public const int PUBLIC = 1, PRIVATE = 2, PROTECTED = 4, PACKAGE = 8, MODULE = 16, ORIGINAL = 64;
            public Type lookupClass() => _c;
            public int lookupModes() => 0x1F;
            public bool hasFullPrivilegeAccess() => true;
            public bool hasPrivateAccess() => true;
            public Lookup @in(Type c) => new(c);
            public Lookup dropLookupMode(int m) => this;
            public Type findClass(string n) => Refl.forName(n, false);
            public Type accessClass(Type c) => c;
            public Type ensureInitialized(Type c) { RuntimeHelpers.RunClassConstructor(c.TypeHandle); return c; }
            public MethodHandle findStatic(Type c, string n, MethodType t) => Rt.Invoke.Method(c, n, t, true, false);
            public MethodHandle findVirtual(Type c, string n, MethodType t) => c == typeof(MethodHandle) ? new(t.insertParameterTypes(0, new[] { c }), a => ((MethodHandle)a[0]!).Call(a[1..])) : Rt.Invoke.Method(c, n, t, false, false);
            public MethodHandle findSpecial(Type c, string n, MethodType t, Type caller) => Rt.Invoke.Method(c, n, t, false, true);
            public MethodHandle findConstructor(Type c, MethodType t) => Rt.Invoke.Ctor(c, t);
            public MethodHandle unreflect(java.lang.reflect.Method m) => Rt.Invoke.OfMM(m.M, false);
            public MethodHandle unreflectSpecial(java.lang.reflect.Method m, Type c) => Rt.Invoke.OfMM(m.M, true);
            public MethodHandle unreflectConstructor(java.lang.reflect.Constructor c) => Rt.Invoke.Ctor(c.getDeclaringClass(), new MethodType(typeof(Refl.PVoid), c.getParameterTypes()));
            public MethodHandle unreflectGetter(java.lang.reflect.Field f) => Get(f);
            public MethodHandle unreflectSetter(java.lang.reflect.Field f) => Set(f);
            public VarHandle unreflectVarHandle(java.lang.reflect.Field f) => VarHandle.OfField(f);
            static java.lang.reflect.Field F(Type c, string n) { try { return Rt.JClass.getDeclaredField(c, n); } catch (java.lang.NoSuchFieldException) when (c.BaseType is { } b && b != typeof(object)) { return F(b, n); } }
            static MethodHandle Get(java.lang.reflect.Field f) { f.setAccessible(true); return (f.getModifiers() & 8) != 0 ? new(new MethodType(f.getType(), Type.EmptyTypes), _ => f.get(null)) : new(new MethodType(f.getType(), new[] { f.getDeclaringClass() }), a => f.get(a[0])); }
            static MethodHandle Set(java.lang.reflect.Field f) { f.setAccessible(true); return (f.getModifiers() & 8) != 0 ? new(new MethodType(typeof(Refl.PVoid), new[] { f.getType() }), a => { f.set(null, a[0]); return null; }) : new(new MethodType(typeof(Refl.PVoid), new[] { f.getDeclaringClass(), f.getType() }), a => { f.set(a[0], a[1]); return null; }); }
            public MethodHandle findGetter(Type c, string n, Type t) => Get(F(c, n));
            public MethodHandle findStaticGetter(Type c, string n, Type t) => Get(F(c, n));
            public MethodHandle findSetter(Type c, string n, Type t) => Set(F(c, n));
            public MethodHandle findStaticSetter(Type c, string n, Type t) => Set(F(c, n));
            public VarHandle findVarHandle(Type c, string n, Type t) => VarHandle.OfField(F(c, n));
            public VarHandle findStaticVarHandle(Type c, string n, Type t) => VarHandle.OfField(F(c, n));
            public string toString() => Rt.JClass.getName(_c); public override string ToString() => toString();
        }
        sealed class ByteView(Type v, bool big) : VarHandle(v)
        {
            internal override object? Op(int op, object?[] a)
            {
                var s = new Span<byte>((byte[])a[0]!); int i = (int)a[1]!; int n = VT == typeof(Refl.PLong) || VT == typeof(Refl.PDouble) ? 8 : VT == typeof(Refl.PInt) || VT == typeof(Refl.PFloat) ? 4 : 2;
                if (i < 0 || i > s.Length - n) throw new java.lang.IndexOutOfBoundsException("Index " + i + " out of bounds for length " + (s.Length - n + 1));
                s = s.Slice(i, n);
                if (op is Get or GetVolatile)
                {
                    long r = 0; for (int k = 0; k < n; k++) r = (r << 8) | s[big ? k : n - 1 - k];
                    return VT == typeof(Refl.PLong) ? r : VT == typeof(Refl.PInt) ? (object)(int)r : VT == typeof(Refl.PShort) ? (object)(short)r : VT == typeof(Refl.PChar) ? (object)(char)r : VT == typeof(Refl.PDouble) ? (object)BitConverter.Int64BitsToDouble(r) : BitConverter.Int32BitsToSingle((int)r);
                }
                if (op is Set or SetVolatile)
                {
                    long x = a[2] switch { long l => l, int l => l, short l => l, char l => l, sbyte l => l, double d => BitConverter.DoubleToInt64Bits(d), float f => BitConverter.SingleToInt32Bits(f), _ => 0 };
                    for (int k = 0; k < n; k++) { s[big ? n - 1 - k : k] = (byte)x; x >>= 8; }
                    return null;
                }
                throw new java.lang.UnsupportedOperationException();
            }
        }
    }

    public abstract class VarHandle
    {
        internal const int Get = 0, GetVolatile = 1, Set = 2, SetVolatile = 3, Cas = 4, Cae = 5, Gas = 6, Gaa = 7, Gor = 8, Gand = 9, Gxor = 10;
        internal readonly Type VT;   // variable type (Java Class)
        internal VarHandle(Type vt) { VT = vt; }
        public Type varType() => VT;
        public VarHandle withInvokeExactBehavior() => this;
        public VarHandle withInvokeBehavior() => this;
        public static void fullFence() => Interlocked.MemoryBarrier();
        public static void acquireFence() => Interlocked.MemoryBarrier();
        public static void releaseFence() => Interlocked.MemoryBarrier();
        public static void loadLoadFence() => Interlocked.MemoryBarrier();
        public static void storeStoreFence() => Interlocked.MemoryBarrier();
        internal abstract object? Op(int op, object?[] a);
        /// access mode method name -> operation; -1 = not a polymorphic method
        internal static int Mode(string n) => n switch
        {
            "get" => Get, "getVolatile" or "getAcquire" or "getOpaque" => GetVolatile, "set" => Set, "setVolatile" or "setRelease" or "setOpaque" => SetVolatile,
            "compareAndSet" or "weakCompareAndSet" or "weakCompareAndSetPlain" or "weakCompareAndSetAcquire" or "weakCompareAndSetRelease" => Cas,
            "compareAndExchange" or "compareAndExchangeAcquire" or "compareAndExchangeRelease" => Cae,
            "getAndSet" or "getAndSetAcquire" or "getAndSetRelease" => Gas, "getAndAdd" or "getAndAddAcquire" or "getAndAddRelease" => Gaa,
            _ when n.StartsWith("getAndBitwiseOr", StringComparison.Ordinal) => Gor, _ when n.StartsWith("getAndBitwiseAnd", StringComparison.Ordinal) => Gand, _ when n.StartsWith("getAndBitwiseXor", StringComparison.Ordinal) => Gxor,
            _ => -1,
        };
        internal static VarHandle OfField(java.lang.reflect.Field f)
        {
            bool st = (f.getModifiers() & 8) != 0;
            if (st) RuntimeHelpers.RunClassConstructor(f.getDeclaringClass().TypeHandle);
            return new Ref(f.getType(), f.F.Info.FieldType, st ? Rt.Mem.StaticBase(f.F.Info) : null, st ? 0 : Rt.Mem.Offset(f.F.Info), false);
        }
        internal static VarHandle OfArray(Type arr) => new Ref(Rt.JClass.getComponentType(arr)!, arr.GetElementType()!, null, 0, true);

        /// a field or an array element, accessed through a managed reference
        internal sealed class Ref(Type vt, Type net, object? sbase, long off, bool arr) : VarHandle(vt)
        {
            static object? RefVal<T>(ref T r, int op, object?[] a, int k) where T : class
            {
                switch (op)
                {
                    case Get: return r; case GetVolatile: return Volatile.Read(ref r);
                    case Set: r = Unsafe.As<T>(a[k])!; return null; case SetVolatile: Volatile.Write(ref r, Unsafe.As<T>(a[k])!); Interlocked.MemoryBarrier(); return null;
                    case Cas: return ReferenceEquals(Interlocked.CompareExchange(ref r, Unsafe.As<T>(a[k + 1])!, Unsafe.As<T>(a[k])!), a[k]);
                    case Cae: return Interlocked.CompareExchange(ref r, Unsafe.As<T>(a[k + 1])!, Unsafe.As<T>(a[k])!);
                    case Gas: return Interlocked.Exchange(ref r, Unsafe.As<T>(a[k])!);
                }
                throw new java.lang.UnsupportedOperationException();
            }
            static object? Num<T>(ref T r, int op, object?[] a, int k, Func<T, T, T> add, Func<T, T, T> or, Func<T, T, T> and, Func<T, T, T> xor) where T : struct
            {
                switch (op)
                {
                    case Get: return r; case GetVolatile: { var v = r; Interlocked.MemoryBarrier(); return v; }
                    case Set: r = (T)a[k]!; return null; case SetVolatile: Interlocked.MemoryBarrier(); r = (T)a[k]!; Interlocked.MemoryBarrier(); return null;
                    case Cas: { var e = (T)a[k]!; return EqualityComparer<T>.Default.Equals(Atomic.Cas(ref r, (T)a[k + 1]!, e), e); }
                    case Cae: return Atomic.Cas(ref r, (T)a[k + 1]!, (T)a[k]!);
                    case Gas: return Atomic.Swap(ref r, (T)a[k]!);
                }
                var x = (T)a[k]!; var f = op switch { Gaa => add, Gor => or, Gand => and, _ => xor };
                while (true) { var o = r; if (EqualityComparer<T>.Default.Equals(Atomic.Cas(ref r, f(o, x), o), o)) return o; }
            }
            internal override object? Op(int op, object?[] a)
            {
                int k; ref byte r = ref Unsafe.NullRef<byte>();
                if (sbase is not null) { r = ref Rt.Mem.At(sbase, 0); k = 0; }
                else if (arr) { var x = (Array)Rt.Nn(a[0])!; int i = (int)a[1]!; if ((uint)i >= (uint)x.Length) throw new java.lang.ArrayIndexOutOfBoundsException("Index " + i + " out of bounds for length " + x.Length); r = ref Rt.Mem.At(x, Rt.Mem.ArrayBase + (long)i * Rt.Mem.Scale(net)); k = 2; }
                else { r = ref Rt.Mem.At(Rt.Nn(a[0])!, off); k = 1; }
                for (int i = k; i < a.Length; i++) a[i] = Rt.Invoke.Conv(a[i], VT);
                if (!net.IsValueType) return RefVal(ref Unsafe.As<byte, object>(ref r), op, a, k);
                if (net == typeof(int)) return Num(ref Unsafe.As<byte, int>(ref r), op, a, k, (x, y) => x + y, (x, y) => x | y, (x, y) => x & y, (x, y) => x ^ y);
                if (net == typeof(long)) return Num(ref Unsafe.As<byte, long>(ref r), op, a, k, (x, y) => x + y, (x, y) => x | y, (x, y) => x & y, (x, y) => x ^ y);
                if (net == typeof(bool)) return Num(ref Unsafe.As<byte, bool>(ref r), op, a, k, null!, (x, y) => x | y, (x, y) => x & y, (x, y) => x ^ y);
                if (net == typeof(sbyte)) return Num(ref Unsafe.As<byte, sbyte>(ref r), op, a, k, (x, y) => (sbyte)(x + y), (x, y) => (sbyte)(x | y), (x, y) => (sbyte)(x & y), (x, y) => (sbyte)(x ^ y));
                if (net == typeof(short)) return Num(ref Unsafe.As<byte, short>(ref r), op, a, k, (x, y) => (short)(x + y), (x, y) => (short)(x | y), (x, y) => (short)(x & y), (x, y) => (short)(x ^ y));
                if (net == typeof(char)) return Num(ref Unsafe.As<byte, char>(ref r), op, a, k, (x, y) => (char)(x + y), (x, y) => (char)(x | y), (x, y) => (char)(x & y), (x, y) => (char)(x ^ y));
                if (net == typeof(double)) return Num(ref Unsafe.As<byte, double>(ref r), op, a, k, (x, y) => x + y, null!, null!, null!);
                return Num(ref Unsafe.As<byte, float>(ref r), op, a, k, (x, y) => x + y, null!, null!, null!);
            }
        }
    }
}

namespace J2Net
{
    using java.lang.invoke;

    public static partial class Rt
    {
        /// raw access to object memory: field offsets are relative to the object's first field, array data starts at ArrayBase
        public static unsafe class Mem
        {
            sealed class Raw { public byte Data; }
            // native AOT: the class's own $j2n$ref (Translator.EmitFieldRef), or for Thread the core's
            public delegate ref byte RefOf(object? o, string name);
            static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, RefOf> _acc = new();
            public static void Register(RuntimeTypeHandle t, RefOf r) => _acc.TryAdd(Type.GetTypeFromHandle(t)!, r);
            static RefOf Accessor(Type t) => t == typeof(java.lang.Thread) ? java.lang.Thread.FieldRef
                : _acc.TryGetValue(t, out var a) ? a : throw new java.lang.UnsupportedOperationException("no field accessor in " + t.FullName);
            static long AotOffset(FieldInfo f) => AotOffset(f.DeclaringType!, f.Name);
            /// by name only: the field itself may have no reflection metadata after trimming
            internal static long AotOffset(Type t, string name)
            {
                var r = Accessor(t); var o = new object();
                while (true)
                {
                    long a = (long)(nint)Unsafe.ByteOffset(ref Unsafe.As<Raw>(o).Data, ref r(o, name)), b = (long)(nint)Unsafe.ByteOffset(ref Unsafe.As<Raw>(o).Data, ref r(o, name));
                    if (a == b) return a;
                }
            }
            public const long ArrayBase = 8;
            sealed class SBase { public required Get G; }
            delegate ref byte Get();
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static ref byte At(object? o, long off)
            {
                if (o is null) return ref Unsafe.AsRef<byte>((void*)off);
                if (o.GetType() == typeof(SBase)) return ref Unsafe.As<SBase>(o).G();
                return ref Unsafe.AddByteOffset(ref Unsafe.As<Raw>(o).Data, (nint)off);
            }
            public static int Scale(Type e) => !e.IsValueType ? IntPtr.Size : e == typeof(long) || e == typeof(double) ? 8 : e == typeof(int) || e == typeof(float) ? 4 : e == typeof(short) || e == typeof(char) ? 2 : 1;
            static readonly System.Collections.Concurrent.ConcurrentDictionary<FieldInfo, object> _bases = new();
            static readonly System.Collections.Concurrent.ConcurrentDictionary<FieldInfo, long> _offs = new();
            public static object StaticBase(FieldInfo f) => _bases.GetOrAdd(f, f0 =>
            {
                if (!RuntimeFeature.IsDynamicCodeSupported) { var acc = Accessor(f0.DeclaringType!); return new SBase { G = () => ref acc(null, f0.Name) }; }
                var dm = new DynamicMethod("sref", typeof(byte).MakeByRefType(), Type.EmptyTypes, typeof(Mem).Module, true);
                var il = dm.GetILGenerator(); il.Emit(OpCodes.Ldsflda, f0); il.Emit(OpCodes.Ret);
                return new SBase { G = dm.CreateDelegate<Get>() };
            });
            public static long Offset(FieldInfo f) => _offs.GetOrAdd(f, f0 =>
            {
                if (!RuntimeFeature.IsDynamicCodeSupported) return AotOffset(f0);
                var dm = new DynamicMethod("off", typeof(long), new[] { typeof(object) }, typeof(Mem).Module, true);
                var il = dm.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldflda, f0); il.Emit(OpCodes.Conv_U);
                il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldflda, typeof(Raw).GetField("Data")!); il.Emit(OpCodes.Conv_U); il.Emit(OpCodes.Sub); il.Emit(OpCodes.Conv_I8); il.Emit(OpCodes.Ret);
                // only the address is computed, nothing is read: any object will do
                var fn = dm.CreateDelegate<Func<object, long>>(); var o = new object();
                while (true) { long a = fn(o), b = fn(o); if (a == b) return a; }   // a GC between the two loads could move the object
            });
        }

        public static class Invoke
        {
            public static Type Box(Type t) => Refl.Prims.TryGetValue(t, out var p) ? p.net : t;
            public static Type Unbox(Type t) { foreach (var (k, v) in Refl.Prims) if (v.net == t) return k; return t; }
            public static object? Default(Type t) => t == typeof(Refl.PVoid) || !Refl.Prims.TryGetValue(t, out var p) ? null : Activator.CreateInstance(p.net);
            /// value of a call argument as the parameter's Java class (primitive widening; references unchanged)
            public static object? Conv(object? v, Type t)
            {
                if (v is null || !Refl.Prims.TryGetValue(t, out var p) || p.net == v.GetType() || p.net == typeof(void)) return v;
                if (p.net == typeof(bool) || v is bool) throw new WrongMethodTypeException(JClass.getName(v.GetType()) + " -> " + p.name);
                if (v is char c) v = (int)c;
                if (p.net == typeof(int)) return JNumber.intValue(v); if (p.net == typeof(long)) return JNumber.longValue(v); if (p.net == typeof(double)) return JNumber.doubleValue(v); if (p.net == typeof(float)) return JNumber.floatValue(v);
                if (p.net == typeof(short)) return JNumber.shortValue(v); if (p.net == typeof(sbyte)) return JNumber.byteValue(v); return (char)JNumber.intValue(v);
            }
            public static object Collect(object?[] a, int from, Type arr)
            {
                var r = Array.CreateInstance(arr.GetElementType()!, a.Length - from); var ct = JClass.getComponentType(arr)!;
                for (int i = from; i < a.Length; i++) r.SetValue(Conv(a[i], ct), i - from);
                return r;
            }
            public static MethodType TypeOf(string d, Assembly? loader)
            {
                var ps = new List<Type>(); int i = 1;
                string One() { int s = i; while (d[i] == '[') i++; if (d[i] == 'L') i = d.IndexOf(';', i); i++; return d[s..i]; }
                while (d[i] != ')') ps.Add(Refl.ClassOfDescPublic(One(), loader));
                i++;
                return new MethodType(Refl.ClassOfDescPublic(One(), loader), ps.ToArray());
            }
            internal static MethodHandle OfMM(Refl.MM m, bool special)
            {
                bool st = (m.Acc & 8) != 0; var t = new MethodType(m.Ret, st ? m.Params : m.Params.Prepend(m.Owner).ToArray());
                var target = (MethodInfo)m.Target!; bool recv = m.Recv;
                var inv = special && target.IsVirtual && !target.IsAbstract ? NonVirtual(target) : null;
                return new MethodHandle(t, a =>
                {
                    if (!st) Nn(a[0]);
                    if (inv is not null) return inv(a[0]!, a[1..]);
                    try { return st || recv ? target.Invoke(null, a) : target.Invoke(a[0], a[1..]); }
                    catch (TargetInvocationException e) when (e.InnerException is not null) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(e.InnerException); throw; }
                }) { Target = target, Name = m.Name, VarArity = (m.Acc & 0x80) != 0 };
            }
            static Func<object, object?[], object?> NonVirtual(MethodInfo m)
            {
                if (!RuntimeFeature.IsDynamicCodeSupported)   // only where nothing overrides the method for this object
                    return (o, a) => o.GetType() == m.DeclaringType ? m.Invoke(o, a) : throw new java.lang.UnsupportedOperationException("a method handle for super." + m.Name + "() needs code generation at run time, which this application does not have (native AOT). See docs/AOT.md of J2Net.");
                var ps = m.GetParameters();
                var dm = new DynamicMethod("nv", typeof(object), new[] { typeof(object), typeof(object[]) }, typeof(Rt).Module, true); var il = dm.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Castclass, m.DeclaringType!);
                for (int i = 0; i < ps.Length; i++) { il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldc_I4, i); il.Emit(OpCodes.Ldelem_Ref); il.Emit(OpCodes.Unbox_Any, ps[i].ParameterType); }
                il.Emit(OpCodes.Call, m); if (m.ReturnType == typeof(void)) il.Emit(OpCodes.Ldnull); else if (m.ReturnType.IsValueType) il.Emit(OpCodes.Box, m.ReturnType); il.Emit(OpCodes.Ret);
                return dm.CreateDelegate<Func<object, object?[], object?>>();
            }
            public static MethodHandle Method(Type c, string n, MethodType t, bool isStatic, bool special)
            {
                var want = t.toMethodDescriptorString();
                if (Refl.FindMM(c, n, want, isStatic) is { } m) return OfMM(m, special);
                // a core class with static helpers (String, Integer, Object ...)
                if (Host.CoreMethod(c, n, t.P.Select(Net).ToArray(), isStatic) is { } h)
                    return new MethodHandle(isStatic ? t : t.insertParameterTypes(0, new[] { c }), a => { try { return h.Invoke(null, a); } catch (TargetInvocationException e) when (e.InnerException is not null) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(e.InnerException); throw; } }) { Target = h, Name = n };
                throw new java.lang.NoSuchMethodException("no such method: " + JClass.getName(c) + "." + n + t + (isStatic ? "/invokeStatic" : "/invokeVirtual"));
            }
            internal static Type Net(Type t) => Refl.Prims.TryGetValue(t, out var p) ? p.net : t.IsPrimitive ? typeof(object) : t;
            public static MethodHandle Ctor(Type c, MethodType t)
            {
                var k = JClass.getDeclaredConstructor(c, t.P); k.setAccessible(true);
                return new MethodHandle(t.changeReturnType(c), a => { try { return k.newInstance(a); } catch (java.lang.reflect.InvocationTargetException e) { throw e.getTargetException()!; } }) { VarArity = k.isVarArgs() };
            }
            // ---- translator entry points
            public static MethodHandles.Lookup LookupFor(Type caller) => new(caller);
            public static object? Vh(VarHandle h, int op, object?[] a) => ((VarHandle)Nn(h)!).Op(op, a);
            public static object? Mh(MethodHandle h, object?[] a) => ((MethodHandle)Nn(h)!).Call(a);
            public static object? Ret(object? v, Type t) => Conv(v, t);
            /// ldc MethodType / MethodHandle (kind = JVMS reference_kind)
            public static MethodType LdcType(string desc, Type site) => TypeOf(desc, site.Assembly);
            public static MethodHandle LdcHandle(int kind, Type owner, string name, string desc, Type site)
            {
                var l = MethodHandles.lookup();
                if (kind <= 4) { var ft = Refl.ClassOfDescPublic(desc, site.Assembly); return kind switch { 1 => l.findGetter(owner, name, ft), 2 => l.findStaticGetter(owner, name, ft), 3 => l.findSetter(owner, name, ft), _ => l.findStaticSetter(owner, name, ft) }; }
                var t = TypeOf(desc, site.Assembly);
                return kind switch { 6 => l.findStatic(owner, name, t), 8 => l.findConstructor(owner, t), 7 => l.findSpecial(owner, name, t, site), _ => l.findVirtual(owner, name, t) };
            }
            /// generic invokedynamic: run the bootstrap method once, the call site's target handles every call
            public static CallSite Bootstrap(MethodHandle bsm, Type site, string name, string desc, object?[] args)
            {
                var r = bsm.Call(new object?[] { MethodHandles.privateLookupIn(site, null!), name, TypeOf(desc, site.Assembly) }.Concat(args).ToArray());
                return r as CallSite ?? throw new java.lang.ClassCastException("bootstrap method result is not a CallSite");
            }
            public static object? Condy(MethodHandle bsm, Type site, string name, string desc, object?[] args) => bsm.Call(new object?[] { MethodHandles.privateLookupIn(site, null!), name, Refl.ClassOfDescPublic(desc, site.Assembly) }.Concat(args).ToArray());
            public static object? Site(CallSite s, object?[] a) => s.getTarget().Call(a);
        }
    }
}
