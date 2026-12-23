using System.Runtime.CompilerServices;
// java.lang.reflect generics (enough for libraries such as Gson: TypeToken, ReflectiveTypeAdapterFactory, records).
// java.lang.reflect.Type / GenericDeclaration map to 'object' (a Class is a System.Type, which cannot implement a Java interface);
// instanceof/checkcast go through Rt.InstOf, Type.getTypeName through Rt.JReflType. ParameterizedType / TypeVariable /
// WildcardType / GenericArrayType are real interfaces, implemented here (JDK sun.reflect.generics semantics: equals/hashCode/
// toString of ParameterizedTypeImpl etc.) and by translated classes (Gson's own impls).
// Generic signatures (class, field, method, record component) are recorded by the Translator in the class metadata.
using System.Reflection;
using System.Text;
using J2Net;

namespace java.lang.reflect
{
    public interface ParameterizedType { object[] getActualTypeArguments(); object getRawType(); object? getOwnerType(); }
    public interface GenericArrayType { object getGenericComponentType(); }
    public interface WildcardType { object[] getUpperBounds(); object[] getLowerBounds(); }
    public interface TypeVariable { object[] getBounds(); object getGenericDeclaration(); string getName(); }

    public sealed class RecordComponent
    {
        internal readonly Type Owner; internal readonly string Name, Desc; internal readonly string? Sig;
        internal RecordComponent(Type owner, string name, string desc, string? sig) { Owner = owner; Name = name; Desc = desc; Sig = sig; }
        public string getName() => Name;
        public Type getType() => Rt.Refl.ClassOfDescPublic(Desc, Owner.Assembly);
        public object getGenericType() => Sig is null ? getType() : Rt.Generic.Parse(Sig, Owner, null);
        public string? getGenericSignature() => Sig;
        public Method getAccessor() => Rt.Refl.getDeclaredMethod(Owner, Name, System.Array.Empty<Type>());
        public Type getDeclaringRecord() => Owner;
        public object? getAnnotation(Type t) => null;
        public override string ToString() => Rt.JClass.getTypeName(getType()) + " " + Name;
        public string toString() => ToString();
    }

    public sealed partial class Field
    {
        public object getGenericType() => Rt.Refl.MemberSig(F.Owner, "f:" + F.Name) is { } sig ? Rt.Generic.Parse(sig, F.Owner, null) : getType();
        public string toGenericString() => Rt.JReflType.getTypeName(getGenericType()) + " " + Rt.JClass.getTypeName(F.Owner) + "." + F.Name;
    }
    public sealed partial class Method
    {
        public object getGenericReturnType() => Rt.Refl.MemberSig(M.Owner, M.Name + M.Desc) is { } sig ? Rt.Generic.MethodTypes(sig, M.Owner, this).Ret : getReturnType();
        public object[] getGenericParameterTypes() => Rt.Refl.MemberSig(M.Owner, M.Name + M.Desc) is { } sig ? Rt.Generic.MethodTypes(sig, M.Owner, this).Ps : getParameterTypes();
        public TypeVariable[] getTypeParameters() => Rt.Refl.MemberSig(M.Owner, M.Name + M.Desc) is { } sig ? Rt.Generic.TypeParams(sig, M.Owner, this).Cast<TypeVariable>().ToArray() : System.Array.Empty<TypeVariable>();
    }
    public sealed partial class Constructor
    {
        public object[] getGenericParameterTypes() => Rt.Refl.MemberSig(M.Owner, M.Name + M.Desc) is { } sig ? Rt.Generic.MethodTypes(sig, M.Owner, this).Ps : getParameterTypes();
    }
}

namespace java.lang.annotation
{
    public interface Annotation { Type annotationType(); }
}

namespace J2Net
{
    using java.lang.reflect;

    public static partial class Rt
    {
        /// static helpers for java.lang.reflect.Type (receiver: a Class or a generic type object)
        public static class JReflType
        {
            public static string getTypeName(object t) => Nn(t) is Type c ? JClass.getTypeName(c) : Str(t);
        }

