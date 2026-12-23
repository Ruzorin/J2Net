// Library jars (a "parent-first" class path): jars that an application compiles against but does not bundle (for example
// Gson or fastutil) are translated like any other jar (same Translator, persisted image, per-jar translation cache) into their
// own assembly "j2net.lib.<jar>", loaded before the application that needs it (on demand: a jar is loaded when a class being
// translated refers to one of its packages). Translated application images reference the library assembly by name;
// AssemblyResolve hands back the loaded one.
// Library classes the host already provides (types in a registered host assembly) are not translated: the host type wins,
// as a parent class loader's class wins on the JVM.
// Jars: J2NET_LIBS (path-separator-separated jars or folders), default <app folder>/j2net-libs/*.jar. Cache: J2NET_LIBCACHE,
// default <jar folder>/.j2net-cache ("off" disables it).
using System.IO.Compression;
using System.Reflection;

namespace J2Net;

public static class Libs
{
    sealed class Lib
    {
        public required string Jar, Name;
        public required HashSet<string> Classes;     // internal names (host-shadowed classes excluded)
        public required string[] Prefixes;           // package prefixes ("com/google/gson/")
        public Dictionary<string, Type>? Types;
        public Assembly? Asm;
        public bool Loading;
        public List<string> Problems = new();
    }
    static List<Lib>? _libs;
    static readonly object _lock = new();
    static readonly Dictionary<string, Type> _types = new(StringComparer.Ordinal);
    static readonly HashSet<Type> _libTypes = new();
    static readonly Dictionary<string, Assembly> _asms = new(StringComparer.Ordinal);
    static string? _fp;

