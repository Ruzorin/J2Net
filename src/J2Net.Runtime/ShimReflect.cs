// java.lang.reflect shim (Class.forName, Method.invoke, getMethod, getDeclaredField, setAccessible, Constructor.newInstance).
// Works over both translated application classes (Java-named metadata recorded by the Translator: name, descriptor, access flags) and
// host types (C# members already carry Java names; descriptors derived from the .NET signature).
// Class objects: java.lang.Class = System.Type. Boxed classes are the .NET primitive types (Integer.class == typeof(int), as getClass()
// of a boxed Integer); primitive classes (int.class = Integer.TYPE) are marker types Rt.Refl.P*.
using System.Reflection;
using System.Runtime.CompilerServices;
using J2Net;

namespace java.lang
{
    public class NoSuchMethodException : ReflectiveOperationException { public NoSuchMethodException() { } public NoSuchMethodException(string? m) : base(m) { } }
    public class NoSuchFieldException : ReflectiveOperationException { public NoSuchFieldException() { } public NoSuchFieldException(string? m) : base(m) { } }
    public class IllegalAccessException : ReflectiveOperationException { public IllegalAccessException() { } public IllegalAccessException(string? m) : base(m) { } }
    public class InstantiationException : ReflectiveOperationException { public InstantiationException() { } public InstantiationException(string? m) : base(m) { } }
}

namespace java.lang.reflect
{
    public class InvocationTargetException : java.lang.ReflectiveOperationException
    {
        readonly java.lang.Throwable? _target;
        public InvocationTargetException() { }
        public InvocationTargetException(java.lang.Throwable? target) : base((string?)null, null) { _target = target; }
        public InvocationTargetException(java.lang.Throwable? target, string? s) : base(s, null) { _target = target; }
        public java.lang.Throwable? getTargetException() => _target;
        public override java.lang.Throwable? getCause() => _target;
    }
    public class UndeclaredThrowableException : java.lang.RuntimeException { public UndeclaredThrowableException(java.lang.Throwable? t) : base(t) { } }

    /// JDK: java.lang.reflect.Modifier
    public static class Modifier
    {
        public const int PUBLIC = 1, PRIVATE = 2, PROTECTED = 4, STATIC = 8, FINAL = 0x10, SYNCHRONIZED = 0x20, VOLATILE = 0x40, TRANSIENT = 0x80,
            NATIVE = 0x100, INTERFACE = 0x200, ABSTRACT = 0x400, STRICT = 0x800;
        public static bool isPublic(int m) => (m & PUBLIC) != 0;
        public static bool isPrivate(int m) => (m & PRIVATE) != 0;
        public static bool isProtected(int m) => (m & PROTECTED) != 0;
        public static bool isStatic(int m) => (m & STATIC) != 0;
        public static bool isFinal(int m) => (m & FINAL) != 0;
        public static bool isAbstract(int m) => (m & ABSTRACT) != 0;
        public static bool isInterface(int m) => (m & INTERFACE) != 0;
        public static bool isSynchronized(int m) => (m & SYNCHRONIZED) != 0;
        public static bool isVolatile(int m) => (m & VOLATILE) != 0;
        public static bool isTransient(int m) => (m & TRANSIENT) != 0;
        public static bool isNative(int m) => (m & NATIVE) != 0;
        /// JDK order: public protected private abstract static final transient volatile synchronized native strictfp interface
        public static string toString(int m)
        {
            var l = new List<string>();
            if ((m & PUBLIC) != 0) l.Add("public"); if ((m & PROTECTED) != 0) l.Add("protected"); if ((m & PRIVATE) != 0) l.Add("private");
            if ((m & ABSTRACT) != 0) l.Add("abstract"); if ((m & STATIC) != 0) l.Add("static"); if ((m & FINAL) != 0) l.Add("final");
            if ((m & TRANSIENT) != 0) l.Add("transient"); if ((m & VOLATILE) != 0) l.Add("volatile"); if ((m & SYNCHRONIZED) != 0) l.Add("synchronized");
            if ((m & NATIVE) != 0) l.Add("native"); if ((m & STRICT) != 0) l.Add("strictfp"); if ((m & INTERFACE) != 0) l.Add("interface");
            return string.Join(" ", l);
        }
    }

    public interface Member { Type getDeclaringClass(); string getName(); int getModifiers(); bool isSynthetic(); }

    public class AccessibleObject
    {
        internal bool Acc;
        public virtual void setAccessible(bool flag) => Acc = flag;
        public bool trySetAccessible() { Acc = true; return true; }
        public bool isAccessible() => Acc;
        public bool canAccess(object? obj) => Acc || this is Member m && Modifier.isPublic(m.getModifiers()) && Modifier.isPublic(Rt.JClass.getModifiers(m.getDeclaringClass()));
        public static void setAccessible(AccessibleObject[] array, bool flag) { foreach (var a in array) a.setAccessible(flag); }
        internal virtual object[] Anns() => System.Array.Empty<object>();
        public object? getAnnotation(Type annotationClass) => Rt.Annotations.Find(Anns(), annotationClass);
        public object? getDeclaredAnnotation(Type annotationClass) => Rt.Annotations.Find(Anns(), annotationClass);
        public bool isAnnotationPresent(Type annotationClass) => getAnnotation(annotationClass) is not null;
        public object[] getAnnotations() => Rt.Annotations.Arr(Anns());
        public object[] getDeclaredAnnotations() => Rt.Annotations.Arr(Anns());
        public object[] getAnnotationsByType(Type annotationClass) => Rt.Annotations.ByType(Anns(), annotationClass);
        public object[] getDeclaredAnnotationsByType(Type annotationClass) => Rt.Annotations.ByType(Anns(), annotationClass);
    }