        public static partial class Refl
        {
            public sealed class ClassExtra
            {
                public string? Sig; public string Kind = ""; public string? Outer;
                public List<(string Key, string Sig)> MemberSigs = new(); public List<(string Name, string Desc, string? Sig)>? Rec;
                internal Dictionary<string, string>? SigByKey; public Dictionary<string, byte[]> Ann = new();
            }
            static readonly Dictionary<Type, ClassExtra> _extra = new();
            public static void RegisterExtra(Type t, ClassExtra x) { x.SigByKey = x.MemberSigs.GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Sig); lock (_extra) _extra[t] = x; }
            internal static ClassExtra? Extra(Type t) { lock (_extra) if (_extra.TryGetValue(t, out var x)) return x; if (Known(t) is null) return null; lock (_extra) return _extra.TryGetValue(t, out var y) ? y : null; }
            internal static string? MemberSig(Type t, string key) => Extra(t)?.SigByKey?.TryGetValue(key, out var s) == true ? s : null;
            public static Type ClassOfDescPublic(string d, Assembly? loader) => ClassOfDesc(d, loader);
            /// a class by Java internal name, seen from a translated assembly (its own classes first)
            internal static Type ClassFromLoader(string internalName, Assembly? loader) => ClassOfDesc("L" + internalName + ";", loader);
        }

        public static partial class JClass
        {
            public static object? getGenericSuperclass(Type t)
            {
                if (t.IsInterface || t.IsPrimitive && !Jdk.On || t == typeof(object) || t.IsArray || Refl.IsPrimitiveClass(t)) return t.IsArray ? typeof(object) : null;
                if (Refl.SigOf(t) is { } sig) return Generic.ClassSig(sig, t).Super;
                return getSuperclass(t);
            }
            public static object[] getGenericInterfaces(Type t)
            {
                if (Refl.SigOf(t) is { } sig) return Generic.ClassSig(sig, t).Itfs;
                return getInterfaces(t).Cast<object>().ToArray();
            }
            public static TypeVariable[] getTypeParameters(Type t) => Refl.SigOf(t) is { } sig ? Generic.TypeParams(sig, t, t).Cast<TypeVariable>().ToArray() : System.Array.Empty<TypeVariable>();
            public static bool isAnonymousClass(Type t) => Refl.Extra(t)?.Kind == "a";
            public static bool isLocalClass(Type t) => Refl.Extra(t)?.Kind == "l";
            public static bool isMemberClass(Type t) => Refl.Extra(t) is { } x ? x.Kind == "m" : t.IsNested;
            public static bool isSynthetic(Type t) => (Refl.ClassModifiers(t) & 0x1000) != 0;
            public static bool isAnnotation(Type t) => t.IsInterface && (Refl.ClassModifiers(t) & 0x2000) != 0;
            public static bool isSealed(Type t) => false;
            public static bool isHidden(Type t) => false;
            public static Type? getEnclosingClass(Type t) => Refl.Extra(t) is { Outer: { } o } ? Refl.ClassFromLoader(o, t.Assembly) : t.DeclaringType;
            public static Type? getDeclaringClass(Type t) => Refl.Extra(t) is { } x ? (x.Kind == "m" && x.Outer is { } o ? Refl.ClassFromLoader(o, t.Assembly) : null) : t.DeclaringType;
            public static Type? getNestHost(Type t) { var h = t; while (getEnclosingClass(h) is { } e) h = e; return h; }
            public static java.lang.reflect.RecordComponent[]? getRecordComponents(Type t)
            {
                if (!isRecord(t)) return null;
                return (Refl.Extra(t)?.Rec ?? new()).Select(r => new java.lang.reflect.RecordComponent(t, r.Name, r.Desc, r.Sig)).ToArray();
            }
            public static object? getAnnotation(Type t, Type a) => Annotations.Find(Annotations.OfClass(t, true), a);
            public static object? getDeclaredAnnotation(Type t, Type a) => Annotations.Find(Annotations.OfClass(t, false), a);
            public static bool isAnnotationPresent(Type t, Type a) => getAnnotation(t, a) is not null;
            public static object[] getAnnotations(Type t) => Annotations.Arr(Annotations.OfClass(t, true));
            public static object[] getDeclaredAnnotations(Type t) => Annotations.Arr(Annotations.OfClass(t, false));
            public static object[] getAnnotationsByType(Type t, Type a) => Annotations.ByType(Annotations.OfClass(t, true), a);
            public static object[] getDeclaredAnnotationsByType(Type t, Type a) => Annotations.ByType(Annotations.OfClass(t, false), a);
            public static string? getGenericSignature(Type t) => Refl.Extra(t)?.Sig;
        }

