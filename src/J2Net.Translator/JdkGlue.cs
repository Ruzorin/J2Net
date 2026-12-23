// Full JDK mode, translation side: which classes of a JDK module are translated, and the glue (own Java code, src/jdkglue) that replaces
// or completes some of them.
using System.IO.Compression;

namespace J2Net;

static class JdkGlue
{
    static readonly object _lock = new();
    /// parts of java.base that are never translated: the class-file API and the java.lang.invoke implementation behind the core's own one
    static bool Skip(string n) => n.StartsWith("java/lang/invoke/", StringComparison.Ordinal) || n.StartsWith("jdk/internal/classfile/", StringComparison.Ordinal) || n.StartsWith("java/lang/classfile/", StringComparison.Ordinal)
        || n.StartsWith("jdk/internal/foreign/", StringComparison.Ordinal) || n.StartsWith("jdk/internal/vm/vector/", StringComparison.Ordinal);

    // glue classes (own Java code, compiled; embedded resource)
    static Dictionary<string, byte[]>? _glue;
    static Dictionary<string, byte[]> Glue()
    {
        lock (_lock)
        {
            if (_glue is not null) return _glue;
            _glue = new(StringComparer.Ordinal);
            using var s = Environment.GetEnvironmentVariable("J2NET_JDKGLUE") is { Length: > 0 } p ? File.OpenRead(p) : typeof(JdkGlue).Assembly.GetManifestResourceStream("jdkglue.jar");
            if (s is null) return _glue;
            using var z = new ZipArchive(s);
            foreach (var e in z.Entries)
                if (e.FullName.EndsWith(".class", StringComparison.Ordinal)) { using var es = e.Open(); using var ms = new MemoryStream(); es.CopyTo(ms); _glue[e.FullName[..^6]] = ms.ToArray(); }
            return _glue;
        }
    }
    /// glue class with extra or replaced members of a core class
    public static bool HasGlue(string owner) => (owner.StartsWith("java/lang/", StringComparison.Ordinal) || owner.StartsWith("java/util/function/", StringComparison.Ordinal)) && Glue().ContainsKey(GluePrefix + owner.Replace('/', '_'));
    static string? _gh;
    public static string GlueHash => _gh ??= Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Glue().OrderBy(x => x.Key, StringComparer.Ordinal).SelectMany(x => x.Value).ToArray()))[..16];

    /// members of the core's static helper classes that the core lacks are taken from the JDK's own class, translated under this prefix
    public const string Companion = "j2net/companion/", GluePrefix = "j2net/glue/", PatchPrefix = "j2net/patch/";
    static readonly string[] Companions = { "Integer", "Long", "Short", "Byte", "Character", "Boolean", "Double", "Float", "Math", "Number" };

    /// class names of a module as the translator sees it (without shadowed ones, with glue and companions)
    public static HashSet<string> ModuleClasses(string module)
    {
        var res = new HashSet<string>(StringComparer.Ordinal);
        foreach (var k in Jdk.ClassPaths(module))
        {
            if (!k.EndsWith(".class", StringComparison.Ordinal) || k.EndsWith("module-info.class", StringComparison.Ordinal)) continue;
            var n = k[..^6];
            if (!Skip(n) && !Host.IsShimName(n)) res.Add(n);
        }
        if (module == "java.base") { foreach (var g in Glue().Keys) res.Add(g); foreach (var c in Companions) res.Add(Companion + "java/lang/" + c); }
        return res;
    }

    public static ClassFile Parse(string module, string cls)
    {
        if (module == "java.base")
        {
            if (Glue().TryGetValue(cls, out var gb)) return ClassFile.Parse(gb);
            if (cls.StartsWith(Companion, StringComparison.Ordinal)) { var c = ClassFile.Parse(Jdk.Resource(module, cls[Companion.Length..] + ".class")!); c.Name = cls; c.SuperName = "java/lang/Object"; c.Interfaces.Clear(); return c; }
        }
        return ClassFile.Parse(Jdk.Resource(module, cls + ".class")!);
    }
}