    public abstract class Executable : AccessibleObject, Member
    {
        internal readonly Rt.Refl.MM M;
        internal Executable(Rt.Refl.MM m) { M = m; }
        internal override object[] Anns() => Rt.Annotations.Of(M.Owner, M.Name + M.Desc);
        /// parameter annotations are not kept by the translator
        public object[][] getParameterAnnotations() => M.Params.Select(_ => Rt.Annotations.Arr(System.Array.Empty<object>())).ToArray();
        public Type getDeclaringClass() => M.Owner;
        public virtual string getName() => M.Name;
        public int getModifiers() => M.Acc & 0xDFF & ~0x80 & ~0x40;   // ACC_VARARGS/ACC_BRIDGE are not modifiers
        public bool isSynthetic() => (M.Acc & 0x1000) != 0;
        public bool isVarArgs() => (M.Acc & 0x80) != 0;
        public bool isBridge() => this is Method && (M.Acc & 0x40) != 0;
        public int getParameterCount() => M.Params.Length;
        public Type[] getParameterTypes() => (Type[])M.Params.Clone();
        public Type[] getExceptionTypes() => System.Array.Empty<Type>();
        public override bool Equals(object? o) => o is Executable e && e.GetType() == GetType() && ReferenceEquals(e.M.Target, M.Target);
        public override int GetHashCode() => Rt.JString.hashCode(Rt.JClass.getName(M.Owner)) ^ (this is Method ? Rt.JString.hashCode(M.Name) : 0);
        protected string Sig(bool method)
        {
            var sb = new System.Text.StringBuilder();
            int mod = getModifiers() & (method ? 0xD3F : 0x7);   // Modifier.methodModifiers / constructorModifiers
            if (method && M.Owner.IsInterface && (M.Acc & Modifier.ABSTRACT) == 0 && (M.Acc & Modifier.STATIC) == 0) mod &= ~Modifier.ABSTRACT;
            var ms = Modifier.toString(mod);
            if (ms.Length > 0) sb.Append(ms).Append(' ');
            if (method && M.Owner.IsInterface && (M.Acc & (Modifier.ABSTRACT | Modifier.STATIC | Modifier.PRIVATE)) == 0) sb.Append("default ");
            if (method) sb.Append(Rt.JClass.getTypeName(M.Ret)).Append(' ');
            sb.Append(Rt.JClass.getTypeName(M.Owner));
            if (method) sb.Append('.').Append(M.Name);
            sb.Append('(').Append(string.Join(",", M.Params.Select(Rt.JClass.getTypeName))).Append(')');
            return sb.ToString();
        }
    }

    public sealed partial class Method : Executable
    {
        internal Method(Rt.Refl.MM m) : base(m) { }
        public Type getReturnType() => M.Ret;
        public string toGenericString() => toString();
        public object? invoke(object? obj, object?[]? args) => Rt.Refl.Invoke(this, M, obj, args);
        public bool isDefault() => M.Owner.IsInterface && (M.Acc & (Modifier.ABSTRACT | Modifier.STATIC)) == 0 && Modifier.isPublic(M.Acc);
        public override string ToString() => Sig(true);
        public string toString() => Sig(true);
    }

    public sealed partial class Constructor : Executable
    {
        internal Constructor(Rt.Refl.MM m) : base(m) { }
        public override string getName() => Rt.JClass.getName(M.Owner);
        readonly Type? _serial; readonly Constructor? _super;
        /// deserialization: allocate c without running its constructors, then run the first non-serializable superclass's
        internal Constructor(Type c, Constructor? sup) : base(sup?.M ?? new Rt.Refl.MM { Owner = c, Name = "<init>", Desc = "()V", Acc = 1 }) { _serial = c; _super = sup; Acc = true; }
        object NewSerial()
        {
            RuntimeHelpers.RunClassConstructor(_serial!.TypeHandle); var o = RuntimeHelpers.GetUninitializedObject(_serial);
            if (_super?.M.Target is ConstructorInfo ci) ci.Invoke(o, null);
            return o;
        }
        public string toGenericString() => toString();
        public object newInstance(object?[]? args) => _serial is not null ? NewSerial() : Rt.Refl.Invoke(this, M, null, args)!;
        public override string ToString() => Sig(false);
        public string toString() => Sig(false);
    }

    public sealed partial class Field : AccessibleObject, Member
    {
        internal readonly Rt.Refl.FM F;
        internal Field(Rt.Refl.FM f) { F = f; }
        internal override object[] Anns() => Rt.Annotations.Of(F.Owner, "f:" + F.Name);
        public Type getDeclaringClass() => F.Owner;
        public string getName() => F.Name;
        public int getModifiers() => F.Acc & 0xDF;
        public bool isSynthetic() => (F.Acc & 0x1000) != 0;
        public bool isEnumConstant() => (F.Acc & 0x4000) != 0;
        public Type getType() => F.Type;
        public object? get(object? obj) => Rt.Refl.Get(this, obj);
        public void set(object? obj, object? value) => Rt.Refl.Set(this, obj, value);
        public int getInt(object? obj) => (int)Rt.Refl.Widen(Rt.Refl.GetPrim(this, obj, "int"), typeof(int), "int")!;
        public long getLong(object? obj) => (long)Rt.Refl.Widen(Rt.Refl.GetPrim(this, obj, "long"), typeof(long), "long")!;
        public double getDouble(object? obj) => (double)Rt.Refl.Widen(Rt.Refl.GetPrim(this, obj, "double"), typeof(double), "double")!;
        public float getFloat(object? obj) => (float)Rt.Refl.Widen(Rt.Refl.GetPrim(this, obj, "float"), typeof(float), "float")!;
        public bool getBoolean(object? obj) => (bool)Rt.Refl.Widen(Rt.Refl.GetPrim(this, obj, "boolean"), typeof(bool), "boolean")!;
        public void setInt(object? obj, int v) => Rt.Refl.Set(this, obj, v, true);
        public void setLong(object? obj, long v) => Rt.Refl.Set(this, obj, v, true);
        public void setDouble(object? obj, double v) => Rt.Refl.Set(this, obj, v, true);
        public void setFloat(object? obj, float v) => Rt.Refl.Set(this, obj, v, true);
        public void setBoolean(object? obj, bool v) => Rt.Refl.Set(this, obj, v, true);
        public override bool Equals(object? o) => o is Field f && ReferenceEquals(f.F.Info, F.Info);
        public override int GetHashCode() => Rt.JString.hashCode(Rt.JClass.getName(F.Owner)) ^ Rt.JString.hashCode(F.Name);
        public override string ToString() => toString();
        public string toString()
        {
            var ms = Modifier.toString(getModifiers());
            return (ms.Length > 0 ? ms + " " : "") + Rt.JClass.getTypeName(F.Type) + " " + Rt.JClass.getTypeName(F.Owner) + "." + F.Name;
        }
    }
}

namespace J2Net
{
    using java.lang.reflect;