        /// JVMS 4.7.9.1 signature parser -> Class / ParameterizedType / TypeVariable / WildcardType / GenericArrayType
        public static class Generic
        {
            sealed class P
            {
                public readonly string S; public int I; public readonly Type Ctx; public readonly object? Decl;
                public P(string s, Type ctx, object? decl) { S = s; Ctx = ctx; Decl = decl; }
                public char C => S[I];
            }

            public static object Parse(string sig, Type ctx, object? decl) { var p = new P(sig, ctx, decl); return FieldType(p); }

            public static (object Super, object[] Itfs) ClassSig(string sig, Type ctx)
            {
                var p = new P(sig, ctx, ctx);
                if (p.C == '<') SkipTypeParams(p);
                var sup = FieldType(p);
                var itfs = new List<object>();
                while (p.I < p.S.Length) itfs.Add(FieldType(p));
                return (sup, itfs.ToArray());
            }

            public static (object[] Ps, object Ret) MethodTypes(string sig, Type ctx, object decl)
            {
                var p = new P(sig, ctx, decl);
                if (p.C == '<') SkipTypeParams(p);
                p.I++;   // (
                var ps = new List<object>();
                while (p.C != ')') ps.Add(FieldType(p));
                p.I++;
                var r = p.C == 'V' ? (object)typeof(Refl.PVoid) : FieldType(p);
                return (ps.ToArray(), r);
            }

            /// type parameters of a class or method signature
            public static object[] TypeParams(string sig, Type ctx, object decl)
            {
                if (!sig.StartsWith('<')) return System.Array.Empty<object>();
                var res = new List<object>();
                int i = 1;
                while (sig[i] != '>')
                {
                    int c = sig.IndexOf(':', i); var name = sig[i..c];
                    int start = c; i = c;
                    // class bound (may be empty) then interface bounds, each introduced by ':'
                    var bounds = new List<string>();
                    while (sig[i] == ':')
                    {
                        i++;
                        if (sig[i] == ':' ) continue;   // empty class bound
                        int b = i; i = SkipType(sig, i); bounds.Add(sig[b..i]);
                    }
                    res.Add(new TypeVariableImpl(name, decl, ctx, bounds));
                    _ = start;
                }
                return res.ToArray();
            }

            static void SkipTypeParams(P p) { int depth = 0; do { if (p.C == '<') depth++; else if (p.C == '>') depth--; p.I++; } while (depth > 0); }

            static int SkipType(string s, int i)
            {
                switch (s[i])
                {
                    case 'L': { int depth = 0; while (true) { char c = s[i++]; if (c == '<') depth++; else if (c == '>') depth--; else if (c == ';' && depth == 0) return i; } }
                    case 'T': return s.IndexOf(';', i) + 1;
                    case '[': return SkipType(s, i + 1);
                    default: return i + 1;
                }
            }

            static object FieldType(P p)
            {
                char c = p.S[p.I];
                switch (c)
                {
                    case 'L': return ClassType(p);
                    case 'T':
                    {
                        int e = p.S.IndexOf(';', p.I); var name = p.S[(p.I + 1)..e]; p.I = e + 1;
                        return ResolveVar(name, p);
                    }
                    case '[':
                    {
                        p.I++;
                        var comp = FieldType(p);
                        if (comp is Type ct) return ct == typeof(object) || !Refl.IsPrimitiveClass(ct) ? Refl.ClassOfDescPublic("[" + Refl.DescOf(ct), p.Ctx.Assembly) : Refl.ClassOfDescPublic("[" + Refl.DescOf(ct), null);
                        return new GenericArrayTypeImpl(comp);
                    }
                    default:
                        p.I++;
                        return Refl.ClassOfDescPublic(c.ToString(), null);
                }
            }

            static object ClassType(P p)
            {
                p.I++;   // L
                object? owner = null; var name = new StringBuilder();
                while (true)
                {
                    char c = p.S[p.I];
                    if (c == '<' || c == ';' || c == '.')
                    {
                        var raw = Refl.ClassFromLoader(name.ToString(), p.Ctx.Assembly);
                        object cur = raw;
                        if (c == '<')
                        {
                            p.I++;
                            var args = new List<object>();
                            while (p.S[p.I] != '>')
                            {
                                char a = p.S[p.I];
                                if (a == '*') { p.I++; args.Add(new WildcardTypeImpl(new object[] { typeof(object) }, System.Array.Empty<object>())); }
                                else if (a == '+') { p.I++; args.Add(new WildcardTypeImpl(new[] { FieldType(p) }, System.Array.Empty<object>())); }
                                else if (a == '-') { p.I++; args.Add(new WildcardTypeImpl(new object[] { typeof(object) }, new[] { FieldType(p) })); }
                                else args.Add(FieldType(p));
                            }
                            p.I++;   // >
                            cur = new ParameterizedTypeImpl(raw, args.ToArray(), owner ?? (JClass.getDeclaringClass(raw) is { } d ? d : null));
                            c = p.S[p.I];
                        }
                        else if (owner is not null) cur = new ParameterizedTypeImpl(raw, System.Array.Empty<object>(), owner);
                        if (c == ';') { p.I++; return cur; }
                        // '.': inner class of a parameterized owner
                        p.I++; owner = cur; name.Append('$');
                        continue;
                    }
                    name.Append(c); p.I++;
                }
            }

