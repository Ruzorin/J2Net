// j2net command-line tool: translate Java class files (jar) to .NET IL and run or save the result.
using System.IO.Compression;
using System.Reflection;
using System.Text;
using J2Net;

namespace J2Net.Cli;

static class Program
{
    const string Usage = """
        j2net - Java bytecode (up to Java 25) to .NET IL translator

        usage:
          j2net run <app.jar> [options] [--] [args...]     translate and run main(String[]) (Main-Class or --main)
          j2net call <app.jar> <class> [method]            run a static no-arg method that returns String; print the result
          j2net translate <app.jar> [-o <dir>] [options]   write the translated assembly <dir>/<name>.dll (+ <name>.classes.json)
          j2net build <jar> [jar...] -o <dir>              translate every jar into <dir>/<jar name>.dll; the jars may use each other
          j2net retarget <in.dll> [-o <out.dll>] [--ref <dir>]  make a translated dll referenceable at compile time
          j2net scan <app.jar> [options]                   translate, JIT every method, list problems and bytecode features
          j2net dump <file.class | app.jar!/pkg/Cls.class> print a class file summary

        options:
          --main <class>      main class (default: Main-Class of META-INF/MANIFEST.MF)
          --cp <jars>         more application jars, translated into the same assembly (path-separator separated)
          --lib <jars|dirs>   library jars translated into their own assemblies, loaded on demand (same as J2NET_LIBS)
          --jdk <path>        EXPERIMENTAL: take JDK classes that J2Net lacks from this local JDK (docs/FULL_JDK.md)
          --modules <a,b>     (build --jdk) also write these JDK modules (only reached by name, e.g. jdk.localedata)
          --cache <dir>       reuse/fill a translation cache (keyed by jar bytes, translator version and host build)
          --no-jit-check      (call/run) skip JIT-checking every method before running
          --ref <dir|none>    (translate/retarget) reference assemblies to point framework references at, so that the
                              dll can be referenced by a normal .NET project (default: the installed
                              Microsoft.NETCore.App.Ref pack of this runtime; none = keep System.Private.CoreLib)
        """;