    public static partial class Rt
    {
        public static partial class Refl
        {
            // primitive class markers (int.class ...): distinct from the boxed classes (Integer.class == typeof(int))
            public sealed class PInt { } public sealed class PLong { } public sealed class PBoolean { } public sealed class PDouble { }
            public sealed class PFloat { } public sealed class PChar { } public sealed class PShort { } public sealed class PByte { } public sealed class PVoid { }
            internal static readonly Dictionary<Type, (string name, Type net, char d)> Prims = new()
            {
                [typeof(PInt)] = ("int", typeof(int), 'I'), [typeof(PLong)] = ("long", typeof(long), 'J'), [typeof(PBoolean)] = ("boolean", typeof(bool), 'Z'),
                [typeof(PDouble)] = ("double", typeof(double), 'D'), [typeof(PFloat)] = ("float", typeof(float), 'F'), [typeof(PChar)] = ("char", typeof(char), 'C'),
                [typeof(PShort)] = ("short", typeof(short), 'S'), [typeof(PByte)] = ("byte", typeof(sbyte), 'B'), [typeof(PVoid)] = ("void", typeof(void), 'V'),
            };
            static readonly Dictionary<Type, string> BoxNames = new()
            {
                [typeof(int)] = "java/lang/Integer", [typeof(long)] = "java/lang/Long", [typeof(bool)] = "java/lang/Boolean", [typeof(double)] = "java/lang/Double",
                [typeof(float)] = "java/lang/Float", [typeof(char)] = "java/lang/Character", [typeof(short)] = "java/lang/Short", [typeof(sbyte)] = "java/lang/Byte",
                [typeof(string)] = "java/lang/String", [typeof(object)] = "java/lang/Object", [typeof(Type)] = "java/lang/Class",
            };

            public sealed class MM
            {
                public required Type Owner; public required string Name; public required string Desc; public int Acc;
                public MethodBase? Target; public bool Translated;
                public bool Recv;   // static shim helper taking the receiver first (java.lang.Class methods = Rt.JClass)
                // parameter/return Class objects of translated members are resolved lazily against the owner's own
                // translated assembly (its "class loader"): at Register time later classes of the same application are not known yet,
                // so eager resolution turned application parameter types into Object and getMethod(name, ApplicationType.class) failed
                Type[]? _ps; Type? _r;
                public Type[] Params { get { if (_ps is null) Resolve(); return _ps!; } set => _ps = value; }
                public Type Ret { get { if (_r is null) Resolve(); return _r!; } set => _r = value; }
                void Resolve() { var (p, r) = ParseMethodDesc(Desc, Owner.Assembly); _ps ??= p; _r ??= r; }
            }
            public sealed class FM
            {
                public required Type Owner; public required string Name; public required string Desc; public int Acc; public required FieldInfo Info;
                Type? _t;
                public Type Type { get => _t ??= ClassOfDesc(Desc, Owner.Assembly); set => _t = value; }
            }
            sealed class CM { public required Type T; public string Name = ""; public int Acc; public List<MM> Methods = new(); public List<FM> Fields = new(); public bool Translated; }

            static readonly Dictionary<Type, CM> _classes = new();
            static readonly Dictionary<string, Type> _byName = new(StringComparer.Ordinal);
            /// per translated assembly (one per jar = its class loader): Java binary name -> type
            static readonly Dictionary<Assembly, Dictionary<string, Type>> _byLoader = new();
            static readonly object _lock = new();

            /// Translator: Java class metadata of a translated class (after CreateType). methods: (name, desc, access, builder token)
            public static void Register(Type rt, string javaName, int access, IEnumerable<(string name, string desc, int acc, int token)> methods, IEnumerable<(string name, string desc, int acc, int token)> fields)
            {
                var cm = new CM { T = rt, Name = javaName, Acc = access, Translated = true };
                var all = rt.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (RuntimeFeature.IsDynamicCodeSupported)
                {
                    var byTok = new Dictionary<int, System.Reflection.MemberInfo>();
                    foreach (var m in all) if (m is MethodBase or FieldInfo) byTok[m.MetadataToken] = m;
                    foreach (var (n, d, a, tok) in methods)
                        if (byTok.TryGetValue(tok, out var mi) && mi is MethodBase mb)
                            cm.Methods.Add(new MM { Owner = rt, Name = n, Desc = d, Acc = a, Target = mb, Translated = true });
                    foreach (var (n, d, a, tok) in fields)
                        if (byTok.TryGetValue(tok, out var mi) && mi is FieldInfo fi)
                            cm.Fields.Add(new FM { Owner = rt, Name = n, Desc = d, Acc = a, Info = fi });
                }
                else
                {
                    // native AOT has no metadata tokens: match by name (plain or descriptor-suffixed) and parameter types
                    var ms = all.OfType<MethodBase>().ToList(); var fs = all.OfType<FieldInfo>().ToDictionary(f => f.Name);
                    foreach (var (n, d, a, _) in methods)
                    {
                        var ps = ParseMethodDesc(d, rt.Assembly).ps.Select(NetOf).ToArray();
                        string plain = n == "<init>" ? ".ctor" : n == "<clinit>" ? ".cctor" : n, suffixed = Host.Suffixed(n, d);
                        bool Fits(MethodBase x, bool exact) => x.GetParameters() is var q && q.Length == ps.Length && Enumerable.Range(0, ps.Length).All(i => q[i].ParameterType == ps[i] || !exact && q[i].ParameterType == typeof(object) && !ps[i].IsValueType);
                        var mb = ms.FirstOrDefault(x => x.Name == suffixed) ?? ms.FirstOrDefault(x => x.Name == plain && Fits(x, true)) ?? ms.FirstOrDefault(x => x.Name == plain && Fits(x, false));
                        if (mb is not null) cm.Methods.Add(new MM { Owner = rt, Name = n, Desc = d, Acc = a, Target = mb, Translated = true });
                    }
                    foreach (var (n, d, a, _) in fields) if (fs.TryGetValue(n, out var fi)) cm.Fields.Add(new FM { Owner = rt, Name = n, Desc = d, Acc = a, Info = fi });
                }
                lock (_lock)
                {
                    _classes[rt] = cm; _byName[javaName.Replace('/', '.')] = rt;
                    if (!_byLoader.TryGetValue(rt.Assembly, out var ld)) _byLoader[rt.Assembly] = ld = new(StringComparer.Ordinal);
                    ld[javaName.Replace('/', '.')] = rt;
                }
            }

            /// .NET parameter type of a Java class: primitives by value, boxed classes as object
            static Type NetOf(Type t) => Prims.TryGetValue(t, out var p) ? p.net : t.IsPrimitive ? typeof(object) : t;