            static object ResolveVar(string name, P p)
            {
                // the declaration (method, then class, then enclosing classes) that declares the variable
                if (p.Decl is Method m && m.getTypeParameters().OfType<TypeVariableImpl>().FirstOrDefault(v => v.Name == name) is { } mv) return mv;
                for (Type? t = p.Ctx; t is not null; t = JClass.getEnclosingClass(t))
                    if (Refl.SigOf(t) is { } s && TypeParams(s, t, t).OfType<TypeVariableImpl>().FirstOrDefault(v => v.Name == name) is { } cv) return cv;
                return new TypeVariableImpl(name, p.Ctx, p.Ctx, new List<string>());
            }
        }

        internal static string TypeName(object t) => t is Type c ? JClass.getTypeName(c) : Str(t);
        static bool TEq(object? a, object? b) => a is Type || b is Type ? ReferenceEquals(a, b) : Equals(a, b);
        static int THash(object? a) => a is null ? 0 : a is Type c ? JClass.hashCode(c) : a.GetHashCode();
        static bool ArrEq(object[] a, object[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (!TEq(a[i], b[i])) return false; return true; }
        static int ArrHash(object[] a) { int h = 1; unchecked { foreach (var x in a) h = 31 * h + THash(x); } return h; }

        /// JDK: sun.reflect.generics.reflectiveObjects.ParameterizedTypeImpl
        public sealed class ParameterizedTypeImpl : ParameterizedType
        {
            readonly Type _raw; readonly object[] _args; readonly object? _owner;
            public ParameterizedTypeImpl(Type raw, object[] args, object? owner) { _raw = raw; _args = args; _owner = owner; }
            public object[] getActualTypeArguments() => (object[])_args.Clone();
            public object getRawType() => _raw;
            public object? getOwnerType() => _owner;
            public override bool Equals(object? o) => o is ParameterizedType pt && (ReferenceEquals(this, o) || TEq(_owner, pt.getOwnerType()) && TEq(_raw, pt.getRawType()) && ArrEq(_args, pt.getActualTypeArguments()));
            public override int GetHashCode() => ArrHash(_args) ^ THash(_owner) ^ THash(_raw);
            public override string ToString()
            {
                var sb = new StringBuilder();
                if (_owner is not null)
                {
                    sb.Append(TypeName(_owner)).Append('$');
                    sb.Append(_owner is ParameterizedTypeImpl op ? JClass.getName(_raw).Replace(JClass.getName((Type)op.getRawType()) + "$", "") : JClass.getSimpleName(_raw));
                }
                else sb.Append(JClass.getName(_raw));
                if (_args.Length > 0) sb.Append('<').Append(string.Join(", ", _args.Select(TypeName))).Append('>');
                return sb.ToString();
            }
            public string toString() => ToString();
            public string getTypeName() => ToString();
        }

        public sealed class TypeVariableImpl : TypeVariable
        {
            internal readonly string Name; readonly object _decl; readonly Type _ctx; readonly List<string> _bounds; object[]? _b;
            public TypeVariableImpl(string name, object decl, Type ctx, List<string> bounds) { Name = name; _decl = decl; _ctx = ctx; _bounds = bounds; }
            public object[] getBounds() => (object[])(_b ??= _bounds.Count == 0 ? new object[] { typeof(object) } : _bounds.Select(b => Generic.Parse(b, _ctx, _decl)).ToArray()).Clone();
            public object getGenericDeclaration() => _decl;
            public string getName() => Name;
            public override bool Equals(object? o) => o is TypeVariableImpl v && v.Name == Name && Equals(v._decl, _decl);
            public override int GetHashCode() => (_decl is Type t ? JClass.hashCode(t) : _decl.GetHashCode()) ^ JString.hashCode(Name);
            public override string ToString() => Name;
            public string toString() => Name;
            public string getTypeName() => Name;
        }

        public sealed class WildcardTypeImpl : WildcardType
        {
            readonly object[] _up, _lo;
            public WildcardTypeImpl(object[] up, object[] lo) { _up = up; _lo = lo; }
            public object[] getUpperBounds() => (object[])_up.Clone();
            public object[] getLowerBounds() => (object[])_lo.Clone();
            public override bool Equals(object? o) => o is WildcardType w && ArrEq(_lo, w.getLowerBounds()) && ArrEq(_up, w.getUpperBounds());
            public override int GetHashCode() => ArrHash(_lo) ^ ArrHash(_up);
            public override string ToString()
            {
                if (_lo.Length > 0) return "? super " + string.Join(" & ", _lo.Select(TypeName));
                if (_up.Length == 0 || _up.Length == 1 && ReferenceEquals(_up[0], typeof(object))) return "?";
                return "? extends " + string.Join(" & ", _up.Select(TypeName));
            }
            public string toString() => ToString();
            public string getTypeName() => ToString();
        }

        public sealed class GenericArrayTypeImpl : GenericArrayType
        {
            readonly object _comp;
            public GenericArrayTypeImpl(object comp) { _comp = comp; }
            public object getGenericComponentType() => _comp;
            public override bool Equals(object? o) => o is GenericArrayType g && TEq(_comp, g.getGenericComponentType());
            public override int GetHashCode() => THash(_comp);
            public override string ToString() => TypeName(_comp) + "[]";
            public string toString() => ToString();
            public string getTypeName() => ToString();
        }
    }
}

