// "Full JDK mode" (experimental, opt-in): JDK classes that J2Net does not implement itself are translated from the JDK that is
// installed on the user's own machine (its jmods/ folder, or its lib/modules image through the JDK's own `jimage` tool).
//   core (C#, this assembly)  java.lang.Object/String/Class/boxes, exceptions, Thread, reflection, java.lang.invoke, Unsafe ...
//   glue (Java, src/jdkglue)  own replacements for java.lang.System, SharedSecrets, ... and members missing in the core
//   JDK  (translated)         everything else; one assembly per module ("j2net.jdk.java.base"), cached on disk
// J2Net contains no JDK class: nothing of this works without a local JDK. See docs/FULL_JDK.md.
using System.IO.Compression;

namespace J2Net;

public static class Jdk
{
    public static string? Home { get; private set; }
    public static bool On => Home is not null;
    public static string Version { get; private set; } = "";

    /// translated JDK modules are kept here (J2NET_JDKCACHE, default: the user's cache folder)
    public static string CacheDir => Environment.GetEnvironmentVariable("J2NET_JDKCACHE") is { Length: > 0 } d ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "j2net", "jdk-cache");

    sealed class Module { public required string Name, File; public Dictionary<string, ZipArchiveEntry>? Classes; public ZipArchive? Zip; }
    static readonly List<Module> _mods = new();
    static readonly object _lock = new();

    /// switch the whole process to full JDK mode. Call before the first translation.
    public static void Enable(string home)
    {
        if (On) return;
        var jmods = Path.Combine(home, "jmods");
        if (!Directory.Exists(jmods)) throw new DirectoryNotFoundException($"{home}: no jmods folder (install the JDK package that has it, e.g. openjdk-25-jdk)");
        foreach (var f in Directory.GetFiles(jmods, "*.jmod").OrderBy(x => x, StringComparer.Ordinal))
            _mods.Add(new Module { Name = Path.GetFileNameWithoutExtension(f), File = f });
        if (_mods.Count == 0) throw new DirectoryNotFoundException($"{jmods}: no .jmod files");
        var rel = Path.Combine(home, "release");
        if (File.Exists(rel)) foreach (var l in File.ReadLines(rel)) if (l.StartsWith("JAVA_VERSION=", StringComparison.Ordinal)) Version = l[13..].Trim('"');
        Home = Path.GetFullPath(home);
    }

    /// shim types of java.util, java.io, ... are replaced by the JDK's own classes in this mode; only the core stays C#
    static readonly HashSet<string> CoreTypes = new(StringComparer.Ordinal)
    {
        "java/io/Serializable", "java/io/Closeable", "java/io/Flushable", "java/io/IOException", "java/io/FileNotFoundException", "java/io/UncheckedIOException",
        "java/lang/annotation/Annotation", "java/util/logging/Level$None",
    };
    static readonly HashSet<string> NotCore = new(StringComparer.Ordinal) { "java/lang/Iterable", "java/lang/Readable", "java/lang/System", "java/util/Objects" };
    public static bool IsCore(string n) => !NotCore.Contains(n) && (CoreTypes.Contains(n) || n.StartsWith("java/lang/", StringComparison.Ordinal) || n.StartsWith("java/util/function/", StringComparison.Ordinal)
        || n.StartsWith("jdk/internal/", StringComparison.Ordinal) || n.StartsWith("sun/", StringComparison.Ordinal) || !(n.StartsWith("java/", StringComparison.Ordinal) || n.StartsWith("javax/", StringComparison.Ordinal)));

    static Dictionary<string, ZipArchiveEntry> Classes(Module m)
    {
        lock (_lock)
        {
            if (m.Classes is not null) return m.Classes;
            var b = File.ReadAllBytes(m.File);   // jmod = 4 byte header ("JM", version) + zip
            m.Zip = new ZipArchive(new MemoryStream(b, 4, b.Length - 4, false));
            var d = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var e in m.Zip.Entries)
                if (e.FullName.StartsWith("classes/", StringComparison.Ordinal))
                    d[e.FullName[8..]] = e;
            return m.Classes = d;
        }
    }
    static byte[] Read(ZipArchiveEntry e) { lock (_lock) { using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms); return ms.ToArray(); } }

    public static IEnumerable<string> ModuleNames => _mods.Select(m => m.Name);
    public static string ModuleFile(string module) => _mods.First(m => m.Name == module).File;
    /// a resource (or class file) of a module, by its path inside the module; null if absent
    public static byte[]? Resource(string module, string path) => _mods.FirstOrDefault(m => m.Name == module) is { } m && Classes(m).TryGetValue(path, out var e) ? Read(e) : null;
    // package -> module and service -> providers of all modules, read once per JDK and kept in the cache folder
    static Dictionary<string, string>? _pkg; static readonly Dictionary<string, List<string>> _prov = new(StringComparer.Ordinal);
    static void Index()
    {
        lock (_lock)
        {
            if (_pkg is not null) return;
            var file = Path.Combine(CacheDir, "index-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Home + "|" + string.Join(";", _mods.Select(m => m.Name + new FileInfo(m.File).Length)))))[..16] + ".txt");
            var lines = new List<string>();
            if (File.Exists(file)) lines.AddRange(File.ReadLines(file));
            else
            {
                foreach (var m in _mods)
                {
                    bool had = m.Classes is not null;
                    foreach (var p in Classes(m).Keys.Where(k => k.EndsWith(".class", StringComparison.Ordinal) && k.Contains('/')).Select(k => k[..k.LastIndexOf('/')]).Distinct()) lines.Add("p " + p + " " + m.Name);
                    if (Resource(m.Name, "module-info.class") is { } mi) foreach (var (s, i) in Provides(ClassFile.Parse(mi))) lines.Add("s " + s + " " + i);
                    if (!had) { m.Classes = null; m.Zip?.Dispose(); m.Zip = null; }
                }
                try { Directory.CreateDirectory(CacheDir); File.WriteAllLines(file, lines); } catch (IOException) { }
            }
            _pkg = new(StringComparer.Ordinal);
            foreach (var l in lines) { var f = l.Split(' '); if (f[0] == "p") _pkg[f[1]] = f[2]; else { if (!_prov.TryGetValue(f[1], out var pl)) _prov[f[1]] = pl = new(); pl.Add(f[2]); } }
        }
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, HashSet<string>> _req = new(StringComparer.Ordinal);
    /// modules that a module's module-info requires, with the ones those pass on ("requires transitive" is not told apart)
    public static HashSet<string> Requires(string module) => _req.GetOrAdd(module, m0 =>
    {
        var res = new HashSet<string>(StringComparer.Ordinal);
        void Add(string m)
        {
            if (Resource(m, "module-info.class") is not { } mi) return;
            var cf = ClassFile.Parse(mi); if (!cf.OtherAttributes.TryGetValue("Module", out var b)) return;
            int p = 6; int U() { p += 2; return b[p - 2] << 8 | b[p - 1]; }
            for (int n = U(); n > 0; n--) { var r = cf.Utf8(cf.Cp[U()]!.A); p += 4; if (res.Add(r)) Add(r); }
        }
        Add(module); return res;
    });
    /// "provides S with I" entries of a module-info class (JVMS 4.7.25)
    static IEnumerable<(string, string)> Provides(ClassFile cf)
    {
        if (!cf.OtherAttributes.TryGetValue("Module", out var b)) yield break;
        int p = 6; int U() { p += 2; return b[p - 2] << 8 | b[p - 1]; }
        for (int n = U(); n > 0; n--) p += 6;                                                          // requires
        for (int k = 0; k < 2; k++) for (int n = U(); n > 0; n--) { p += 4; int c = U(); p += 2 * c; }   // exports, opens
        for (int n = U(); n > 0; n--) p += 2;                                                          // uses
        for (int n = U(); n > 0; n--) { var s = cf.ClassName(U()).Replace('/', '.'); for (int c = U(); c > 0; c--) yield return (s, cf.ClassName(U()).Replace('/', '.')); }
    }
    /// module that contains a class (internal name)
    public static string? ModuleOf(string cls)
    {
        int i = cls.LastIndexOf('/'); if (i < 0) return null;
        Index();
        return _pkg!.TryGetValue(cls[..i], out var mn) && Classes(_mods.First(m => m.Name == mn)).ContainsKey(cls + ".class") ? mn : null;
    }
    /// provider class names of a service: META-INF/services of the application, then the JDK's modules
    public static string[] Providers(string service)
    {
        var res = new List<string>();
        foreach (var f in Resources)
            if (f("META-INF/services/" + service) is { } b)
                foreach (var l in System.Text.Encoding.UTF8.GetString(b).Split('\n')) if (l.Split('#')[0].Trim() is { Length: > 0 } n && !res.Contains(n)) res.Add(n);
        Index();
        if (_prov.TryGetValue(service, out var jp)) res.AddRange(jp.Where(x => !res.Contains(x)));
        return res.ToArray();
    }

    /// class names (paths) of a module
    internal static IEnumerable<string> ClassPaths(string module) => Classes(_mods.First(m => m.Name == module)).Keys;

    /// a resource on the "class path" of the application: registered application jars, then the JDK modules
    public static readonly List<Func<string, byte[]?>> Resources = new();
    public static void AddResources(string jar)
    {
        if (!On) return;
        var z = new Lazy<ZipArchive>(() => ZipFile.OpenRead(jar));
        Resources.Add(p => { lock (_lock) { if (z.Value.GetEntry(p) is not { } e) return null; using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms); return ms.ToArray(); } });
    }
    public static byte[]? FindResource(string path)
    {
        foreach (var f in Resources) if (f(path) is { } b) return b;
        if (path.EndsWith(".class", StringComparison.Ordinal)) return null;
        foreach (var m in _mods) if (m.Classes is not null || m.Name == "java.base") if (Resource(m.Name, path) is { } b) return b;
        return null;
    }
    /// a JDK class from a translated module that the application ships as a dll (j2net build --jdk); null if there is none
    internal static Type? Shipped(string cls)
    {
        if (!On || Host.IsShimName(cls) || ModuleOf(cls) is not { } m) return null;
        try { return MetaStore.Of(System.Reflection.Assembly.Load(new System.Reflection.AssemblyName("j2net.lib.jdk." + m)))?.TypeOf(cls); }
        catch (System.Exception e) when (e is FileNotFoundException or FileLoadException) { return null; }
    }
}