            /// JVM method resolution over translated classes (library assemblies): the class, its superclasses, then
            /// its superinterfaces; only translated metadata (host types are resolved by .NET signature by the Translator)
            public static MethodBase? FindTranslated(Type t, string name, string desc, bool isStatic)
            {
                for (var c = t; c is not null && c != typeof(object); c = c.BaseType)
                {
                    var cm = Known(c);
                    if (cm is null || !cm.Translated) break;
                    foreach (var m in cm.Methods) if (m.Name == name && m.Desc == desc && ((m.Acc & 8) != 0) == isStatic && m.Target is not null) return m.Target;
                    if (name == "<init>") return null;   // constructors are not inherited
                }
                if (isStatic || name == "<init>") return null;
                foreach (var i in t.GetInterfaces())
                {
                    var cm = Known(i);
                    if (cm is null || !cm.Translated) continue;
                    foreach (var m in cm.Methods) if (m.Name == name && m.Desc == desc && (m.Acc & 8) == 0 && m.Target is not null) return m.Target;
                }
                return null;
            }

            internal static IEnumerable<MM> DeclaredMethods(Type t) => Meta(t).Methods;
            /// method metadata by name + descriptor (translated and host classes), superclasses then interfaces
            internal static MM? FindMM(Type t, string name, string desc, bool isStatic)
            {
                IEnumerable<Type> Chain() { for (var c = t; c is not null && c != typeof(object); c = c.BaseType) yield return c; if (!isStatic) foreach (var i in t.GetInterfaces()) yield return i; }
                foreach (var c in Chain()) foreach (var m in Meta(c).Methods) if (m.Name == name && m.Desc == desc && ((m.Acc & 8) != 0) == isStatic && m.Target is not null) return m;
                return null;
            }

            /// metadata of a .NET method of an interface or class (generated proxies)
            internal static MM? MMOf(MethodInfo m) { foreach (var x in Meta(m.DeclaringType!).Methods) if (x.Target is not null && x.Target.MetadataToken == m.MetadataToken && x.Target.Module == m.Module) return x; return null; }
            /// java.lang.Object's hashCode / equals / toString as reflective methods
            internal static MM ObjectMM(string n) => new() { Owner = typeof(object), Name = n, Acc = 1, Recv = true, Target = typeof(JObj).GetMethod(n), Desc = n == "equals" ? "(Ljava/lang/Object;)Z" : n == "hashCode" ? "()I" : "()Ljava/lang/String;" };
            internal static bool HasClinit(Type t) => Known(t) is { } cm && cm.Methods.Any(m => m.Name == "<clinit>");

            // ------------------------------------------------------------ descriptors <-> Class objects
            static (Type[] ps, Type r) ParseMethodDesc(string d, Assembly? loader = null)
            {
                var ps = new List<Type>(); int i = 1;
                while (d[i] != ')') ps.Add(ClassOfDesc(d, ref i, loader));
                i++;
                return (ps.ToArray(), ClassOfDesc(d, ref i, loader));
            }
            static Type ClassOfDesc(string d, Assembly? loader = null) { int i = 0; return ClassOfDesc(d, ref i, loader); }
            /// the Java Class object of a field descriptor (primitive markers, boxed = .NET primitive types, unknown = object)
            static Type ClassOfDesc(string d, ref int i, Assembly? loader = null)
            {
                char c = d[i++];
                switch (c)
                {
                    case 'I': return typeof(PInt); case 'J': return typeof(PLong); case 'Z': return typeof(PBoolean); case 'D': return typeof(PDouble);
                    case 'F': return typeof(PFloat); case 'C': return typeof(PChar); case 'S': return typeof(PShort); case 'B': return typeof(PByte); case 'V': return typeof(PVoid);
                    case '[':
                    {
                        // arrays of primitives are real .NET arrays; arrays of references keep their element Class where it exists
                        char e = d[i];
                        var et = ClassOfDesc(d, ref i, loader);
                        return Prims.TryGetValue(et, out var p) ? p.net.MakeArrayType() : (BoxNames.ContainsKey(et) && et != typeof(string) && et != typeof(Type) ? typeof(object[]) : et.MakeArrayType());
                    }
                    case 'L': { int e = d.IndexOf(';', i); var n = d[i..e]; i = e + 1; var jn = n.Replace('/', '.');
                        if (loader is not null) { lock (_lock) if (_byLoader.TryGetValue(loader, out var ld) && ld.TryGetValue(jn, out var lt)) return lt; if (MetaStore.Of(loader)?.TypeOf(n) is { } mt) return mt; }   // own loader first
                        return ClassForName(jn) ?? typeof(object); }
                }
                throw new FormatException(d);
            }
            /// descriptor of a Class object passed by Java code (getMethod parameter types)
            public static string DescOf(Type c)
            {
                if (Prims.TryGetValue(c, out var p)) return p.d.ToString();
                if (c.IsArray) { var et = c.GetElementType()!; return "[" + (NetPrimDesc(et) ?? DescOf(et)); }
                if (BoxNames.TryGetValue(c, out var bn)) return "L" + bn + ";";
                if (Known(c) is { } cm) return "L" + cm.Name + ";";
                return "L" + (c.FullName ?? c.Name).Replace('.', '/').Replace('+', '$') + ";";
            }
            static string? NetPrimDesc(Type t) => t == typeof(int) ? "I" : t == typeof(long) ? "J" : t == typeof(bool) ? "Z" : t == typeof(double) ? "D" : t == typeof(float) ? "F" : t == typeof(char) ? "C" : t == typeof(short) ? "S" : t == typeof(sbyte) ? "B" : null;
            /// descriptor of a .NET (host) parameter type
            static string NetDesc(Type t)
            {
                if (t == typeof(void)) return "V";
                if (NetPrimDesc(t) is { } p) return p;
                if (t.IsArray) return "[" + NetDesc(t.GetElementType()!);
                if (t == typeof(object)) return "Ljava/lang/Object;";
                return DescOf(t);
            }
            /// Class object for a .NET host parameter / return type
            static Type ClassOfNet(Type t)
            {
                if (t == typeof(void)) return typeof(PVoid);
                foreach (var (k, v) in Prims) if (v.net == t) return k;
                return t;
            }

            public static bool IsPrimitiveClass(Type t) => Prims.ContainsKey(t);
            public static string? PrimName(Type t) => Prims.TryGetValue(t, out var p) ? p.name : null;

