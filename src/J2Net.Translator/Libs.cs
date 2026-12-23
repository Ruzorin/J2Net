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
    /// assembly name prefix of translated libraries (the build command names the assemblies like their jars)
    public static string Prefix = "j2net.lib.";
    sealed class Lib
    {
        public required string Jar, Name;
        public string AsmName => (Module is null ? Prefix : "j2net.lib.") + Name;
        public required HashSet<string> Classes;     // internal names (host-shadowed classes excluded)
        public string? Module;                       // full JDK mode: module of the local JDK (Jar = its .jmod)
        public MetaStore? Types;
        public Assembly? Asm;
        public bool Loading;
        public List<string> Problems = new(); public byte[]? Image, Meta;
    }
    static List<Lib>? _libs;
    static readonly object _lock = new();
    static readonly List<MetaStore> _loaded = new();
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
            foreach (var m in Jdk.ModuleNames)
                _libs.Add(new Lib { Module = m, Jar = Jdk.ModuleFile(m), Name = "jdk." + m, Classes = new() });
            foreach (var p in paths)
                if (Directory.Exists(p)) jars.AddRange(Directory.GetFiles(p, "*.jar").OrderBy(x => x, StringComparer.Ordinal));
                else if (File.Exists(p)) jars.Add(p);
            var owned = new HashSet<string>(StringComparer.Ordinal);
            foreach (var j in jars)
            {
                try
                {
                    Jdk.AddResources(j);
                    using var z = ZipFile.OpenRead(j);
                    var cls = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var e in z.Entries)
                        if (e.FullName.EndsWith(".class", StringComparison.Ordinal) && !e.FullName.StartsWith("META-INF/", StringComparison.Ordinal) && !e.FullName.EndsWith("module-info.class", StringComparison.Ordinal))
                        {
                            var n = e.FullName[..^6];
                            if (Host.HostType(n) is null && owned.Add(n)) cls.Add(n);   // the first jar on the path wins
                        }
                    if (cls.Count == 0) continue;
                    _libs.Add(new Lib { Jar = Path.GetFullPath(j), Name = Path.GetFileNameWithoutExtension(j), Classes = cls });
                }
                catch (Exception e) { Console.Error.WriteLine($"library {j}: {e.Message}"); }
            }
            AppDomain.CurrentDomain.AssemblyResolve += (_, a) =>
            {
                var n = new AssemblyName(a.Name).Name ?? "";
                lock (_lock) if (_asms.TryGetValue(n, out var asm)) return asm;
                if (n.StartsWith(Prefix, StringComparison.Ordinal) && All().FirstOrDefault(l => l.AsmName == n) is { } lib) { Load(lib); return lib.Asm; }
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
    public static Type? Find(string internalName) { lock (_lock) foreach (var s in _loaded) if (s.TypeOf(internalName) is { } t) return t; return null; }
    public static bool IsLibType(Type t) => MetaStore.Of(t.Assembly) is { } s && _loaded.Contains(s);

    /// load every library the given classes refer to (by package prefix in their constant pools); exclude: the library being built
    public static void EnsureFor(IEnumerable<ClassFile> cfs, string? exclude = null)
    {
        if (Jdk.On) { var seen = cfs as ICollection<ClassFile> ?? cfs.ToList(); foreach (var m in JdkModulesOf(seen)) if (All().First(l => l.Module == m) is var jl && jl.Name != exclude) Load(jl); }
        var libs = All().Where(l => l.Module is null && l.Name != exclude && l.Types is null && !l.Loading).ToList();
        if (libs.Count == 0) return;
        foreach (var l in Referenced(cfs, libs)) Load(l);
    }

    /// JDK modules the classes refer to (java.base always); a class of a module nobody loaded yet, by constant pool class entries
    static IEnumerable<string> JdkModulesOf(ICollection<ClassFile> cfs)
    {
        var res = new SortedSet<string>(StringComparer.Ordinal) { "java.base" }; var own = cfs.Select(c => c.Name).ToHashSet(StringComparer.Ordinal); var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var cf in cfs)
            foreach (var e in cf.Cp)
                if (e is { Tag: CpTag.Class } && cf.Utf8(e.A).TrimStart('[') is var n0 && (n0.StartsWith('L') && n0.EndsWith(';') ? n0[1..^1] : n0) is var n && n.Contains('/') && seen.Add(n) && !own.Contains(n)
                    && Find(n) is null && Host.HostType(n) is null && Jdk.ModuleOf(n) is { } m) res.Add(m);
        return res;
    }

    /// the libraries among 'libs' whose classes the given classes name
    static HashSet<Lib> Referenced(IEnumerable<ClassFile> cfs, List<Lib> libs)
    {
        // a library is needed when a class it contains is named: in a class entry or in a descriptor (package names are not enough,
        // libraries can share a package)
        var need = new HashSet<Lib>(); var seenNames = new HashSet<string>(StringComparer.Ordinal);
        void Name(string n) { if (seenNames.Add(n)) foreach (var l in libs) if (l.Classes.Contains(n)) need.Add(l); }
        foreach (var cf in cfs)
        {
            foreach (var e in cf.Cp)
            {
                if (e is { Tag: CpTag.Class } && !cf.Utf8(e.A).StartsWith('[')) Name(cf.Utf8(e.A));
                else if (e?.Utf8 is { Length: > 3 } s && s[0] is '(' or 'L' or '[')
                    for (int i = s.IndexOf('L'); i >= 0;) { int q = s.IndexOfAny(DescEnd, i); if (q < 0) break; Name(s[(i + 1)..q]); i = s.IndexOf('L', q); }
            }
            if (need.Count == libs.Count) break;
        }
        return need;
    }
    static List<ClassFile> ParseAll(Lib l)
    {
        var res = new List<ClassFile>();
        using var z = ZipFile.OpenRead(l.Jar);
        foreach (var e in z.Entries)
            if (e.FullName.EndsWith(".class", StringComparison.Ordinal) && l.Classes.Contains(e.FullName[..^6]))
            { using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms); res.Add(ClassFile.Parse(ms.ToArray())); }
        return res;
    }

    static readonly char[] DescEnd = { ';', '<' };
    internal static void Init() => Host.LoadClass ??= n => LoadLibClass(n) ?? (Jdk.On ? LoadJdkClass(n) : null);
    /// a class of a library that is not loaded yet (Class.forName)
    public static Type? LoadLibClass(string n)
    {
        if (All().FirstOrDefault(l => l.Module is null && l.Types is null && !l.Loading && l.Classes.Contains(n)) is not { } lib) return null;
        Load(lib); return lib.Types?.TypeOf(n);
    }
    /// a class of a JDK module that is not loaded yet (Class.forName, ServiceLoader)
    public static Type? LoadJdkClass(string n)
    {
        if (n.StartsWith('[') || Host.IsShimName(n) || Jdk.ModuleOf(n) is not { } m || All().First(l => l.Module == m) is not { Types: null, Loading: false } lib) return null;
        Load(lib); return lib.Types?.TypeOf(n);
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _noClass = new(StringComparer.Ordinal);
    /// a JDK class that is named in descriptors only (getParentLogger()Ljava/util/logging/Logger;): its module is not loaded by EnsureFor, and
    /// mapping the class to Object would break the override of a JDK method. A JDK module loads only modules that it requires.
    internal static Type? FromDescriptor(string n, string? building)
    {
        if (n.StartsWith('[') || _noClass.ContainsKey(n)) return null;
        var m = Host.IsShimName(n) ? null : Jdk.ModuleOf(n);
        if (m is null) { _noClass[n] = true; return null; }
        if (building is not null && building.StartsWith("jdk.", StringComparison.Ordinal) && !Jdk.Requires(building[4..]).Contains(m)) return null;
        return LoadJdkClass(n);
    }

    /// load a JDK module by name (build command: modules that are only reached by name, for example jdk.localedata)
    public static void LoadModule(string module) => Load(All().FirstOrDefault(l => l.Module == module) ?? throw new ArgumentException("no JDK module " + module));

    static MetaStore? Shipped(string asm) { try { return AppContext.TryGetSwitch("J2Net.NoShippedJdk", out var no) && no ? null : MetaStore.Of(Assembly.Load(new AssemblyName(asm))); } catch (System.Exception e) when (e is FileNotFoundException or FileLoadException) { return null; } }

    static void Load(Lib l)
    {
        lock (_lock)
        {
            if (l.Types is not null || l.Loading) return;
            l.Loading = true; var merged = new List<Lib>();
            try
            {
                // an application that ships its translated JDK modules (j2net build --jdk) already has them
                if (l.Module is not null && !KeepImages && Shipped(l.AsmName) is { } sh) { l.Types = sh; l.Asm = sh.Asm; _loaded.Add(sh); return; }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var bytes = l.Module is null ? File.ReadAllBytes(l.Jar) : System.Text.Encoding.UTF8.GetBytes(l.Module + "|" + new FileInfo(l.Jar).Length + "|" + new FileInfo(l.Jar).LastWriteTimeUtc.Ticks);
                var cacheEnv = Environment.GetEnvironmentVariable("J2NET_LIBCACHE");
                var cacheDir = cacheEnv == "off" && l.Module is null ? null : cacheEnv == "off" ? Jdk.CacheDir : cacheEnv ?? (l.Module is null ? Path.Combine(Path.GetDirectoryName(l.Jar)!, ".j2net-cache") : Jdk.CacheDir);
                var tr = new Translator(l.AsmName, persisted: true) { LibName = l.Name };
                var key = cacheDir is null ? null : Translator.CacheKey(l.Module is null ? bytes.Concat(System.Text.Encoding.UTF8.GetBytes(Fingerprint())).ToArray() : bytes, lib: true)   /* a jar's translation depends on the jars around it */;
                var types = key is null ? null : tr.TryLoadStore(cacheDir!, key);
                bool cached = types is not null;
                if (cached && KeepImages) { l.Image = File.ReadAllBytes(types!.Asm.Location); l.Meta = File.ReadAllBytes(Path.ChangeExtension(types.Asm.Location, ".meta")); }
                if (types is null)
                {
                    if (l.Module is not null) foreach (var c in JdkGlue.ModuleClasses(l.Module).OrderBy(x => x, StringComparer.Ordinal)) tr.Add(JdkGlue.Parse(l.Module, c));
                    else
                    {
                        var own = ParseAll(l); foreach (var c in own) tr.Add(c);
                        // two jars that use each other (slf4j-api 1.x and its binding) go into one assembly
                        foreach (var o in Referenced(own, _libs!.Where(x => x != l && x.Module is null && x.Types is null && !x.Loading).ToList()))
                            if (ParseAll(o) is var oc && Referenced(oc, new() { l }).Count > 0) { foreach (var c in oc) tr.Add(c); o.Loading = true; merged.Add(o); }
                    }
                    tr.Build(); types = tr.Store!; if (KeepImages) { l.Image = tr.Image; l.Meta = tr.MetaBytes(); }
                    if (key is not null)
                    {
                        tr.SaveCache(cacheDir!, key);
                        // a library image is large (fastutil: ~50 MB with its metadata): drop the stale ones (other host builds)
                        try { foreach (var f in Directory.GetFiles(cacheDir!, l.AsmName + "-*")) if (!Path.GetFileName(f).Contains(key, StringComparison.Ordinal)) File.Delete(f); } catch (Exception) { }
                    }
                }
                if (Environment.GetEnvironmentVariable("J2NET_LIBJIT") == "1") { tr.JitCheck(types.Classes.ToDictionary(c => c, c => types.TypeOf(c)!)); foreach (var p in tr.Problems.Where(p => p.StartsWith("JIT ", StringComparison.Ordinal))) Console.Error.WriteLine("LIBJIT " + p); }
                l.Types = types; l.Problems = tr.Problems.ToList();
                if (Environment.GetEnvironmentVariable("J2NET_LIBPROBLEMS") is { Length: > 0 } pf) File.WriteAllLines(pf + "." + l.Name + ".txt", l.Problems);
                if (types.Classes.Count > 0) { _loaded.Add(types); l.Asm = types.Asm; _asms[l.AsmName] = l.Asm; }
                if (Environment.GetEnvironmentVariable("J2NET_LIBLOG") != "0")
                    Console.Error.WriteLine($"library {l.Name}: {types.Classes.Count} classes {(cached ? "from cache" : "translated")} ({sw.ElapsedMilliseconds} ms), {l.Problems.Count} problems");
            }
            finally
            {
                l.Loading = false; foreach (var o in merged) o.Loading = false;
                if (l.Types is { } lt) foreach (var o in _libs!) if (o.Types is null && o.Classes.Count > 0 && lt.Has(o.Classes.First())) { o.Types = lt; o.Asm = lt.Asm; _asms[o.AsmName] = lt.Asm; }
            }
        }
    }

    /// keep the translated images in memory (build command)
    public static bool KeepImages;
    public static IEnumerable<(string Name, string Jar, byte[] Image, byte[] Meta, IReadOnlyList<string> Problems)> Images() => All().Where(l => l.Image is not null).Select(l => (l.AsmName, l.Jar, l.Image!, l.Meta!, (IReadOnlyList<string>)l.Problems));

    /// problems of a loaded library (scan / compat reports)
    public static IReadOnlyList<string> ProblemsOf(string name) => All().FirstOrDefault(l => l.Name == name)?.Problems ?? new();
    public static void LoadAll() { foreach (var l in All()) if (l.Module is null) Load(l); }
}