    static List<Lib> All()
    {
        lock (_lock)
        {
            if (_libs is not null) return _libs;
            _libs = new();
            var spec = Environment.GetEnvironmentVariable("J2NET_LIBS");
            var paths = spec is { Length: > 0 } ? spec.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries) : new[] { Path.Combine(AppContext.BaseDirectory, "j2net-libs") };
            var jars = new List<string>();
            foreach (var p in paths)
                if (Directory.Exists(p)) jars.AddRange(Directory.GetFiles(p, "*.jar").OrderBy(x => x, StringComparer.Ordinal));
                else if (File.Exists(p)) jars.Add(p);
            foreach (var j in jars)
            {
                try
                {
                    using var z = ZipFile.OpenRead(j);
                    var cls = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var e in z.Entries)
                        if (e.FullName.EndsWith(".class", StringComparison.Ordinal) && !e.FullName.StartsWith("META-INF/", StringComparison.Ordinal) && !e.FullName.EndsWith("module-info.class", StringComparison.Ordinal))
                        {
                            var n = e.FullName[..^6];
                            if (Translator.HostType(n) is null) cls.Add(n);
                        }
                    if (cls.Count == 0) continue;
                    var pre = cls.Select(c => { var s = c.Split('/'); return string.Join('/', s.Take(Math.Min(3, s.Length - 1))) + "/"; }).Distinct().ToArray();
                    _libs.Add(new Lib { Jar = Path.GetFullPath(j), Name = Path.GetFileNameWithoutExtension(j), Classes = cls, Prefixes = pre });
                }
                catch (Exception e) { Console.Error.WriteLine($"library {j}: {e.Message}"); }
            }
            AppDomain.CurrentDomain.AssemblyResolve += (_, a) =>
            {
                var n = new AssemblyName(a.Name).Name ?? "";
                lock (_lock) if (_asms.TryGetValue(n, out var asm)) return asm;
                if (n.StartsWith("j2net.lib.", StringComparison.Ordinal) && All().FirstOrDefault(l => "j2net.lib." + l.Name == n) is { } lib) { Load(lib); return lib.Asm; }
                return null;
            };
            return _libs;
        }
    }

    /// configured libraries (name, jar, class count, loaded) for reports
    public static IEnumerable<(string Name, string Jar, int Classes, bool Loaded)> List() => All().Select(l => (l.Name, l.Jar, l.Classes.Count, l.Types is not null));

    /// identity of the configured library set (part of every application translation cache key)
    public static string Fingerprint()
    {
        lock (_lock)
        {
            if (_fp is not null) return _fp;
            return _fp = string.Join(";", All().Select(l => { var fi = new FileInfo(l.Jar); return l.Name + ":" + fi.Length + ":" + fi.LastWriteTimeUtc.Ticks; }));
        }
    }

    /// translated type of a library class (internal name); null if no loaded library has it
    public static Type? Find(string internalName) { lock (_lock) return _types.TryGetValue(internalName, out var t) ? t : null; }
    public static bool IsLibType(Type t) { lock (_lock) return _libTypes.Contains(t); }
    public static bool Owns(string internalName) => All().Any(l => l.Classes.Contains(internalName));

    /// load every library the given classes refer to (by package prefix in their constant pools); exclude: the library being built
    public static void EnsureFor(IEnumerable<ClassFile> cfs, string? exclude = null)
    {
        var libs = All().Where(l => l.Name != exclude && l.Types is null && !l.Loading).ToList();
        if (libs.Count == 0) return;
        var need = new HashSet<Lib>();
        foreach (var cf in cfs)
        {
            foreach (var e in cf.Cp)
                if (e?.Utf8 is { Length: > 4 } s)
                    foreach (var l in libs)
                        if (!need.Contains(l) && l.Prefixes.Any(p => s.Contains(p, StringComparison.Ordinal))) need.Add(l);
            if (need.Count == libs.Count) break;
        }
        foreach (var l in need) Load(l);
    }

    static void Load(Lib l)
    {
        lock (_lock)
        {
            if (l.Types is not null || l.Loading) return;
            l.Loading = true;
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var bytes = File.ReadAllBytes(l.Jar);
                var cacheEnv = Environment.GetEnvironmentVariable("J2NET_LIBCACHE");
                var cacheDir = cacheEnv == "off" ? null : cacheEnv ?? Path.Combine(Path.GetDirectoryName(l.Jar)!, ".j2net-cache");
                var tr = new Translator("j2net.lib." + l.Name, persisted: true) { LibName = l.Name };
                var key = cacheDir is null ? null : Translator.CacheKey(bytes, lib: true);
                var types = key is null ? null : tr.TryLoadCache(cacheDir!, key);
                bool cached = types is not null;
                if (types is null)
                {
                    using var z = new ZipArchive(new MemoryStream(bytes));
                    foreach (var e in z.Entries)
                        if (e.FullName.EndsWith(".class", StringComparison.Ordinal) && l.Classes.Contains(e.FullName[..^6]))
                        { using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms); tr.Add(ClassFile.Parse(ms.ToArray())); }
                    types = tr.Build();
                    if (key is not null)
                    {
                        tr.SaveCache(cacheDir!, key);
                        // a library image is large (fastutil: ~50 MB with its metadata): drop the stale ones (other host builds)
                        try { foreach (var f in Directory.GetFiles(cacheDir!, "j2net.lib." + l.Name + "-*")) if (!Path.GetFileName(f).Contains(key, StringComparison.Ordinal)) File.Delete(f); } catch (Exception) { }
                    }
                }
                if (Environment.GetEnvironmentVariable("J2NET_LIBJIT") == "1") { tr.JitCheck(types); foreach (var p in tr.Problems.Where(p => p.StartsWith("JIT ", StringComparison.Ordinal))) Console.Error.WriteLine("LIBJIT " + p); }
                l.Types = types; l.Problems = tr.Problems.ToList();
                if (Environment.GetEnvironmentVariable("J2NET_LIBPROBLEMS") is { Length: > 0 } pf) File.WriteAllLines(pf + "." + l.Name + ".txt", l.Problems);
                foreach (var (n, t) in types) { _types[n] = t; _libTypes.Add(t); }
                if (types.Count > 0) { l.Asm = types.Values.First().Assembly; _asms["j2net.lib." + l.Name] = l.Asm; }
                if (Environment.GetEnvironmentVariable("J2NET_LIBLOG") != "0")
                    Console.Error.WriteLine($"library {l.Name}: {types.Count} classes {(cached ? "from cache" : "translated")} ({sw.ElapsedMilliseconds} ms), {l.Problems.Count} problems");
            }
            finally { l.Loading = false; }
        }
    }

    /// problems of a loaded library (scan / compat reports)
    public static IReadOnlyList<string> ProblemsOf(string name) => All().FirstOrDefault(l => l.Name == name)?.Problems ?? new();
    public static void LoadAll() { foreach (var l in All()) Load(l); }
}