            // ------------------------------------------------------------ Class.forName
            /// Java package prefixes that Class.forName looks up in the host assemblies (add the packages of your own host types)
            public static readonly List<string> HostPrefixes = new() { "java.", "javax." };
            public static Type? ClassForName(string name)
            {
                if (MetaStore.FindLibrary(name.Replace('.', '/')) is { } lib) return lib;   // parent-first: an application may bring its own copy of a library class
                lock (_lock) if (_byName.TryGetValue(name, out var t)) return t;
                if (MetaStore.Find(name.Replace('.', '/')) is { } st) return st;
                if (Host.LoadClass?.Invoke(name.Replace('.', '/')) is { } lt0) return lt0;
                if (Host.LoadClass is null && Jdk.Shipped(name.Replace('.', '/')) is { } jt) return jt;
                switch (name)
                {
                    case "java.lang.Object": return typeof(object); case "java.lang.String": return typeof(string); case "java.lang.Class": return typeof(Type);
                    case "java.lang.Integer": return typeof(int); case "java.lang.Long": return typeof(long); case "java.lang.Boolean": return typeof(bool);
                    case "java.lang.Double": return typeof(double); case "java.lang.Float": return typeof(float); case "java.lang.Character": return typeof(char);
                    case "java.lang.Short": return typeof(short); case "java.lang.Byte": return typeof(sbyte);
                }
                if (name.StartsWith('['))
                {
                    try { return ClassOfDesc(name.Replace('.', '/')); } catch (Exception) { return null; }
                }
                if (!HostPrefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal))) return null;
                var ht = Host.HostAssemblies.Select(a => a.GetType(name.Replace('$', '+')) ?? a.GetType(EventNs(name).Replace('$', '+'))).FirstOrDefault(x => x is not null);
                return ht is { IsPublic: true } or { IsNestedPublic: true } ? ht : null;
            }
            static string EventNs(string n) => string.Join('.', n.Split('.').Select(p => p == "event" ? "@event" : p));

            public static Type forName(string? name, bool initialize)
            {
                if (name is null) throw new java.lang.NullPointerException();
                var t = ClassForName(name) ?? throw new java.lang.ClassNotFoundException(name);
                MetaStore.Traced(t);
                if (initialize && !t.IsArray && !Prims.ContainsKey(t)) RuntimeHelpers.RunClassConstructor(t.TypeHandle);   // Class.forName initializes the class
                return t;
            }

            /// recorded metadata of a class (read from its assembly's metadata on first use); null = none recorded yet
            static CM? Known(Type t)
            {
                lock (_lock) if (_classes.TryGetValue(t, out var cm)) return cm;
                if (!MetaStore.Materialize(t)) return null;
                lock (_lock) return _classes[t];
            }
            // ------------------------------------------------------------ member tables
            static CM Meta(Type t)
            {
                if (Known(t) is { } k) return k;
                lock (_lock)
                {
                    if (_classes.TryGetValue(t, out var cm)) return cm;
                    cm = HostMeta(t);
                    _classes[t] = cm;
                    return cm;
                }
            }
            static readonly HashSet<string> NetOnly = new() { "ToString", "Equals", "GetHashCode", "GetType", "Finalize", "MemberwiseClone" };
            static CM HostMeta(Type t)
            {
                var cm = new CM { T = t, Name = (t.FullName ?? t.Name).Replace('.', '/').Replace('+', '$').Replace("@", ""), Acc = HostClassAcc(t) };
                const BindingFlags F = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                if (t.IsPrimitive || t == typeof(object) || t == typeof(string))
                {
                    // the methods live in the core's static helper: receiver first (String: string, others: object)
                    if (Host.CoreHelper(t) is not { } h) return cm;
                    cm.Acc = t == typeof(object) ? 0x21 : 0x31;
                    var rt = t == typeof(string) ? typeof(string) : typeof(object); var seen = new HashSet<string>();
                    foreach (var m in h.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Concat(t == typeof(object) ? System.Array.Empty<MethodInfo>() : typeof(JObj).GetMethods(BindingFlags.Public | BindingFlags.Static)))
                    {
                        if (m.Name.StartsWith('_') || m.Name == "clone") continue;
                        var all = m.GetParameters().Select(p => p.ParameterType).ToArray();
                        bool st = !(all.Length > 0 && (all[0] == rt || all[0] == typeof(object))) || t == typeof(string) && m.Name is "format" or "valueOf" or "join" or "copyValueOf";
                        var ps = st ? all : all[1..]; var desc = "(" + string.Concat(ps.Select(NetDesc)) + ")" + NetDesc(m.ReturnType);
                        if (!seen.Add(m.Name + desc)) continue;
                        cm.Methods.Add(new MM { Owner = m.DeclaringType == typeof(JObj) ? typeof(object) : t, Name = m.Name, Target = m, Acc = st ? 9 : 1, Recv = !st, Params = ps.Select(ClassOfNet).ToArray(), Ret = m.Name == "valueOf" && t.IsPrimitive ? t : ClassOfNet(m.ReturnType), Desc = desc });
                    }
                    return cm;
                }
                if (t == typeof(Type))
                {
                    // java.lang.Class's methods are the Rt.JClass helpers (Gson: Class.class.getMethod("isRecord"))
                    foreach (var m in typeof(JClass).GetMethods(BindingFlags.Public | BindingFlags.Static))
                    {
                        var ps0 = m.GetParameters().Select(p => p.ParameterType).ToArray();
                        if (ps0.Length == 0 || ps0[0] != typeof(Type)) continue;
                        var ps = ps0[1..];
                        cm.Methods.Add(new MM { Owner = t, Name = m.Name, Target = m, Acc = 1, Recv = true, Params = ps.Select(ClassOfNet).ToArray(), Ret = ClassOfNet(m.ReturnType),
                            Desc = "(" + string.Concat(ps.Select(NetDesc)) + ")" + NetDesc(m.ReturnType) });
                    }
                    return cm;
                }
                foreach (var m in t.GetMethods(F))
                {
                    if (m.IsSpecialName || NetOnly.Contains(m.Name) || m.Name.Contains('.') || m.Name.Contains('<') || m.IsAssembly && !m.IsFamilyOrAssembly) continue;
                    var ps = m.GetParameters().Select(p => p.ParameterType).ToArray();
                    cm.Methods.Add(new MM
                    {
                        Owner = t, Name = m.Name, Target = m, Acc = HostAcc(m), Params = ps.Select(ClassOfNet).ToArray(), Ret = ClassOfNet(m.ReturnType),
                        Desc = "(" + string.Concat(ps.Select(NetDesc)) + ")" + NetDesc(m.ReturnType),
                    });
                }
                foreach (var c in t.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (c.IsAssembly && !c.IsFamilyOrAssembly) continue;
                    var ps = c.GetParameters().Select(p => p.ParameterType).ToArray();
                    cm.Methods.Add(new MM { Owner = t, Name = "<init>", Target = c, Acc = HostAcc(c), Params = ps.Select(ClassOfNet).ToArray(), Desc = "(" + string.Concat(ps.Select(NetDesc)) + ")V" });
                }
                foreach (var f in t.GetFields(F))
                {
                    if (f.IsSpecialName || f.Name.Contains('<') || f.IsAssembly && !f.IsFamilyOrAssembly) continue;
                    int a = (f.IsPublic ? 1 : f.IsPrivate ? 2 : f.IsFamily ? 4 : 0) | (f.IsStatic ? 8 : 0) | (f.IsInitOnly || f.IsLiteral ? 16 : 0);
                    cm.Fields.Add(new FM { Owner = t, Name = f.Name, Desc = NetDesc(f.FieldType), Acc = a, Info = f, Type = ClassOfNet(f.FieldType) });
                }
                return cm;
            }
            static int HostClassAcc(Type t) => (t.IsPublic || t.IsNestedPublic ? 1 : 0) | (t.IsInterface ? 0x600 : t.IsAbstract && !t.IsSealed ? 0x400 : 0) | (t.IsSealed && !t.IsAbstract ? 0x10 : 0) | (t.IsAbstract && t.IsSealed ? 0x10 : 0);
            static int HostAcc(MethodBase m) => (m.IsPublic ? 1 : m.IsPrivate ? 2 : m.IsFamily || m.IsFamilyOrAssembly ? 4 : 0) | (m.IsStatic ? 8 : 0)
                | (m.IsAbstract ? 0x400 : 0) | (m is MethodInfo && !m.IsVirtual && !m.IsStatic || m.IsFinal ? 0x10 : 0) | (m.MethodImplementationFlags.HasFlag(MethodImplAttributes.Synchronized) ? 0x20 : 0);