namespace J2Net
{
    public static partial class Rt
    {
        public static partial class Refl
        {
            static System.Reflection.Emit.ModuleBuilder? _missingMod;
            /// Class object of an absent class where no type can be generated: an identity and a name, nothing else
            sealed class AbsentType(string name) : TypeDelegator(typeof(void))
            {
                public override string FullName => name;
                public override string Name => name[(name.LastIndexOf('.') + 1)..];
                public override string? Namespace => name.LastIndexOf('.') is > 0 and var i ? name[..i] : null;
                public override Type UnderlyingSystemType => this;
                public override Type? BaseType => typeof(object);
                public override bool Equals(Type? o) => ReferenceEquals(this, o);
                public override bool Equals(object? o) => ReferenceEquals(this, o);
                public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
                protected override bool IsPrimitiveImpl() => false;
                public override bool IsAssignableFrom(Type? c) => ReferenceEquals(this, c);
                public override bool IsInstanceOfType(object? o) => false;
                public override string ToString() => name;
            }
            static readonly Dictionary<string, Type> _missing = new(StringComparer.Ordinal);
            /// Class object for 'ldc X.class' of a class neither the jar nor the host has: one empty public type per name (getName = the
            /// Java name), registered so Class.forName and getName see it; no instance can exist
            public static Type MissingClass(string internalName)
            {
                lock (_missing)
                {
                    if (_missing.TryGetValue(internalName, out var t)) return t;
                    if (!RuntimeFeature.IsDynamicCodeSupported) return _missing[internalName] = new AbsentType(internalName.Replace('/', '.'));   // native AOT
                    _missingMod ??= System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("j2net.missing"), System.Reflection.Emit.AssemblyBuilderAccess.Run).DefineDynamicModule("j2net.missing");
                    t = _missingMod.DefineType(internalName.Replace('/', '.'), TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed).CreateType();
                    Register(t, internalName, 0x0411, System.Array.Empty<(string, string, int, int)>(), System.Array.Empty<(string, string, int, int)>());
                    return _missing[internalName] = t;
                }
            }
        }
    }
}

