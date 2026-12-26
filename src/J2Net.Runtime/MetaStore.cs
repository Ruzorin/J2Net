// Java metadata of a translated assembly (class and member names, descriptors, flags, generic signatures) in a compact binary form
// that is read per class on first use: a library with thousands of classes loads without touching the classes nobody asks for.
using System.Reflection;
using System.Text;

namespace J2Net;

public sealed class MetaStore
{
    const int Magic = 0x4A324E4D;   // "J2NM"
    readonly byte[] _b; readonly int _data;
    readonly Dictionary<string, (string Net, int Off)> _idx = new(StringComparer.Ordinal);
    public Assembly Asm = null!;
    /// a library or a JDK module (not an application): its classes are found first
    public bool Library;
    public string Version = "";
    public List<string> Problems = new(), ExternalRefs = new();
    public SortedDictionary<string, int> Features = new();
    public IReadOnlyCollection<string> Classes => _idx.Keys;

    public MetaStore(byte[] b)
    {
        _b = b;
        using var r = new BinaryReader(new MemoryStream(b));
        if (r.ReadInt32() != Magic) throw new FormatException("not a metadata file");
        Version = r.ReadString();
        for (int n = r.ReadInt32(); n > 0; n--) Problems.Add(r.ReadString());
        for (int n = r.ReadInt32(); n > 0; n--) ExternalRefs.Add(r.ReadString());
        for (int n = r.ReadInt32(); n > 0; n--) { var k = r.ReadString(); Features[k] = r.ReadInt32(); }
        for (int n = r.ReadInt32(); n > 0; n--) { var j = r.ReadString(); var net = r.ReadString(); _idx[j] = (net.Length == 0 ? j.Replace('/', '.') : net, r.ReadInt32()); }
        _data = (int)r.BaseStream.Position;
    }

    public static byte[] Write(string version, List<ClassMeta> classes, IReadOnlyCollection<string> problems, IReadOnlyCollection<string> refs, SortedDictionary<string, int> features)
    {
        var data = new MemoryStream(); var dw = new BinaryWriter(data, Encoding.UTF8);
        var ms = new MemoryStream(); var w = new BinaryWriter(ms, Encoding.UTF8);
        w.Write(Magic); w.Write(version);
        w.Write(problems.Count); foreach (var p in problems) w.Write(p);
        w.Write(refs.Count); foreach (var p in refs) w.Write(p);
        w.Write(features.Count); foreach (var (k, v) in features) { w.Write(k); w.Write(v); }
        w.Write(classes.Count);
        foreach (var c in classes) { w.Write(c.Java); w.Write(c.Net == c.Java.Replace('/', '.') ? "" : c.Net); dw.Flush(); w.Write((int)data.Position); Put(dw, c); }
        dw.Flush(); w.Flush(); data.Position = 0; data.CopyTo(ms);
        return ms.ToArray();
    }

    static void Str(BinaryWriter w, string? s) { w.Write(s is not null); if (s is not null) w.Write(s); }
    static string? Str(BinaryReader r) => r.ReadBoolean() ? r.ReadString() : null;
    static void Members(BinaryWriter w, List<MemberMeta> l) { w.Write(l.Count); foreach (var m in l) { w.Write(m.Name); w.Write(m.Desc); w.Write(m.Access); w.Write(m.Token); Str(w, m.Sig); } }
    static List<MemberMeta> Members(BinaryReader r) { int n = r.ReadInt32(); var l = new List<MemberMeta>(n); for (; n > 0; n--) l.Add(new(r.ReadString(), r.ReadString(), r.ReadInt32(), r.ReadInt32(), Str(r))); return l; }
    static Dictionary<string, byte[]> Annotations(BinaryReader r) { var d = new Dictionary<string, byte[]>(); for (int n = r.ReadInt32(); n > 0; n--) { var k = r.ReadString(); d[k] = r.ReadBytes(r.ReadInt32()); } return d; }
    static void Put(BinaryWriter w, ClassMeta c)
    {
        w.Write(c.Access); w.Write(c.SelfComparable); Str(w, c.Sig); w.Write(c.Kind); Str(w, c.Outer);
        Members(w, c.M); Members(w, c.F); w.Write(c.Rec is not null); if (c.Rec is not null) Members(w, c.Rec);
        w.Write(c.Ann.Count); foreach (var (k, v) in c.Ann) { w.Write(k); w.Write(v.Length); w.Write(v); }
    }
    public ClassMeta Get(string java)
    {
        var (net, off) = _idx[java];
        using var r = new BinaryReader(new MemoryStream(_b, _data + off, _b.Length - _data - off));
        return new() { Java = java, Net = net, Access = r.ReadInt32(), SelfComparable = r.ReadBoolean(), Sig = Str(r), Kind = r.ReadString(), Outer = Str(r), M = Members(r), F = Members(r), Rec = r.ReadBoolean() ? Members(r) : null, Ann = Annotations(r) };
    }
    public Type? TypeOf(string java) => _idx.TryGetValue(java, out var e) ? Asm.GetType(e.Net, true) : null;