            public static int ClassModifiers(Type t)
            {
                if (Prims.ContainsKey(t) || t.IsPrimitive) return 0x411;
                if (t.IsArray) return (ClassModifiers(t.GetElementType()!) & 7) | 0x410;
                if (BoxNames.ContainsKey(t)) return t == typeof(object) ? 1 : 0x11;
                var cm = Meta(t);
                return cm.Acc & ~0x20;   // ACC_SUPER is not a modifier
            }

            static IEnumerable<Type> Supers(Type t)
            {
                for (var c = t; c is not null && c != typeof(object); c = c.BaseType) yield return c;
                if (!t.IsInterface && !t.IsPrimitive && !Prims.ContainsKey(t)) yield return typeof(object);
            }

            static List<Type> ParamList(Type[]? ps) => (ps ?? System.Array.Empty<Type>()).Select(p => p ?? throw new java.lang.NullPointerException()).ToList();
            static bool SameParams(MM m, List<Type> want)
            {
                if (m.Params.Length != want.Count) return false;
                for (int i = 0; i < want.Count; i++)
                    if (m.Params[i] != want[i] && DescOf(m.Params[i]) != DescOf(want[i])) return false;
                return true;
            }
            static string MethodSig(Type c, string name, List<Type> ps) => Rt.JClass.getName(c) + "." + name + "(" + string.Join(",", ps.Select(Rt.JClass.getName)) + ")";

            public static Method getDeclaredMethod(Type c, string name, Type[]? ps)
            {
                Nn(name);
                var want = ParamList(ps);
                var best = Meta(c).Methods.Where(m => m.Name == name && name != "<init>" && name != "<clinit>" && SameParams(m, want))
                    .OrderBy(m => m.Ret.IsInterface ? 1 : 0).FirstOrDefault();   // most specific return type (javac bridges)
                return best is null ? throw new java.lang.NoSuchMethodException(MethodSig(c, name, want)) : new Method(best);
            }
            public static Method getMethod(Type c, string name, Type[]? ps)
            {
                Nn(name);
                var want = ParamList(ps);
                // public methods of the class and its superclasses, then of all superinterfaces (JDK getMethod lookup order)
                foreach (var s in Supers(c))
                {
                    var m = Meta(s).Methods.FirstOrDefault(m => m.Name == name && Modifier.isPublic(m.Acc) && name != "<init>" && SameParams(m, want));
                    if (m is not null) return new Method(m);
                }
                foreach (var i in AllInterfaces(c))
                {
                    var m = Meta(i).Methods.FirstOrDefault(m => m.Name == name && Modifier.isPublic(m.Acc) && !Modifier.isStatic(m.Acc) && SameParams(m, want));
                    if (m is not null) return new Method(m);
                }
                throw new java.lang.NoSuchMethodException(MethodSig(c, name, want));
            }
            static IEnumerable<Type> AllInterfaces(Type c)
            {
                var seen = new HashSet<Type>();
                var q = new Queue<Type>(c.IsInterface ? new[] { c } : Supers(c).SelectMany(s => s.GetInterfaces()));
                while (q.Count > 0) { var i = q.Dequeue(); if (!seen.Add(i)) continue; yield return i; foreach (var b in i.GetInterfaces()) q.Enqueue(b); }
            }
            public static Method[] getDeclaredMethods(Type c) => Meta(c).Methods.Where(m => m.Name != "<init>" && m.Name != "<clinit>").Select(m => new Method(m)).ToArray();
            public static Method[] getMethods(Type c)
            {
                var res = new List<Method>(); var sigs = new HashSet<string>();
                foreach (var s in Supers(c)) foreach (var m in Meta(s).Methods) if (m.Name != "<init>" && m.Name != "<clinit>" && Modifier.isPublic(m.Acc) && sigs.Add(m.Name + m.Desc[..(m.Desc.IndexOf(')') + 1)])) res.Add(new Method(m));
                foreach (var i in AllInterfaces(c)) foreach (var m in Meta(i).Methods) if (Modifier.isPublic(m.Acc) && !Modifier.isStatic(m.Acc) && sigs.Add(m.Name + m.Desc[..(m.Desc.IndexOf(')') + 1)])) res.Add(new Method(m));
                return res.ToArray();
            }
            public static Constructor getDeclaredConstructor(Type c, Type[]? ps)
            {
                var want = ParamList(ps);
                var m = Meta(c).Methods.FirstOrDefault(m => m.Name == "<init>" && SameParams(m, want));
                return m is null ? throw new java.lang.NoSuchMethodException(Rt.JClass.getName(c) + ".<init>(" + string.Join(",", want.Select(Rt.JClass.getName)) + ")") : new Constructor(m);
            }
            public static Constructor getConstructor(Type c, Type[]? ps)
            {
                var k = getDeclaredConstructor(c, ps);
                return Modifier.isPublic(k.M.Acc) ? k : throw new java.lang.NoSuchMethodException(Rt.JClass.getName(c) + ".<init>(" + string.Join(",", ParamList(ps).Select(Rt.JClass.getName)) + ")");
            }
            public static Constructor[] getDeclaredConstructors(Type c) => Meta(c).Methods.Where(m => m.Name == "<init>").Select(m => new Constructor(m)).ToArray();
            public static Constructor[] getConstructors(Type c) => Meta(c).Methods.Where(m => m.Name == "<init>" && Modifier.isPublic(m.Acc)).Select(m => new Constructor(m)).ToArray();
            public static Field getDeclaredField(Type c, string name)
            {
                Nn(name);
                var f = Meta(c).Fields.FirstOrDefault(f => f.Name == name);
                return f is null ? throw new java.lang.NoSuchFieldException(name) : new Field(f);
            }
            public static Field getField(Type c, string name)
            {
                Nn(name);
                foreach (var s in Supers(c)) { var f = Meta(s).Fields.FirstOrDefault(f => f.Name == name && Modifier.isPublic(f.Acc)); if (f is not null) return new Field(f); }
                foreach (var i in AllInterfaces(c)) { var f = Meta(i).Fields.FirstOrDefault(f => f.Name == name && Modifier.isPublic(f.Acc)); if (f is not null) return new Field(f); }
                throw new java.lang.NoSuchFieldException(name);
            }
            public static Field[] getDeclaredFields(Type c) => Meta(c).Fields.Select(f => new Field(f)).ToArray();
            public static Field[] getFields(Type c) => Supers(c).SelectMany(s => Meta(s).Fields).Concat(AllInterfaces(c).SelectMany(i => Meta(i).Fields)).Where(f => Modifier.isPublic(f.Acc)).Select(f => new Field(f)).ToArray();