namespace J2Net
{
    public static partial class Rt
    {
        public static partial class Refl
        {
            /// Java generic signatures of the shim's collection types (Gson resolves List<E> -> Collection<E> through
            /// getGenericInterfaces and the type parameters); getInterfaces of these types follows the signature (declared order)
            static readonly Dictionary<string, string> HostSigByName = new()
            {
                ["java.lang.Iterable"] = "<T:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.util.Collection"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/lang/Iterable<TE;>;",
                ["java.util.SequencedCollection"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Collection<TE;>;",
                ["java.util.List"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/SequencedCollection<TE;>;",
                ["java.util.Set"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Collection<TE;>;",
                ["java.util.SortedSet"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Set<TE;>;Ljava/util/SequencedCollection<TE;>;",
                ["java.util.NavigableSet"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/SortedSet<TE;>;",
                ["java.util.Queue"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Collection<TE;>;",
                ["java.util.Deque"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Queue<TE;>;Ljava/util/SequencedCollection<TE;>;",
                ["java.util.Map"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.util.Map+Entry"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.util.SortedMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Map<TK;TV;>;",
                ["java.util.NavigableMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/SortedMap<TK;TV;>;",
                ["java.util.concurrent.ConcurrentMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Map<TK;TV;>;",
                ["java.util.AbstractCollection"] = "<E:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Collection<TE;>;",
                ["java.util.AbstractList"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractCollection<TE;>;Ljava/util/List<TE;>;",
                ["java.util.AbstractSet"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractCollection<TE;>;Ljava/util/Set<TE;>;",
                ["java.util.AbstractMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/lang/Object;Ljava/util/Map<TK;TV;>;",
                ["java.util.ArrayList"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractList<TE;>;Ljava/util/List<TE;>;Ljava/util/RandomAccess;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.LinkedList"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractList<TE;>;Ljava/util/List<TE;>;Ljava/util/Deque<TE;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.ArrayDeque"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractCollection<TE;>;Ljava/util/Deque<TE;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.HashMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/util/AbstractMap<TK;TV;>;Ljava/util/Map<TK;TV;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.LinkedHashMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/util/HashMap<TK;TV;>;Ljava/util/Map<TK;TV;>;",
                ["java.util.HashSet"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractSet<TE;>;Ljava/util/Set<TE;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.LinkedHashSet"] = "<E:Ljava/lang/Object;>Ljava/util/HashSet<TE;>;Ljava/util/Set<TE;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.TreeMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/util/AbstractMap<TK;TV;>;Ljava/util/NavigableMap<TK;TV;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.TreeSet"] = "<E:Ljava/lang/Object;>Ljava/util/AbstractSet<TE;>;Ljava/util/NavigableSet<TE;>;Ljava/lang/Cloneable;Ljava/io/Serializable;",
                ["java.util.concurrent.ConcurrentHashMap"] = "<K:Ljava/lang/Object;V:Ljava/lang/Object;>Ljava/util/AbstractMap<TK;TV;>;Ljava/util/concurrent/ConcurrentMap<TK;TV;>;Ljava/io/Serializable;",
                ["java.util.concurrent.CopyOnWriteArrayList"] = "<E:Ljava/lang/Object;>Ljava/util/ArrayList<TE;>;",
                ["java.util.EnumMap"] = "<K:Ljava/lang/Enum<TK;>;V:Ljava/lang/Object;>Ljava/util/AbstractMap<TK;TV;>;Ljava/io/Serializable;Ljava/lang/Cloneable;",
                ["java.util.Optional"] = "<T:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.lang.Comparable"] = "<T:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.lang.Enum"] = "<E:Ljava/lang/Enum<TE;>;>Ljava/lang/Object;Ljava/lang/Comparable<TE;>;Ljava/io/Serializable;",
                ["java.util.function.Function"] = "<T:Ljava/lang/Object;R:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.util.function.Supplier"] = "<T:Ljava/lang/Object;>Ljava/lang/Object;",
                ["java.util.function.Consumer"] = "<T:Ljava/lang/Object;>Ljava/lang/Object;"
            };
            static readonly Dictionary<Type, string?> _hostSig = new();
            public static string? HostSig(Type t)
            {
                lock (_hostSig)
                {
                    if (_hostSig.TryGetValue(t, out var s)) return s;
                    // full JDK mode: a core class declares what the JDK's own class file says (Long implements Comparable<Long>: HashMap orders
                    // tree bins of Long keys by it)
                    if (Jdk.On && JClass.getName(t).Replace('.', '/') is var jn && jn.StartsWith("java/", StringComparison.Ordinal) && Jdk.ModuleOf(jn) is { } jm)
                        return _hostSig[t] = ClassFile.Parse(Jdk.Resource(jm, jn + ".class")!).Signature;
                    return _hostSig[t] = t.Assembly == typeof(Rt).Assembly && t.FullName is { } fn && HostSigByName.TryGetValue(fn, out var x) ? x : null;
                }
            }
            public static string? SigOf(Type t) => Extra(t)?.Sig ?? HostSig(t);
        }
    }
}
