// What the runtime knows about Java class names: which C# types stand in for which Java classes, and the metadata records of
// translated classes. Shared by the runtime (reflection, method handles) and the translator.
using System.Reflection;

namespace J2Net;

public sealed record MemberMeta(string Name, string Desc, int Access, int Token, string? Sig = null);
public sealed class ClassMeta
{
    public string Java { get; set; } = ""; public string Net { get; set; } = ""; public int Access { get; set; } public bool SelfComparable { get; set; } public List<MemberMeta> M { get; set; } = new(); public List<MemberMeta> F { get; set; } = new();
    // generic signature, nesting kind ('m' member, 'l' local, 'a' anonymous, "" top level), declaring/enclosing
    // class, record components (name, descriptor, generic signature)
    /// resolved annotations by member key ("" = class, name + descriptor, "f:" + field, "d:" + method = default value)
    public Dictionary<string, byte[]> Ann { get; set; } = new();
    public string? Sig { get; set; } public string Kind { get; set; } = ""; public string? Outer { get; set; } public List<MemberMeta>? Rec { get; set; }
}

public static class Host
{
    /// installed by the translator: loads a class of a library or JDK module that is not loaded yet (translating it if needed)
    public static Func<string, Type?>? LoadClass;

    /// .NET assemblies that provide Java types by name (the JDK shim in this assembly, java.*), first match wins. An embedding
    /// application can register its own assembly of C# types named like Java classes (e.g. an API the translated jar
    /// compiles against); translated classes can call, extend and implement them. Register before the first translation.
    public static readonly List<Assembly> HostAssemblies = new() { typeof(Host).Assembly };
    public static bool IsHost(Assembly a) => HostAssemblies.Contains(a);

    /// host type of a Java internal name in the host assembly (C# nested types use '+')
    public static Type? HostType(string internalName) { if (Jdk.On && !Jdk.IsCore(internalName)) return null; var n = internalName.Replace('/', '.').Replace('$', '+'); foreach (var a in HostAssemblies) if (a.GetType(n) is { } t) return t; return null; }
    /// Shim static classes: methods of these Java classes are static helpers (instance receiver = first parameter)
    internal static readonly Dictionary<string, Type> ShimStatics = ShimStaticsOf();
    static Dictionary<string, Type> ShimStaticsOf()
    {
        var d = AllShimStatics;
        if (Jdk.On) foreach (var k in d.Keys.Where(k => !Jdk.IsCore(k)).ToList()) d.Remove(k);
        return d;
    }
    /// a class the C# core provides (never taken from the JDK)
    internal static bool IsShimName(string n) => HostType(n) is not null || ShimStatics.ContainsKey(n) || Boxed.ContainsKey(n) || VirtualItf.Contains(n) || n == "java/lang/Class";
    static Dictionary<string, Type> AllShimStatics => new()
    {
        ["java/lang/Object"] = typeof(Rt.JObj), ["java/lang/String"] = typeof(Rt.JString), ["java/lang/Integer"] = typeof(Rt.JInteger),
        ["java/lang/Long"] = typeof(Rt.JLong), ["java/lang/Boolean"] = typeof(Rt.JBoolean), ["java/lang/Double"] = typeof(Rt.JDouble),
        ["java/lang/Float"] = typeof(Rt.JFloat), ["java/lang/Character"] = typeof(Rt.JCharacter), ["java/lang/Math"] = typeof(Rt.JMath),
        ["java/lang/System"] = typeof(Rt.JSystem), ["java/util/Objects"] = typeof(Rt.JObjects),
        ["java/lang/Short"] = typeof(Rt.JShort), ["java/lang/Byte"] = typeof(Rt.JByte), ["java/lang/Class"] = typeof(Rt.JClass),
        ["java/lang/Number"] = typeof(Rt.JNumber), ["java/lang/CharSequence"] = typeof(Rt.JCharSequence), ["java/lang/Comparable"] = typeof(Rt.JComparable),
        ["java/lang/reflect/Type"] = typeof(Rt.JReflType),
    };
    /// Java types that .NET strings / boxed primitives implement only virtually: instanceof / checkcast go through Rt.InstOf
    internal static readonly HashSet<string> VirtualItf = new() { "java/lang/Comparable", "java/lang/CharSequence", "java/lang/Number", "java/io/Serializable", "java/lang/reflect/Type", "java/lang/reflect/GenericDeclaration", "java/lang/reflect/AnnotatedElement" };
    /// boxed Java types -> the .NET primitive a boxed value carries (used by instanceof); the static type is 'object'
    internal static readonly Dictionary<string, Type> Boxed = new()
    {
        ["java/lang/Integer"] = typeof(int), ["java/lang/Long"] = typeof(long), ["java/lang/Boolean"] = typeof(bool), ["java/lang/Double"] = typeof(double),
        ["java/lang/Float"] = typeof(float), ["java/lang/Character"] = typeof(char), ["java/lang/Short"] = typeof(short), ["java/lang/Byte"] = typeof(sbyte),
        ["java/lang/Number"] = typeof(object), ["java/lang/CharSequence"] = typeof(object),
        // implemented by java.lang.Class (System.Type) in Java: static type object, virtual instanceof
        ["java/lang/reflect/Type"] = typeof(object), ["java/lang/reflect/GenericDeclaration"] = typeof(object), ["java/lang/reflect/AnnotatedElement"] = typeof(object),
    };

    /// static helper of a core class (method handles on String, Integer, Object ...)
    internal static MethodInfo? CoreMethod(Type c, string name, Type[] ps, bool isStatic) => CoreHelper(c) is { } st ? st.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, isStatic ? ps : ps.Prepend(c == typeof(string) || c == typeof(Type) ? c : typeof(object)).ToArray(), null) : null;
    internal static Type? CoreHelper(Type c) => ShimStatics.TryGetValue(Rt.JClass.getName(c).Replace('.', '/'), out var st) ? st : null;

    internal static string Suffixed(string name, string desc)
    {
        uint h = 2166136261; foreach (var ch in desc.AsSpan(0, desc.IndexOf(')') + 1)) h = (h ^ ch) * 16777619;
        return name + "$j2n" + h.ToString("x8");
    }

    internal static void Publish1(ClassMeta c, Type rt)
    {
        // Java-named metadata (name, descriptor, access) of every translated member
        Rt.Refl.RegisterExtra(rt, new Rt.Refl.ClassExtra { Ann = c.Ann, Sig = c.Sig, Kind = c.Kind, Outer = c.Outer,
            MemberSigs = c.M.Where(m => m.Sig is not null).Select(m => (m.Name + m.Desc, m.Sig!)).Concat(c.F.Where(f => f.Sig is not null).Select(f => ("f:" + f.Name, f.Sig!))).ToList(),
            Rec = c.Rec?.Select(r => (r.Name, r.Desc, r.Sig)).ToList() });
        // "implements Comparable<Self>" (HashMap tree bins compare such keys, JDK: HashMap.comparableClassFor)
        if (c.SelfComparable) Rt.SelfComparable[rt] = true;
        Rt.Refl.Register(rt, c.Java, c.Access, c.M.Select(m => (m.Name, m.Desc, m.Access, m.Token)), c.F.Select(f => (f.Name, f.Desc, f.Access, f.Token)));
    }

}