            // ------------------------------------------------------------ access checks (JDK Reflection.verifyMemberAccess, caller from the stack)
            static Type? Caller()
            {
                var st = new System.Diagnostics.StackTrace(2, false);
                for (int i = 0; i < st.FrameCount; i++)
                {
                    var dt = st.GetFrame(i)?.GetMethod()?.DeclaringType;
                    if (dt is null || Host.IsHost(dt.Assembly)) continue;
                    while (dt.DeclaringType is not null && dt.Name.StartsWith('<')) dt = dt.DeclaringType;
                    return dt;
                }
                return null;
            }
            static string Pkg(string n) { int i = n.LastIndexOf('.'); return i < 0 ? "" : n[..i]; }
            static string Nest(string n) { int i = n.IndexOf('$'); return i < 0 ? n : n[..i]; }
            static void CheckAccess(AccessibleObject ao, Type owner, int acc)
            {
                if (ao.Acc || Modifier.isPublic(acc) && Modifier.isPublic(ClassModifiers(owner))) return;
                var caller = Caller();
                if (caller is null) return;
                string cn = Rt.JClass.getName(caller), on = Rt.JClass.getName(owner);
                if (caller == owner) return;
                if (Modifier.isPrivate(acc)) { if (Nest(cn) == Nest(on)) return; }
                else if (Pkg(cn) == Pkg(on)) return;
                else if (Modifier.isProtected(acc) && owner.IsAssignableFrom(caller)) return;
                else if (Modifier.isPublic(acc)) return;   // public member of a non-public class reached through a public subclass: allowed
                var ms = Modifier.toString(acc & 0xDFF & ~0x80 & ~0x40);
                throw new java.lang.IllegalAccessException($"class {cn} cannot access a member of class {on} with modifiers \"{ms}\"");
            }