    static int Main(string[] argv)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (argv.Length < 2) { Console.Error.Write(Usage); return 2; }
        var cmd = argv[0];
        var o = Opts.Parse(argv.Skip(1).ToArray());
        if ((o.Jdk ?? Environment.GetEnvironmentVariable("J2NET_JDK")) is { Length: > 0 } jh) try { J2Net.Jdk.Enable(jh); } catch (IOException e) { return Bad(e.Message); }
        if (o.Lib is not null) Environment.SetEnvironmentVariable("J2NET_LIBS", o.Lib);
        try
        {
            return cmd switch
            {
                "run" => Run(o),
                "call" => Call(o),
                "translate" => Translate(o),
                "build" => Build(o),
                "retarget" => RetargetCmd(o),
                "scan" => Scan(o),
                "dump" => Dump(o),
                _ => Bad($"unknown command '{cmd}'"),
            };
        }
        catch (UsageException e) { return Bad(e.Message); }
    }

    static int Bad(string m) { Console.Error.WriteLine("j2net: " + m); Console.Error.Write(Usage); return 2; }

    sealed class UsageException(string m) : Exception(m);

    sealed class Opts
    {
        public string Jar = "";
        public List<string> Pos = new(), Rest = new();
        public string? Main, Cp, Lib, Cache, Out, Ref, Jdk, Modules;
        public bool NoJit;
        public static Opts Parse(string[] a)
        {
            var o = new Opts();
            for (int i = 0; i < a.Length; i++)
            {
                string Next() => i + 1 < a.Length ? a[++i] : throw new UsageException($"{a[i]} needs a value");
                switch (a[i])
                {
                    case "--": o.Rest.AddRange(a[(i + 1)..]); i = a.Length; break;
                    case "--main": o.Main = Next(); break;
                    case "--cp": o.Cp = Next(); break;
                    case "--lib": o.Lib = Next(); break;
                    case "--modules": o.Modules = Next(); break;
                    case "--jdk": o.Jdk = Next(); break;
                    case "--cache": o.Cache = Next(); break;
                    case "-o": case "--out": o.Out = Next(); break;
                    case "--no-jit-check": o.NoJit = true; break;
                    case "--ref": o.Ref = Next(); break;
                    default:
                        if (o.Jar == "") o.Jar = a[i];
                        else if (a[i].StartsWith("--", StringComparison.Ordinal) && o.Rest.Count == 0) throw new UsageException("unknown option " + a[i]);
                        else o.Pos.Add(a[i]);
                        break;
                }
            }
            if (o.Jar == "") throw new UsageException("no jar given");
            return o;
        }
        public IEnumerable<string> Jars() => new[] { Jar }.Concat((Cp ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries));
    }

    /// translate the jar (+ --cp jars) into one assembly; returns Java internal name -> .NET type
    static (Translator Tr, Dictionary<string, Type> Types) Load(Opts o, bool persisted)
    {
        var name = Path.GetFileNameWithoutExtension(o.Jar);
        persisted |= o.Cache is not null;
        var tr = new Translator(name, persisted);
        string? key = null;
        if (o.Cache is not null)
        {
            using var all = new MemoryStream();
            foreach (var j in o.Jars()) all.Write(File.ReadAllBytes(j));
            key = Translator.CacheKey(all.ToArray());
            if (tr.TryLoadCache(o.Cache, key) is { } cached) return (tr, cached);
        }
        foreach (var j in o.Jars())
        {
            J2Net.Jdk.AddResources(j);
            using var zip = ZipFile.OpenRead(j);
            foreach (var e in zip.Entries)
            {
                if (!e.FullName.EndsWith(".class", StringComparison.Ordinal) || e.FullName.StartsWith("META-INF/", StringComparison.Ordinal) || e.FullName.EndsWith("module-info.class", StringComparison.Ordinal)) continue;
                using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms);
                tr.Add(ClassFile.Parse(ms.ToArray()));
            }
        }
        var types = tr.Build();
        if (key is not null) tr.SaveCache(o.Cache!, key);
        return (tr, types);
    }

    static void ReportProblems(Translator tr, bool all)
    {
        foreach (var p in tr.Problems) if (all || p.StartsWith("JIT ", StringComparison.Ordinal)) Console.Error.WriteLine("j2net: problem: " + p);
    }

    static string? ManifestMain(string jar)
    {
        using var zip = ZipFile.OpenRead(jar);
        var mf = zip.GetEntry("META-INF/MANIFEST.MF");
        if (mf is null) return null;
        using var r = new StreamReader(mf.Open());
        string? line;
        while ((line = r.ReadLine()) is not null)
            if (line.StartsWith("Main-Class:", StringComparison.OrdinalIgnoreCase)) return line[11..].Trim();
        return null;
    }

    /// run a translated method the way the java launcher would: an uncaught Java exception is printed with its causes, exit 1
    static int Invoke(Func<object?> f, Action<object?>? onResult = null)
    {
        try { var r = f(); onResult?.Invoke(r); Console.Out.Flush(); return 0; }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            Console.Out.Flush();
            var t = Rt.Exc.J(e.InnerException);
            Console.Error.Write("Exception in thread \"main\" ");
            t.printStackTrace();
            if (Environment.GetEnvironmentVariable("J2NET_STACK") == "1") Console.Error.WriteLine(e.InnerException);
            return 1;
        }
    }

    static int Run(Opts o)
    {
        var main = o.Main ?? ManifestMain(o.Jar) ?? throw new UsageException("no Main-Class in the manifest; pass --main <class>");
        var (tr, types) = Load(o, false);
        if (!o.NoJit) tr.JitCheck(types);
        ReportProblems(tr, false);
        if (!types.TryGetValue(main.Replace('.', '/'), out var t)) throw new UsageException($"class {main} not found in {o.Jar}");
        var m = t.GetMethod("main", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string[]) }, null)
            ?? throw new UsageException($"{main} has no public static void main(String[])");
        var args = o.Pos.Concat(o.Rest).ToArray();
        return Invoke(() => m.Invoke(null, new object[] { args }));
    }

    static int Call(Opts o)
    {
        if (o.Pos.Count < 1) throw new UsageException("call needs <class> [method]");
        var (tr, types) = Load(o, false);
        if (!o.NoJit) tr.JitCheck(types);
        ReportProblems(tr, false);
        var cls = o.Pos[0].Replace('.', '/');
        if (!types.TryGetValue(cls, out var t)) throw new UsageException($"class {o.Pos[0]} not found");
        var m = t.GetMethod(o.Pos.Count > 1 ? o.Pos[1] : "run", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes)
            ?? throw new UsageException("method not found");
        return Invoke(() => m.Invoke(null, null), r => Console.Write(r as string ?? Rt.Str(r)));
    }

    static int Translate(Opts o)
    {
        var dir = o.Out ?? ".";
        var (tr, types) = Load(o, true);
        ReportProblems(tr, true);
        if (tr.Image is null) { Console.Error.WriteLine("j2net: no image (cache hit: run without --cache to write a fresh one)"); return 1; }
        Directory.CreateDirectory(dir);
        var name = Path.GetFileNameWithoutExtension(o.Jar);
        var image = tr.Image;
        string? refDir = RefDir(o);
        if (refDir is not null) image = J2Net.Retarget.Rewrite(image, refDir, new Dictionary<string, byte[]> { [MetaStore.ResourceName] = tr.MetaBytes() });
        File.WriteAllBytes(Path.Combine(dir, name + ".dll"), image);
        var map = types.OrderBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value.FullName);
        File.WriteAllText(Path.Combine(dir, name + ".classes.json"), System.Text.Json.JsonSerializer.Serialize(map, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"{types.Count} classes -> {Path.Combine(dir, name + ".dll")} ({image.Length / 1024} KiB), {tr.Problems.Count} problems" + (refDir is null ? " (references System.Private.CoreLib)" : ""));
        return 0;
    }

    /// every jar becomes one dll (used by the MSBuild integration): messages in MSBuild's canonical format
    static int Build(Opts o)
    {
        var dir = o.Out ?? throw new UsageException("build needs -o <dir>");
        var jars = o.Pos.Prepend(o.Jar).Select(Path.GetFullPath).ToList();
        foreach (var j in jars) if (!File.Exists(j)) { Console.Error.WriteLine($"{j} : error J2N001: jar not found"); return 1; }
        foreach (var g in jars.GroupBy(j => Path.GetFileNameWithoutExtension(j), StringComparer.OrdinalIgnoreCase)) if (g.Count() > 1) { Console.Error.WriteLine($"{g.Last()} : error J2N002: two jars named {g.Key}"); return 1; }
        var refDir = RefDir(o) ?? throw new UsageException("no reference assemblies found: pass --ref <dir>");
        Environment.SetEnvironmentVariable("J2NET_LIBS", string.Join(Path.PathSeparator, jars)); Environment.SetEnvironmentVariable("J2NET_LIBCACHE", "off"); Environment.SetEnvironmentVariable("J2NET_LIBLOG", "0");
        Libs.Prefix = ""; Libs.KeepImages = true; Libs.LoadAll();
        foreach (var m in (o.Modules ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)) try { Libs.LoadModule(m); } catch (ArgumentException e) { throw new UsageException(e.Message); }
        Directory.CreateDirectory(dir);
        // dlls of an earlier build here (each has its problems file); other files in the folder are not ours
        foreach (var f in Directory.GetFiles(dir, "*.dll")) if (File.Exists(Path.ChangeExtension(f, ".problems.txt"))) File.Delete(f);
        foreach (var (name, jar, image, meta, problems) in Libs.Images())
        {
            File.WriteAllBytes(Path.Combine(dir, name + ".dll"), J2Net.Retarget.Rewrite(image, refDir, new Dictionary<string, byte[]> { [MetaStore.ResourceName] = meta }));
            File.WriteAllLines(Path.Combine(dir, name + ".problems.txt"), problems);
            Console.WriteLine($"{Path.GetFileName(jar)} -> {name}.dll" + (problems.Count > 0 ? $" ({problems.Count} unsupported places, see {Path.Combine(dir, name + ".problems.txt")})" : ""));
        }
        return 0;
    }

    static string? RefDir(Opts o) => o.Ref switch
    {
        "none" => null,
        null => J2Net.Retarget.DefaultRefDir(),
        var d => Directory.Exists(d) ? d : throw new UsageException("--ref: no such directory " + d),
    };

    static int RetargetCmd(Opts o)
    {
        var refDir = RefDir(o) ?? throw new UsageException("no reference assemblies found: pass --ref <dir>");
        var output = o.Out ?? o.Jar;
        File.WriteAllBytes(output, J2Net.Retarget.Rewrite(File.ReadAllBytes(o.Jar), refDir));
        Console.WriteLine($"{o.Jar} -> {output} (references from {refDir})");
        return 0;
    }

    static int Scan(Opts o)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var (tr, types) = Load(o, false);
        tr.JitCheck(types);
        Console.WriteLine($"{types.Count} classes translated and JIT-checked in {sw.ElapsedMilliseconds} ms");
        Console.WriteLine($"problems: {tr.Problems.Count}");
        foreach (var p in tr.Problems) Console.WriteLine("  " + p);
        Console.WriteLine("bytecode features:");
        foreach (var (k, v) in tr.Features) Console.WriteLine($"  {k,-40} {v}");
        Console.WriteLine($"external references: {tr.ExternalRefs.Count}");
        return tr.Problems.Count == 0 ? 0 : 3;
    }

    static int Dump(Opts o)
    {
        byte[] bytes;
        int bang = o.Jar.IndexOf('!');
        if (bang > 0)
        {
            using var zip = ZipFile.OpenRead(o.Jar[..bang]);
            var e = zip.GetEntry(o.Jar[(bang + 1)..].TrimStart('/')) ?? throw new UsageException("no such entry " + o.Jar);
            using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms); bytes = ms.ToArray();
        }
        else bytes = File.ReadAllBytes(o.Jar);
        Console.Write(ClassFile.Parse(bytes).Dump());
        return 0;
    }
}