    /// J2NET_TRACE_REFLECTION=<file>: at exit, write a linker descriptor (TrimmerRootDescriptor) with every translated class whose
    /// metadata the run used, for trimmed and native AOT builds
    static readonly string? Trace = Environment.GetEnvironmentVariable("J2NET_TRACE_REFLECTION");
    static readonly SortedSet<(string Asm, string Type)> _traced = new();
    static MetaStore()
    {
        if (Trace is { Length: > 0 }) AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            lock (_traced) File.WriteAllText(Trace, new System.Xml.Linq.XElement("linker", _traced.GroupBy(t => t.Asm).Select(g => new System.Xml.Linq.XElement("assembly", new System.Xml.Linq.XAttribute("fullname", g.Key),
                g.Select(t => new System.Xml.Linq.XElement("type", new System.Xml.Linq.XAttribute("fullname", t.Type), new System.Xml.Linq.XAttribute("preserve", "all")))))).ToString());
        };
    }
    internal static void Traced(Type t) { if (Trace is not null && !t.HasElementType && !t.Assembly.IsDynamic) lock (_traced) _traced.Add((t.Assembly.GetName().Name!, t.FullName!)); }
    public bool Has(string java) => _idx.ContainsKey(java);

    Dictionary<string, string>? _byNet;
    public string? JavaName(Type t)
    {
        var n = t.FullName!; var j = n.Replace('.', '/');
        if (_idx.TryGetValue(j, out var e) && e.Net == n) return j;
        _byNet ??= _idx.Where(x => x.Value.Net != x.Key.Replace('/', '.')).ToDictionary(x => x.Value.Net, x => x.Key);
        return _byNet.TryGetValue(n, out var k) ? k : null;
    }

    // ------------------------------------------------------------------ registry of loaded assemblies
    static readonly System.Collections.Concurrent.ConcurrentDictionary<Assembly, MetaStore> _stores = new();
    static MetaStore[] _all = Array.Empty<MetaStore>();
    static int _libs;
    /// _all: libraries first, then applications, each in the order they were loaded (parent-first, like the class path of a class loader's parent)
    public static void Attach(MetaStore s)
    {
        if (!_stores.TryAdd(s.Asm, s)) return;
        lock (_stores) { var l = _all.ToList(); if (s.Library) l.Insert(_libs++, s); else l.Add(s); _all = l.ToArray(); }
    }
    /// a class of a library or a JDK module that is loaded
    public static Type? FindLibrary(string java) { foreach (var s in _all) if (!s.Library) break; else if (s.TypeOf(java) is { } t) return t; return null; }
    public const string ResourceName = "j2net.meta";
    static readonly System.Collections.Concurrent.ConcurrentDictionary<Assembly, bool> _seen = new();
    /// metadata of an assembly: attached by the translator, or embedded in a dll that a project references directly
    public static MetaStore? Of(Assembly a)
    {
        if (_stores.TryGetValue(a, out var s)) return s;
        if (a.IsDynamic || a == typeof(MetaStore).Assembly || a == typeof(object).Assembly || !_seen.TryAdd(a, true)) return _stores.TryGetValue(a, out s) ? s : null;
        using var r = a.GetManifestResourceStream(ResourceName);
        if (r is null) return null;
        var b = new byte[r.Length]; r.ReadExactly(b);
        Attach(new MetaStore(b) { Asm = a, Library = a.GetName().Name?.StartsWith("j2net.lib.", StringComparison.Ordinal) == true });
        return _stores[a];
    }
    static int _scanned;
    public static Type? Find(string java)
    {
        foreach (var s in _all) if (s.TypeOf(java) is { } t) return t;
        var asms = AppDomain.CurrentDomain.GetAssemblies();   // directly referenced dlls that were loaded since the last look
        if (asms.Length == _scanned) return null;
        _scanned = asms.Length; int n = _all.Length;
        foreach (var a in asms) Of(a);
        if (_all.Length != n) foreach (var s in _all) if (s.TypeOf(java) is { } t) return t;
        return null;
    }
    /// register the Java metadata of a type on first use (Rt.Refl)
    public static bool Materialize(Type t)
    {
        if (t.HasElementType || Of(t.Assembly) is not { } s || s.JavaName(t) is not { } j) return false;
        Traced(t); Host.Publish1(s.Get(j), t); return true;
    }
}