            // ------------------------------------------------------------ invoke / newInstance
            static MethodInfo? Core(Type owner, string name, int n, object obj)
            {
                var jn = Rt.JClass.getName(owner).Replace('.', '/'); var c = jn == "java/lang/CharSequence" ? typeof(Rt.JCharSequence) : jn == "java/lang/Comparable" ? typeof(Rt.JComparable) : null;
                return c is not null && Rt.InstOf(obj, jn) ? c.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(x => x.Name == name && x.GetParameters().Length == n + 1) : null;
            }
            internal static object? Invoke(Executable e, MM m, object? obj, object?[]? args)
            {
                CheckAccess(e, m.Owner, m.Acc);
                bool ctor = m.Name == "<init>";
                if (ctor && m.Owner.IsAbstract) throw new java.lang.InstantiationException();
                bool st = Modifier.isStatic(m.Acc);
                if (!ctor && !st)
                {
                    if (obj is null) throw new java.lang.NullPointerException("Cannot invoke \"Object.getClass()\" because \"obj\" is null");
                    if (!m.Owner.IsInstanceOfType(obj) && Core(m.Owner, m.Name, m.Params.Length, obj) is { } cm)
                    {
                        // String, Integer, ... are .NET values: they implement CharSequence and Comparable through static methods
                        args ??= System.Array.Empty<object?>();
                        if (args.Length != m.Params.Length) throw new java.lang.IllegalArgumentException($"wrong number of arguments: {args.Length} expected: {m.Params.Length}");
                        var ps = cm.GetParameters();
                        try { return Box(cm.Invoke(null, new object?[] { obj }.Concat(args.Select((a, i) => Arg(a, m.Params[i], ps[i + 1].ParameterType))).ToArray())); }
                        catch (TargetInvocationException tie) { throw new InvocationTargetException(Exc.J(tie.InnerException ?? tie)); }
                    }
                    if (!m.Owner.IsInstanceOfType(obj) && !(m.Owner == typeof(string) && obj is string)) throw new java.lang.IllegalArgumentException("object of type " + Rt.JClass.getName(obj.GetType()) + " is not an instance of " + Rt.JClass.getName(m.Owner));
                }
                args ??= System.Array.Empty<object?>();
                if (args.Length != m.Params.Length) throw new java.lang.IllegalArgumentException($"wrong number of arguments: {args.Length} expected: {m.Params.Length}");
                var conv = new object?[args.Length];
                var netPs = m.Target!.GetParameters();
                if (m.Recv) netPs = netPs[1..];
                for (int i = 0; i < args.Length; i++) conv[i] = Arg(args[i], m.Params[i], netPs[i].ParameterType);
                if (m.Recv) { st = true; conv = new[] { obj }.Concat(conv).ToArray(); }
                object? r;
                try
                {
                    if (ctor) r = ((ConstructorInfo)m.Target).Invoke(conv);
                    else r = m.Target.Invoke(st ? null : obj, conv);
                }
                catch (TargetInvocationException tie) { throw new InvocationTargetException(Exc.J(tie.InnerException ?? tie)); }
                if (!ctor && m.Ret == typeof(PVoid)) return null;
                return Box(r);
            }
            static object? Arg(object? a, Type jt, Type net)
            {
                if (Prims.TryGetValue(jt, out var p))
                {
                    if (a is null) throw new java.lang.IllegalArgumentException("argument type mismatch");
                    return Widen(a, p.net, null) ?? throw new java.lang.IllegalArgumentException("argument type mismatch");
                }
                if (a is null) return null;
                if (net == typeof(object) && !BoxNames.ContainsKey(jt) && !jt.IsInstanceOfType(a) && jt != typeof(object)) throw new java.lang.IllegalArgumentException("argument type mismatch");
                if (!net.IsInstanceOfType(a)) throw new java.lang.IllegalArgumentException("argument type mismatch");
                if (BoxNames.ContainsKey(jt) && jt.IsPrimitive && a.GetType() != jt) throw new java.lang.IllegalArgumentException("argument type mismatch");
                return a;
            }
            /// Java widening primitive conversion (JLS 5.1.2) of a boxed value to the target primitive; null = not allowed
            internal static object? Widen(object? a, Type to, string? getName)
            {
                if (a is null) return null;
                var from = a.GetType();
                if (from == to) return a;
                object? r = (a, to) switch
                {
                    (sbyte b, var t) when t == typeof(short) => (short)b,
                    (sbyte b, var t) when t == typeof(int) => (int)b,
                    (sbyte b, var t) when t == typeof(long) => (long)b,
                    (sbyte b, var t) when t == typeof(float) => (float)b,
                    (sbyte b, var t) when t == typeof(double) => (double)b,
                    (short s, var t) when t == typeof(int) => (int)s,
                    (short s, var t) when t == typeof(long) => (long)s,
                    (short s, var t) when t == typeof(float) => (float)s,
                    (short s, var t) when t == typeof(double) => (double)s,
                    (char c, var t) when t == typeof(int) => (int)c,
                    (char c, var t) when t == typeof(long) => (long)c,
                    (char c, var t) when t == typeof(float) => (float)c,
                    (char c, var t) when t == typeof(double) => (double)c,
                    (int i, var t) when t == typeof(long) => (long)i,
                    (int i, var t) when t == typeof(float) => (float)i,
                    (int i, var t) when t == typeof(double) => (double)i,
                    (long l, var t) when t == typeof(float) => (float)l,
                    (long l, var t) when t == typeof(double) => (double)l,
                    (float f, var t) when t == typeof(double) => (double)f,
                    _ => null,
                };
                if (r is null && getName is not null) throw new java.lang.IllegalArgumentException("Attempt to get " + Rt.JClass.getName(from) + " field as " + getName);
                return r;
            }
            internal static object? Box(object? r) => r switch
            {
                int i => JInteger.valueOf(i), long l => JLong.valueOf(l), short s => JShort.valueOf(s), sbyte b => JByte.valueOf(b),
                char c => JCharacter.valueOf(c), bool z => JBoolean.valueOf(z), _ => r,
            };

            // ------------------------------------------------------------ fields
            static void FieldObj(Field f, object? obj)
            {
                if (Modifier.isStatic(f.F.Acc)) { RuntimeHelpers.RunClassConstructor(f.F.Owner.TypeHandle); return; }
                if (obj is null) throw new java.lang.NullPointerException("Cannot invoke \"Object.getClass()\" because \"obj\" is null");
                if (!f.F.Owner.IsInstanceOfType(obj))
                    throw new java.lang.IllegalArgumentException($"Can not get {Rt.JClass.getTypeName(f.F.Type)} field {Rt.JClass.getName(f.F.Owner)}.{f.F.Name} on {Rt.JClass.getName(obj.GetType())}");
            }
            internal static object? Get(Field f, object? obj) { CheckAccess(f, f.F.Owner, f.F.Acc); FieldObj(f, obj); return Box(f.F.Info.GetValue(Modifier.isStatic(f.F.Acc) ? null : obj)); }
            internal static object? GetPrim(Field f, object? obj, string want)
            {
                CheckAccess(f, f.F.Owner, f.F.Acc); FieldObj(f, obj);
                if (!Prims.ContainsKey(f.F.Type)) throw new java.lang.IllegalArgumentException($"Attempt to get {Rt.JClass.getTypeName(f.F.Type)} field \"{Rt.JClass.getName(f.F.Owner)}.{f.F.Name}\" with illegal data type conversion to {want}");
                return f.F.Info.GetValue(Modifier.isStatic(f.F.Acc) ? null : obj);
            }
            internal static void Set(Field f, object? obj, object? v, bool prim = false)
            {
                CheckAccess(f, f.F.Owner, f.F.Acc);
                bool fin = Modifier.isFinal(f.F.Acc);
                if (fin && (Modifier.isStatic(f.F.Acc) || !f.Acc))
                    throw new java.lang.IllegalAccessException($"Can not set {(Modifier.isStatic(f.F.Acc) ? "static " : "")}final {Rt.JClass.getTypeName(f.F.Type)} field {Rt.JClass.getName(f.F.Owner)}.{f.F.Name} to {(v is null ? "null value" : Rt.JClass.getName(v.GetType()))}");
                FieldObj(f, obj);
                object? cv;
                if (Prims.TryGetValue(f.F.Type, out var p))
                {
                    cv = Widen(v, p.net, null);
                    if (cv is null) throw new java.lang.IllegalArgumentException($"Can not set {Rt.JClass.getTypeName(f.F.Type)} field {Rt.JClass.getName(f.F.Owner)}.{f.F.Name} to {(v is null ? "null value" : Rt.JClass.getName(v.GetType()))}");
                }
                else
                {
                    if (v is not null && (!f.F.Info.FieldType.IsInstanceOfType(v) || BoxNames.ContainsKey(f.F.Type) && f.F.Type.IsPrimitive && v.GetType() != f.F.Type || !BoxNames.ContainsKey(f.F.Type) && f.F.Type != typeof(object) && !f.F.Type.IsInstanceOfType(v)))
                        throw new java.lang.IllegalArgumentException($"Can not set {Rt.JClass.getTypeName(f.F.Type)} field {Rt.JClass.getName(f.F.Owner)}.{f.F.Name} to {Rt.JClass.getName(v.GetType())}");
                    cv = v;
                }
                f.F.Info.SetValue(Modifier.isStatic(f.F.Acc) ? null : obj, cv);
            }
        }
    }
}
