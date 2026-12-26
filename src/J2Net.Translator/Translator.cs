// Java bytecode -> .NET IL translator (System.Reflection.Emit, in memory, deterministic, offline).
// One Java class -> one .NET type in a dynamic assembly (name = Java binary name with '/' -> '.').
// Type mapping: see MapClass. Java private members become 'assembly' (internal) so nestmates (NestHost/NestMembers, Java 11+
// direct private access between inner/outer classes) and lambda closures in the same dynamic assembly can reach them.
// invokedynamic: LambdaMetafactory (metafactory/altMetafactory) -> generated closure class; StringConcatFactory -> Rt.Concat;
// ObjectMethods (records) -> inline IL; SwitchBootstraps (pattern / enum switch) -> Rt helpers. Exception tables run as a
// restartable dispatcher (see Body). Not handled (reported as problems, the method throws when called): other indy
// bootstraps, ldc MethodHandle/MethodType, condy outside switch labels, jsr/ret (not emitted by javac >= 7).
using System.Reflection;
using System.Reflection.Emit;
using static J2Net.Host;

namespace J2Net;

public sealed partial class Translator
{
    /// see Host.HostAssemblies
    public static List<Assembly> HostAssemblies => Host.HostAssemblies;
    static Translator() => Libs.Init();

    sealed class TInfo
    {
        public required ClassFile Cf;
        public TypeBuilder Tb = null!;
        public Type Parent = typeof(object);
        public readonly List<Type> Itfs = new();
        public readonly Dictionary<string, FieldBuilder> Fields = new();
        public readonly Dictionary<string, MethodBase> Methods = new();   // name+desc
        public bool Defined, Created, MembersDefined;
        public readonly HashSet<string> Aliased = new();   // bridge methods folded into the real method
        public Type? Runtime;
        public bool StubsDone; public MethodBuilder? FieldRef;
        public HashSet<string>? Stubs;   // abstract stubs added to this abstract class (key)
    }

    readonly ModuleBuilder _mod;
    readonly Dictionary<string, ClassFile> _cfs = new();
    readonly Dictionary<string, TInfo> _t = new();
    readonly Dictionary<Type, TInfo> _byTb = new(ReferenceEqualityComparer.Instance);   // TypeBuilder -> TInfo (libraries have 10k+ classes)
    readonly List<TypeBuilder> _closures = new();
    readonly HashSet<FieldInfo> _volatile = new();
    int _lambdaN, _switchN;
    public readonly List<string> Problems = new();
    public readonly SortedDictionary<string, int> Features = new();   // feature histogram
    public readonly SortedSet<string> ExternalRefs = new();            // owner.name desc referenced outside the jar

    /// bump when the translator's output changes (part of the translation cache key, fix 8)
    public const string Version = "j2n2.4";
    readonly PersistedAssemblyBuilder? _pab;
    readonly string _asmName;

    /// persisted: build with PersistedAssemblyBuilder, save the image and load it as a normal assembly (much cheaper than
    /// creating 10k+ dynamic types one by one; and the image can be cached per jar, see TryLoadCache/SaveCache)
    public Translator(string asmName, bool persisted = false)
    {
        if (!System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
            throw new PlatformNotSupportedException("J2Net cannot translate Java classes inside a native AOT application: there is no JIT to load the result. Translate the jars at build time (JavaReference items or 'j2net build'). See docs/AOT.md of J2Net.");
        _asmName = asmName;
        if (persisted) { _pab = new PersistedAssemblyBuilder(new AssemblyName(asmName), typeof(object).Assembly); _mod = _pab.DefineDynamicModule(asmName); return; }
        var ab = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(asmName), AssemblyBuilderAccess.Run);
        _mod = ab.DefineDynamicModule(asmName);
    }

    public void Add(ClassFile cf) => _cfs[cf.Name] = cf;
    /// set when this translator builds a library (Libs): it does not load itself as a dependency
    public string? LibName { get; init; }
    /// host type first (parent-first), then a translated library class
    Type? RuntimeType(string internalName) => HostType(internalName) ?? Libs.Find(internalName) ?? (Jdk.On ? Libs.FromDescriptor(internalName, LibName) : null);

    void Feat(string k) { Features.TryGetValue(k, out var n); Features[k] = n + 1; }
    void Problem(string p) { if (p.Contains(" @@ ")) Console.Error.WriteLine(p); if (!Problems.Contains(p)) Problems.Add(p); }

    // ================================================================== type mapping

    Type MapClass(string name)
    {
        if (name.StartsWith('[')) return MapDesc(name);
        switch (name)
        {
            case "java/lang/Object": return typeof(object);
            case "java/lang/String": return typeof(string);
            case "java/lang/Class": return typeof(Type);
        }
        if (Boxed.ContainsKey(name)) return typeof(object);
        if (_t.TryGetValue(name, out var ti)) { Define(ti); return ti.Tb; }
        var rt = RuntimeType(name);
        if (rt is null) { Problem("missing class " + name); return typeof(object); }
        return rt;
    }

    static bool HasBuilder(Type t) { while (t.HasElementType) t = t.GetElementType()!; return t is TypeBuilder; }

    /// a class name in an 'implements' list: CharSequence has a real interface there
    Type MapItf(string name) => name == "java/lang/CharSequence" ? typeof(java.lang.CharSequence) : MapClass(name);

    Type MapDesc(string d) { int i = 0; return ParseType(d, ref i); }

    Type ParseType(string d, ref int i)
    {
        char c = d[i++];
        switch (c)
        {
            case 'I': return typeof(int); case 'J': return typeof(long); case 'Z': return typeof(bool); case 'B': return typeof(sbyte);
            case 'C': return typeof(char); case 'S': return typeof(short); case 'F': return typeof(float); case 'D': return typeof(double);
            case 'V': return typeof(void);
            case '[': return ArrayOf(ParseType(d, ref i));
            case 'L': { int e = d.IndexOf(';', i); var n = d[i..e]; i = e + 1; return MapClass(n); }
        }
        throw new FormatException("bad descriptor " + d);
    }

    /// one array type object per element type: array types of TypeBuilders have no value equality
    /// Comparable[] and friends hold strings and boxed numbers, which do not implement the .NET interface: an Object[]
    Type ArrayOf(Type e) => e == typeof(java.lang.Comparable) || e == typeof(java.io.Serializable) ? typeof(object[]) : _arrays.TryGetValue(e, out var a) ? a : _arrays[e] = e.MakeArrayType();
    readonly Dictionary<Type, Type> _arrays = new(ReferenceEqualityComparer.Instance);

    (Type[] P, Type R) MapMethodDesc(string desc)
    {
        var ps = new List<Type>(); int i = 1;
        while (desc[i] != ')') ps.Add(ParseType(desc, ref i));
        i++;
        return (ps.ToArray(), ParseType(desc, ref i));
    }

    /// stack kinds of a descriptor's parameters / return ('I','J','F','D','A', 'V')
    static List<char> ParamKinds(string desc)
    {
        var l = new List<char>(); int i = 1;
        while (desc[i] != ')') { l.Add(KindOf(desc, ref i)); }
        return l;
    }
    static char RetKind(string desc) { int i = desc.IndexOf(')') + 1; return KindOf(desc, ref i); }
    static char KindOf(string d, ref int i)
    {
        char c = d[i];
        if (c == '[') { while (d[i] == '[') i++; if (d[i] == 'L') i = d.IndexOf(';', i); i++; return 'A'; }
        if (c == 'L') { i = d.IndexOf(';', i) + 1; return 'A'; }
        i++;
        return c switch { 'J' => 'J', 'F' => 'F', 'D' => 'D', 'V' => 'V', _ => 'I' };
    }

    // ================================================================== class definition

    void Define(TInfo ti)
    {
        if (ti.Defined) return;
        ti.Defined = true;
        var cf = ti.Cf;
        if (cf.SuperName != "" ) ti.Parent = cf.SuperName == "java/lang/Number" ? typeof(Rt.JNumberBase) : MapClass(cf.SuperName);   // v5
        // a host class the application extends but the host declares sealed / a value type / an interface (its Java
        // API is extensible): .NET would refuse the type and the whole jar. Extend the nearest extensible base instead.
        if (ti.Parent is not null && ti.Parent is not TypeBuilder && !cf.IsInterface && (ti.Parent.IsSealed || ti.Parent.IsInterface || ti.Parent.IsValueType))
        {
            Problem($"{cf.Name}: superclass {cf.SuperName} is not extensible in the host (extends {(ti.Parent.IsInterface ? "Object" : ti.Parent.BaseType?.Name)} instead)");
            var p = ti.Parent.IsInterface ? typeof(object) : ti.Parent.BaseType;
            while (p is not null && (p.IsSealed || p.IsValueType)) p = p.BaseType;
            ti.Parent = p ?? typeof(object);
        }
        if (cf.IsInterface) ti.Parent = null!;
        // a missing interface maps to object: implementing it would kill the whole Build (TypeLoadException)
        foreach (var i in cf.Interfaces) { var it = MapItf(i); if (it == typeof(object) || !it.IsInterface) { Problem($"{cf.Name}: interface {i} unavailable (dropped)"); continue; } ti.Itfs.Add(it); }
        // Java: a subclass method overrides an interface method (incl. a default method) that the interface got
        // through a superclass. .NET maps interface slots only for interfaces the class itself lists: re-declare every interface of
        // the translated superclass chain (and their superinterfaces) so the runtime re-maps them to the most derived methods.
        if (!cf.IsInterface && cf.Methods.Any(m => !m.IsStatic && !m.IsPrivate && m.Name != "<init>"))
        {
            void AddItf(Type t)
            {
                if (ti.Itfs.Contains(t)) return;
                ti.Itfs.Add(t);
                if (t is TypeBuilder && _t.TryGetValue(t.FullName!.Replace('.', '/'), out var iti)) { Define(iti); foreach (var x in iti.Itfs) AddItf(x); }
                else if (t is not TypeBuilder) foreach (var x in t.GetInterfaces()) AddItf(x);
            }
            for (var p = ti.Parent; p is TypeBuilder && _t.TryGetValue(p.FullName!.Replace('.', '/'), out var pti); p = pti.Parent)
            { Define(pti); foreach (var x in pti.Itfs.ToList()) AddItf(x); }
        }
        // Java initializes a class exactly at first active use: no BeforeFieldInit when there is a <clinit> (precise .cctor timing)
        var attrs = TypeAttributes.Public | (cf.Methods.Any(m => m.Name == "<clinit>") ? 0 : TypeAttributes.BeforeFieldInit);
        if (cf.IsInterface) attrs = TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract;
        else
        {
            if (cf.IsAbstract) attrs |= TypeAttributes.Abstract;
            if ((cf.Access & 0x0010) != 0) attrs |= TypeAttributes.Sealed;
        }
        ti.Tb = _mod.DefineType(cf.Name.Replace('/', '.'), attrs, cf.IsInterface ? null : ti.Parent, ti.Itfs.ToArray());
        _byTb[ti.Tb] = ti;
        // "implements Comparable<Self>" travels with the type, so a saved dll that is referenced directly keeps HashMap tree order
        if (cf.Signature is { } csig && csig.Contains("Ljava/lang/Comparable<L" + cf.Name + ";>;", StringComparison.Ordinal))
            ti.Tb.SetCustomAttribute(new CustomAttributeBuilder(typeof(Rt.JavaSelfComparableAttribute).GetConstructor(Type.EmptyTypes)!, []));
        if (cf.IsRecord) Feat("record");
        if (cf.IsSealed) Feat("sealed class (PermittedSubclasses)");
        if (cf.NestMembers.Count > 0 || cf.NestHost is not null) Feat("nest (NestHost/NestMembers)");
        if (cf.InnerClasses.Count > 0) Feat("InnerClasses");
        if (cf.IsEnum) Feat("enum");
        if (cf.IsInterface) Feat("interface");
    }

    static MethodAttributes Access(int a) =>
        (a & 0x0001) != 0 ? MethodAttributes.Public : (a & 0x0004) != 0 ? MethodAttributes.FamORAssem : MethodAttributes.Assembly;

    /// virtual method of a runtime (host) base type with this name + signature, if any (override target)
    MethodInfo? RuntimeOverride(TInfo ti, string name, Type[] ps)
    {
        Type? p = ti.Parent;
        while (p is TypeBuilder) p = _byTb[p].Parent;
        if (p is null) return null;
        try
        {
            // parameter types may be TypeBuilders (translated classes): match by hand (GetMethod rejects non-runtime types)
            var m = ps.Any(t => t is TypeBuilder || t.HasElementType && t.GetElementType() is TypeBuilder)
                ? p.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(x => x.Name == name && x.GetParameters().Select(q => q.ParameterType).SequenceEqual(ps))
                : p.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, ps, null);
            return m is { IsVirtual: true, IsFinal: false, IsPrivate: false } ? m : null;
        }
        catch (AmbiguousMatchException) { return null; }
    }
    /// a runtime (host) base method with this name + signature that cannot be overridden (final / sealed
    /// interface implementation / non-virtual). A non-newslot virtual of the same signature would be a MethodImpl on a final
    /// method (TypeLoadException for the whole type): declare the Java method NewSlot instead.
    bool RuntimeFinal(TInfo ti, string name, Type[] ps)
    {
        Type? p = ti.Parent;
        while (p is TypeBuilder) p = _byTb[p].Parent;
        if (p is null) return false;
        try
        {
            var m = p.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(x => x.Name == name && !x.IsPrivate && x.GetParameters().Select(q => q.ParameterType).SequenceEqual(ps));
            return m is not null && (!m.IsVirtual || m.IsFinal);
        }
        catch (Exception) { return false; }
    }

    /// .NET name of a Java method. A descriptor naming a class that neither the jar nor the host has
    /// maps that class to object, so overloads that differ only in such classes (m(A,MissingX) vs
    /// m(A,MissingY); setWindowMask(Component,Shape) vs (Component,Icon) when java.awt is absent) collide: one
    /// signature, two methods (TypeLoadException "does not have an implementation" / "cannot reduce access" for the type).
    /// Such methods get a stable descriptor-derived suffix, the same in every class, so overrides and calls (by Java name +
    /// descriptor) still bind; such a method can never override a host method (its signature names a missing class).
    string NetName(string name, string desc)
    {
        if (name is "<init>" or "<clinit>" || !DescHasMissing(desc[..(desc.IndexOf(')') + 1)])) return name;
        uint h = 2166136261; foreach (var ch in desc.AsSpan(0, desc.IndexOf(')') + 1)) h = (h ^ ch) * 16777619;   // parameters only (overloads differ there; covariant returns share the name)
        return name + "$j2n" + h.ToString("x8");
    }
    readonly Dictionary<string, bool> _descMissing = new();
    bool DescHasMissing(string desc)
    {
        if (_descMissing.TryGetValue(desc, out var v)) return v;
        v = false;
        for (int i = desc.IndexOf('L'); i >= 0 && i < desc.Length; i = desc.IndexOf('L', i))
        {
            int e = desc.IndexOf(';', i); if (e < 0) break;
            var cn = desc[(i + 1)..e]; i = e + 1;
            if (cn is "java/lang/Object" or "java/lang/String" or "java/lang/Class" || Boxed.ContainsKey(cn) || _t.ContainsKey(cn) || VirtualItf.Contains(cn) || ShimStatics.ContainsKey(cn)) continue;
            if (RuntimeType(cn) is null) { v = true; break; }
        }
        return _descMissing[desc] = v;
    }

    /// Java class names of a descriptor's parameters (primitives as their descriptor letter)
    static List<string> ParamClasses(string desc)
    {
        var l = new List<string>(); int i = 1;
        while (desc[i] != ')') { int st = i; while (desc[i] == '[') i++; if (desc[i] == 'L') i = desc.IndexOf(';', i); i++; var d = desc[st..i]; l.Add(d.StartsWith('L') ? d[1..^1] : d); }
        return l;
    }
    /// modopt marker for a Java class that maps to object (boxed / virtual interfaces)
    static Type? Marker(string cn) => cn switch
    {
        "java/lang/Integer" => typeof(Rt.Refl.PInt), "java/lang/Long" => typeof(Rt.Refl.PLong), "java/lang/Boolean" => typeof(Rt.Refl.PBoolean), "java/lang/Double" => typeof(Rt.Refl.PDouble),
        "java/lang/Float" => typeof(Rt.Refl.PFloat), "java/lang/Character" => typeof(Rt.Refl.PChar), "java/lang/Short" => typeof(Rt.Refl.PShort), "java/lang/Byte" => typeof(Rt.Refl.PByte),
        "java/lang/Number" => typeof(Rt.JNumber), "java/lang/CharSequence" => typeof(Rt.JCharSequence), "java/lang/Comparable" => typeof(Rt.JComparable), "java/lang/reflect/Type" => typeof(Rt.JReflType),
        _ => null,
    };

    /// .NET name of an inherited translated method with this Java name + descriptor (a superclass or superinterface
    /// in this build, or a translated library type), so an override keeps the base's (possibly suffixed) name
    string? InheritedNetName(TInfo ti, string name, string desc)
    {
        var seen = new HashSet<string>();
        string? Visit(string cn, bool self)
        {
            if (!seen.Add(cn)) return null;
            if (_t.TryGetValue(cn, out var x))
            {
                if (!self) { DefineMembers(x); if (x.Methods.TryGetValue(name + desc, out var mb) && mb is MethodBuilder mbd && !x.Cf.Methods.First(q => q.Name + q.Desc == name + desc).IsPrivate) return mbd.Name; }
                if (x.Cf.SuperName != "" && Visit(x.Cf.SuperName, false) is { } a) return a;
                foreach (var i in x.Cf.Interfaces) if (Visit(i, false) is { } b) return b;
                return null;
            }
            if (Libs.Find(cn) is { } lt && Rt.Refl.FindTranslated(lt, name, desc, false) is { } lm) return lm.Name;
            return null;
        }
        return Visit(ti.Cf.Name, true);
    }

    string? InheritedItfName(string itf, string name, string desc) { try { return ResolveMethod(itf, name, desc, false).M.Name; } catch (MissingMemberException) { return null; } }

    void DefineMembers(TInfo ti)
    {
        if (ti.MembersDefined) return;
        ti.MembersDefined = true;
        var cf = ti.Cf;
        // methods whose descriptors differ only in classes that map to the same .NET type (Gson JsonArray.add(Boolean)
        // / add(Number) / add(Character): all add(object)) would be identical virtual slots in one type, and a call to one dispatched
        // to another (ClassCastException in its body). Such overloads get descriptor-derived names; overrides inherit the name.
        var ctorCollide = cf.Methods.Where(x => x.Name == "<init>").GroupBy(x => string.Join(",", MapMethodDesc(x.Desc).P.Select(t => t.FullName ?? t.Name))).Where(g => g.Count() > 1).SelectMany(g => g).Select(x => x.Desc).ToHashSet();
        var collide = new HashSet<string>();
        foreach (var g in cf.Methods.Where(x => (x.Access & 0x0040) == 0 && x.Name is not ("<init>" or "<clinit>")).GroupBy(x => x.Name + "|" + string.Join(",", MapMethodDesc(x.Desc).P.Select(t => t.FullName ?? t.Name))))
            if (g.Count() > 1) foreach (var x in g) collide.Add(x.Name + x.Desc);
        foreach (var f in cf.Fields)
        {
            var fa = (f.Access & 0x0001) != 0 ? FieldAttributes.Public : (f.Access & 0x0004) != 0 ? FieldAttributes.FamORAssem : FieldAttributes.Assembly;
            if (f.IsStatic) fa |= FieldAttributes.Static;
            ti.Fields[f.Name] = ti.Tb.DefineField(f.Name, MapDesc(f.Desc), fa);
            if ((f.Access & 0x0040) != 0) _volatile.Add(ti.Fields[f.Name]);   // ACC_VOLATILE: accesses get the IL volatile. prefix
        }
        // non-bridge methods first; a bridge (ACC_BRIDGE) whose mapped .NET signature equals a real method's
        // (e.g. Object computeValue(Class) vs Boolean computeValue(Class): Boolean maps to object) would be a duplicate virtual
        // slot and its callvirt to the real method dispatches back to itself (infinite recursion): alias it to the real method
        // a real method that a bridge folds onto keeps its Java name (the bridge's slot is the one interfaces/bases call)
        var foldTargets = new Dictionary<string, string>();
        foreach (var bm in cf.Methods.Where(x => (x.Access & 0x0040) != 0 && !x.IsStatic))
        {
            var (bps, br) = MapMethodDesc(bm.Desc);
            if (cf.Methods.FirstOrDefault(o => o != bm && (o.Access & 0x0040) == 0 && !o.IsPrivate && !DescHasMissing(o.Desc[..(o.Desc.IndexOf(')') + 1)]) && o.Name == bm.Name && !o.IsStatic && MapMethodDesc(o.Desc) is var (ops, orr) && orr == br && ops.SequenceEqual(bps)) is { } rm)
                foldTargets[rm.Name + rm.Desc] = NetName(bm.Name, bm.Desc);
        }
        foreach (var m in cf.Methods.Where(x => (x.Access & 0x0040) == 0).Concat(cf.Methods.Where(x => (x.Access & 0x0040) != 0)))
        {
            var (ps, r) = MapMethodDesc(m.Desc);
            if ((m.Access & 0x0040) != 0 && !m.IsStatic && cf.Methods.FirstOrDefault(o => o != m && (o.Access & 0x0040) == 0 && !o.IsPrivate && !DescHasMissing(o.Desc[..(o.Desc.IndexOf(')') + 1)]) && o.Name == m.Name && !o.IsStatic
                    && MapMethodDesc(o.Desc) is var (ops, orr) && orr == r && ops.SequenceEqual(ps)) is { } real)
            { ti.Methods[m.Name + m.Desc] = ti.Methods[real.Name + real.Desc]; ti.Aliased.Add(m.Name + m.Desc); Feat("bridge folded"); continue; }
            if (m.Name == "<clinit>") { ti.Methods[m.Name + m.Desc] = ti.Tb.DefineTypeInitializer(); continue; }
            if (m.Name == "<init>")
            {
                // constructors with the same .NET signature (Gson JsonPrimitive(Boolean|Number|Character)): another
                // assembly references a constructor by signature (MemberRef), so they get modopt markers per Java parameter class
                if (ctorCollide.Contains(m.Desc))
                {
                    var opt = ParamClasses(m.Desc).Select(cn => Marker(cn) is { } mk ? new[] { mk } : Type.EmptyTypes).ToArray();
                    ti.Methods[m.Name + m.Desc] = ti.Tb.DefineConstructor(Access(m.Access) | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, CallingConventions.Standard, ps, ps.Select(_ => Type.EmptyTypes).ToArray(), opt);
                    Feat("constructor modopt markers");
                    continue;
                }
                ti.Methods[m.Name + m.Desc] = ti.Tb.DefineConstructor(Access(m.Access) | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, CallingConventions.Standard, ps);
                continue;
            }
            MethodAttributes ma;
            if (m.IsStatic) ma = Access(m.Access) | MethodAttributes.Static | MethodAttributes.HideBySig;
            else if (m.IsPrivate) ma = MethodAttributes.Assembly | MethodAttributes.HideBySig;   // Java private: non-virtual, nestmate-visible
            else
            {
                ma = Access(m.Access) | MethodAttributes.Virtual | MethodAttributes.HideBySig;
                if (RuntimeOverride(ti, m.Name, ps) is { } ov) ma = (ma & ~MethodAttributes.MemberAccessMask) | (ov.Attributes & MethodAttributes.MemberAccessMask);
                else if (!cf.IsInterface && RuntimeFinal(ti, m.Name, ps)) { ma |= MethodAttributes.NewSlot; Problem($"{cf.Name}.{m.Name}{m.Desc}: overrides a final runtime method (new slot; calls through the base class reach the base)"); }
                if (cf.IsInterface) ma = (ma & ~MethodAttributes.MemberAccessMask) | MethodAttributes.Public;
                if (m.IsAbstract) ma |= MethodAttributes.Abstract;
            }
            // keep the Java name when a runtime base or interface has this exact .NET signature (override / implementation)
            var nname = NetName(m.Name, m.Desc);
            if (!m.IsStatic && !m.IsPrivate && InheritedNetName(ti, m.Name, m.Desc) is { } inh) nname = inh;
            else if (collide.Contains(m.Name + m.Desc)) nname = Suffixed(m.Name, m.Desc);
            if (foldTargets.TryGetValue(m.Name + m.Desc, out var bridgeName)) nname = bridgeName;
            else if (nname != m.Name && (RuntimeOverride(ti, m.Name, ps) is not null || !ps.Any(HasBuilder) && ti.Itfs.Any(it => it is not TypeBuilder && new[] { it }.Concat(it.GetInterfaces()).Any(x => x.GetMethod(m.Name, ps) is not null)))) nname = m.Name;
            var mbd = ti.Tb.DefineMethod(nname, ma, r, ps);
            // ACC_SYNCHRONIZED: the JVM holds the monitor of 'this' (or of the Class object) for the call; .NET's synchronized
            // methods lock the same objects (java/lang/Class is System.Type)
            if ((m.Access & 0x0020) != 0 && !m.IsAbstract) { mbd.SetImplementationFlags(MethodImplAttributes.Synchronized); Feat("synchronized method"); }
            ti.Methods[m.Name + m.Desc] = mbd;
        }
    }

    static readonly string? TestEmitFail = Environment.GetEnvironmentVariable("J2NET_TEST_EMITFAIL");
    /// a body whose emission failed half-way left labels unmarked (the persisted image then failed to save for the
    /// whole jar: "Label N has not been marked") and possibly an open exception block. Mark every unmarked label here, throw
    /// VerifyError from that point and close the open region, so only this method fails (at run time) and the jar saves.
    static void CloseFailedBody(ILGenerator il, string msg)
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
        int count = 0, off = 0; Func<int, bool> marked = _ => true;
        if (il.GetType().GetField("_cfBuilder", F)?.GetValue(il) is { } cf && cf.GetType().GetField("_labels", F)?.GetValue(cf) is List<int> pl)
        { count = pl.Count; off = 1; marked = i => pl[i] >= 0; }   // persisted ILGeneratorImpl (Label = LabelHandle.Id, 1-based)
        else if (il.GetType().GetField("m_labelList", F)?.GetValue(il) is Array rl && il.GetType().GetField("m_labelCount", F)?.GetValue(il) is int rc)
        {   // RuntimeILGenerator: __LabelInfo[] (m_pos < 0 = unmarked)
            count = rc;
            marked = i => rl.GetValue(i) is { } li && (li is int p ? p : li.GetType().GetFields(F | BindingFlags.Public).FirstOrDefault(f => f.FieldType == typeof(int) && f.Name.Contains("pos", StringComparison.OrdinalIgnoreCase))?.GetValue(li) is int q ? q : 0) >= 0;
        }
        var ctor = typeof(Label).GetConstructor(F, new[] { typeof(int) });
        for (int i = 0; i < count; i++)
            if (!marked(i) && ctor is not null) try { il.MarkLabel((Label)ctor.Invoke(new object[] { i + off })); } catch (Exception) { }
        il.Emit(OpCodes.Ldstr, msg);
        il.Emit(OpCodes.Newobj, typeof(java.lang.VerifyError).GetConstructor(new[] { typeof(string) })!);
        il.Emit(OpCodes.Throw);
        for (int k = 0; k < 8; k++)   // close open exception blocks (try state: add a rethrowing catch)
        {
            bool open = il.GetType().GetField("_exceptionStack", F)?.GetValue(il) is System.Collections.ICollection st ? st.Count > 0
                      : il.GetType().GetField("m_currExcStackCount", F)?.GetValue(il) is int n && n > 0;
            if (!open) break;
            try { il.BeginCatchBlock(typeof(object)); il.Emit(OpCodes.Rethrow); } catch (Exception) { try { il.BeginCatchBlock(null!); il.Emit(OpCodes.Rethrow); } catch (Exception) { } }   // second: inside a filter
            try { il.EndExceptionBlock(); } catch (Exception) { break; }
        }
    }

    HashSet<string>? _strings;
    /// static ref byte $j2n$ref(object o, int i): address of the i-th field of $j2n$refs (names). VarHandle and Unsafe look fields up by
    /// name; without run-time code generation (native AOT) this is the only way to their address. Emitted for volatile fields and
    /// for fields whose name is a string constant somewhere in this build.
    void EmitFieldRef(TInfo ti)
    {
        if (ti.Cf.IsInterface || ti.FieldRef is not null) return;
        _strings ??= _cfs.Values.SelectMany(c => c.Cp.Where(e => e is { Tag: CpTag.String }).Select(e => c.Utf8(e!.A))).ToHashSet(StringComparer.Ordinal);
        bool all = ti.Cf.Name == "java/io/FileDescriptor" || NativeFieldUsers(ti);
        var fs = ti.Cf.Fields.Where(f => all && !f.IsStatic || (f.Access & 0x40) != 0 || _strings.Contains(f.Name)).ToList();
        if (fs.Count == 0) return;
        var mb = ti.FieldRef = ti.Tb.DefineMethod("$j2n$ref", MethodAttributes.Public | MethodAttributes.Static, typeof(byte).MakeByRefType(), new[] { typeof(object), typeof(string) });
        var il = mb.GetILGenerator();
        foreach (var f in fs)
        {
            var next = il.DefineLabel();
            il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldstr, f.Name); il.Emit(OpCodes.Call, typeof(string).GetMethod("op_Equality")!); il.Emit(OpCodes.Brfalse, next);
            if (f.IsStatic) il.Emit(OpCodes.Ldsflda, ti.Fields[f.Name]); else { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldflda, ti.Fields[f.Name]); }
            il.Emit(OpCodes.Ret); il.MarkLabel(next);
        }
        il.Emit(OpCodes.Ldstr, "no address of the field in " + ti.Cf.Name); il.Emit(OpCodes.Newobj, typeof(java.lang.UnsupportedOperationException).GetConstructor(new[] { typeof(string) })!); il.Emit(OpCodes.Throw);
    }

    /// the class behind instances of an annotation interface: every member reads its value by name
    void DefineAnnotationImpl(TInfo ti)
    {
        var tb = _mod.DefineType(ti.Tb.FullName + "$$J2NAnn", TypeAttributes.Public | TypeAttributes.Sealed, typeof(Rt.AnnBase), new Type[] { ti.Tb });
        tb.DefineDefaultConstructor(MethodAttributes.Public);
        foreach (var m in ti.Cf.Methods.Where(m => m.IsAbstract))
        {
            var (ps, r) = MapMethodDesc(m.Desc); if (ps.Length > 0 || r == typeof(void)) continue;
            var mb = tb.DefineMethod(ActualName(ti, m), MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot, r, ps); var il = mb.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldstr, m.Name); il.Emit(OpCodes.Call, typeof(Rt.AnnBase).GetMethod(nameof(Rt.AnnBase.Get))!);
            if (r.IsValueType) il.Emit(OpCodes.Unbox_Any, r); else if (r != typeof(object)) il.Emit(OpCodes.Castclass, r);
            il.Emit(OpCodes.Ret);
        }
        _closures.Add(tb);
    }

    HashSet<string>? _nativeParams;
    /// classes whose fields the C# bodies of native methods may touch: classes with native methods and their parameter classes
    bool NativeFieldUsers(TInfo ti)
    {
        _nativeParams ??= _cfs.Values.SelectMany(c => c.Methods.Where(m => m.IsNative).SelectMany(m => ParamClasses(m.Desc).Append(c.Name))).ToHashSet(StringComparer.Ordinal);
        return _nativeParams.Contains(ti.Cf.Name);
    }
    void EmitRegister(TInfo x, ILGenerator il)
    {
        EmitFieldRef(x); if (x.FieldRef is null) return;
        il.Emit(OpCodes.Ldtoken, x.Tb); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ldftn, x.FieldRef); il.Emit(OpCodes.Newobj, typeof(Rt.Mem.RefOf).GetConstructors()[0]);
        il.Emit(OpCodes.Call, typeof(Rt.Mem).GetMethod(nameof(Rt.Mem.Register))!);
    }
    static readonly HashSet<string> FieldLookups = new() { "objectFieldOffset", "staticFieldOffset", "findVarHandle", "findStaticVarHandle", "newUpdater" };
    /// at the start of a method that looks up field addresses by name: register the accessors of the classes it names (a static
    /// reference, so trimming keeps exactly those)
    void EmitFieldRefs(TInfo ti, MemberInfo m, ILGenerator il)
    {
        var refs = new Body(this, ti, m, il).Constants();
        if (!refs.Any(e => e.Tag is CpTag.Methodref && FieldLookups.Contains(ti.Cf.NameAndType(e.B).Name))) return;
        foreach (var n in refs.Where(e => e.Tag == CpTag.Class).Select(e => ti.Cf.Utf8(e.A)).Append(ti.Cf.Name).Distinct())
            if (_t.TryGetValue(n, out var x))
            {
                EmitRegister(x, il);
            }
    }

    /// native method: forwards to a static C# method J2Net.Natives.<class with _>.<method>(receiver?, args), otherwise UnsatisfiedLinkError
    void EmitNative(TInfo ti, MemberInfo m, MethodBuilder mb)
    {
        var il = mb.GetILGenerator();
        if (m.Name is "registerNatives" or "initIDs" && m.Desc == "()V") { il.Emit(OpCodes.Ret); return; }
        var (ps, r) = MapMethodDesc(m.Desc);
        if (!m.IsStatic) ps = ps.Prepend(typeof(object)).ToArray();
        var host = typeof(Natives).GetNestedType(ti.Cf.Name.Replace('/', '_').Replace('$', '_'), BindingFlags.Public);
        var hm = host?.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(x => x.Name == m.Name && x.GetParameters() is var q && q.Length == ps.Length
            && q.Zip(ps).All(z => z.First.ParameterType == z.Second || z.First.ParameterType == typeof(object) && !z.Second.IsValueType));
        if (hm is null)
        {
            Problem($"native method {ti.Cf.Name}.{m}");
            il.Emit(OpCodes.Ldstr, "'" + m.Name + m.Desc + "' (" + ti.Cf.Name.Replace('/', '.') + ")"); il.Emit(OpCodes.Newobj, typeof(java.lang.UnsatisfiedLinkError).GetConstructor(new[] { typeof(string) })!); il.Emit(OpCodes.Throw);
            return;
        }
        if (Jdk.On && ti.Cf.Name != "jdk/internal/misc/Unsafe")
            foreach (var n in ParamClasses(m.Desc).Append(ti.Cf.Name).Append("java/io/FileDescriptor").Distinct()) if (_t.TryGetValue(n, out var x) && !(m.IsStatic && n == ti.Cf.Name)) EmitRegister(x, il);
        for (int i = 0; i < ps.Length; i++) il.Emit(OpCodes.Ldarg, i);
        il.Emit(OpCodes.Call, hm);
        if (!r.IsValueType && r != typeof(void) && r != hm.ReturnType) il.Emit(OpCodes.Castclass, r);
        il.Emit(OpCodes.Ret);
    }

    /// Translate everything added; returns Java internal name -> created .NET type
    public Dictionary<string, Type> Build()
    {
        Libs.EnsureFor(_cfs.Values, LibName);   // libraries this jar refers to, before any type is mapped
        foreach (var cf in _cfs.Values) _t[cf.Name] = new TInfo { Cf = cf };
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal)) Define(ti);
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal)) DefineMembers(ti);
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal)) DefineInterfaceOverrides(ti);
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal)) DefineAbstractStubs(ti);
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal))
        {
            _inGlue = ti.Cf.Name.StartsWith(JdkGlue.GluePrefix, StringComparison.Ordinal) ? ti.Cf.Name : null;
            foreach (var m in ti.Cf.Methods)
            {
                var mb = ti.Methods[m.Name + m.Desc];
                if (ti.Aliased.Contains(m.Name + m.Desc)) continue;   // 
                if (m.IsAbstract) continue;
                // full JDK mode: a method body replaced by own glue code (static, receiver first)
                if (Jdk.On && _t.TryGetValue(JdkGlue.PatchPrefix + ti.Cf.Name.Replace('/', '_'), out var pti) && pti.Methods.TryGetValue(m.Name.Trim('<', '>') + (m.IsStatic ? m.Desc : "(L" + ti.Cf.Name + ";" + m.Desc[1..]), out var pmb) && mb is MethodBuilder omb)
                {
                    var pil = omb.GetILGenerator(); int pn = MapMethodDesc(m.Desc).P.Length + (m.IsStatic ? 0 : 1);
                    for (int i = 0; i < pn; i++) pil.Emit(OpCodes.Ldarg, i);
                    pil.Emit(OpCodes.Call, (MethodInfo)pmb); pil.Emit(OpCodes.Ret); continue;
                }
                if (m.IsNative) { EmitNative(ti, m, (MethodBuilder)mb); continue; }
                var il = mb is ConstructorBuilder cb ? cb.GetILGenerator() : ((MethodBuilder)mb).GetILGenerator();
                // link check first (like the JVM's lazy resolution: a method that uses a missing API member still loads and
                // throws NoSuchMethodError/NoSuchFieldError only when it runs); then emit
                var link = new Body(this, ti, m, il).LinkCheck();
                if (link is not null)
                {
                    Problem($"{ti.Cf.Name}.{m}: {link}");
                    il.Emit(OpCodes.Ldstr, link); il.Emit(OpCodes.Newobj, typeof(java.lang.NoSuchMethodError).GetConstructor(new[] { typeof(string) })!); il.Emit(OpCodes.Throw);
                    continue;
                }
                if (Jdk.On)
                {
                    EmitFieldRefs(ti, m, il);
                    if (mb is MethodBuilder cmb && ti.Cf.Cp.Length > 0 && new Body(this, ti, m, il).Constants().Any(e => e.Tag == CpTag.Methodref && ti.Cf.ClassName(e.A) == "jdk/internal/reflect/Reflection" && ti.Cf.NameAndType(e.B).Name == "getCallerClass"))
                        cmb.SetImplementationFlags(cmb.GetMethodImplementationFlags() | MethodImplAttributes.NoInlining);
                }
                try { new Body(this, ti, m, il).Emit(); }
                catch (Exception e)
                {
                    Problem($"{ti.Cf.Name}.{m}: {e.Message}" + (Environment.GetEnvironmentVariable("J2NET_STACK") == "1" ? " @@ " + e.StackTrace?.Replace("\n", " | ") : ""));
                    CloseFailedBody(il, "Bad method body in " + ti.Cf.Name.Replace('/', '.') + "." + m.Name);
                }
            }
            EmitStaticConstants(ti);
            EmitObjectOverrides(ti);
        }
        foreach (var ti in _t.Values.Where(x => (x.Cf.Access & 0x2000) != 0).OrderBy(x => x.Cf.Name, StringComparer.Ordinal)) DefineAnnotationImpl(ti);
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal)) Create(ti);
        foreach (var c in _closures) c.CreateType();
        Assembly? loaded = null;
        if (_pab is not null)
        {
            var ms = new MemoryStream(); _pab.Save(ms); _image = ms.ToArray();
            loaded = new System.Runtime.Loader.AssemblyLoadContext(_asmName + "#" + Guid.NewGuid().ToString("N")).LoadFromStream(new MemoryStream(_image));
        }
        _meta.Clear();
        foreach (var ti in _t.Values.OrderBy(x => x.Cf.Name, StringComparer.Ordinal))
        {
            var mm = new ClassMeta { Java = ti.Cf.Name, Net = ti.Tb.FullName!, Access = ti.Cf.InnerClasses.FirstOrDefault(ic => ti.Cf.ClassName(ic.Inner) == ti.Cf.Name)?.Access ?? ti.Cf.Access,   // nested: InnerClasses flags (static, private...)
                SelfComparable = ti.Cf.Signature is { } sig && sig.Contains("Ljava/lang/Comparable<L" + ti.Cf.Name + ";>;", StringComparison.Ordinal),
                Sig = ti.Cf.Signature, Rec = ti.Cf.Record?.Select(r => new MemberMeta(r.Name, r.Desc, 0, 0, r.Signature)).ToList() };
            if (ti.Cf.InnerClasses.FirstOrDefault(ic => ti.Cf.ClassName(ic.Inner) == ti.Cf.Name) is { } self)
            {
                if (self.Outer != 0) { mm.Kind = "m"; mm.Outer = ti.Cf.ClassName(self.Outer); }
                else
                {
                    mm.Kind = self.Name == 0 ? "a" : "l";
                    if (ti.Cf.OtherAttributes.TryGetValue("EnclosingMethod", out var em) && em.Length >= 2) mm.Outer = ti.Cf.ClassName((em[0] << 8) | em[1]);
                }
            }
            if (ti.Cf.Annotations is { } ca) mm.Ann[""] = ca;
            foreach (var m in ti.Cf.Methods) { if (m.Annotations is { } ma) mm.Ann[m.Name + m.Desc] = ma; if (m.AnnotationDefault is { } md) mm.Ann["d:" + m.Name + m.Desc] = md; }
            foreach (var f in ti.Cf.Fields) if (f.Annotations is { } fan) mm.Ann["f:" + f.Name] = fan;
            Type rt;
            if (loaded is null)
            {
                rt = ti.Runtime!;
                foreach (var m in ti.Cf.Methods) if (ti.Methods.TryGetValue(m.Name + m.Desc, out var mb)) mm.M.Add(new(m.Name, m.Desc, m.Access, mb.MetadataToken, m.Signature));
                foreach (var f in ti.Cf.Fields) if (ti.Fields.TryGetValue(f.Name, out var fb)) mm.F.Add(new(f.Name, f.Desc, f.Access, fb.MetadataToken, f.Signature));
            }
            else
            {
                // persisted image: builder tokens are not the image's; match members by .NET name + signature of the loaded type
                // a type .NET refuses to load loses only itself (its users get NoClassDefFoundError / a link error)
                try { rt = loaded.GetType(mm.Net, true)!; foreach (var x in rt.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) x.GetParameters(); }
                catch (TypeLoadException e) { Problem($"type {ti.Cf.Name}: {e.Message}"); continue; }
                const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                // members with the same .NET signature (Gson's JsonPrimitive(Boolean|Number|Character) constructors) are
                // matched in definition order (metadata token order), not all to the first one
                var byKey = new Dictionary<string, Queue<int>>();
                foreach (var x in rt.GetMethods(all).Cast<MethodBase>().Concat(rt.GetConstructors(all)).OrderBy(x => x.MetadataToken))
                {
                    var k = x.Name + "(" + string.Join(",", x.GetParameters().Select(q => q.ParameterType.FullName)) + ")" + (x is MethodInfo mi ? mi.ReturnType.FullName : "");
                    if (!byKey.TryGetValue(k, out var q0)) byKey[k] = q0 = new(); q0.Enqueue(x.MetadataToken);
                }
                var tokOf = new Dictionary<MethodBase, int>(ReferenceEqualityComparer.Instance);
                foreach (var m in ti.Cf.Methods.Where(x => (x.Access & 0x0040) == 0).Concat(ti.Cf.Methods.Where(x => (x.Access & 0x0040) != 0)))
                    if (ti.Methods.TryGetValue(m.Name + m.Desc, out var mb) && !tokOf.ContainsKey(mb))
                    {
                        var ps = mb is ConstructorBuilder ? MapMethodDesc(m.Desc).P : ((MethodBuilder)mb).GetParameters().Select(q => q.ParameterType).ToArray();
                        var key = mb.Name + "(" + string.Join(",", ps.Select(q => q.FullName)) + ")" + (mb is MethodBuilder mbd ? mbd.ReturnType.FullName : "");
                        if (byKey.TryGetValue(key, out var q) && q.Count > 0) tokOf[mb] = q.Dequeue();
                    }
                foreach (var m in ti.Cf.Methods)
                    if (ti.Methods.TryGetValue(m.Name + m.Desc, out var mb) && tokOf.TryGetValue(mb, out var tok)) mm.M.Add(new(m.Name, m.Desc, m.Access, tok, m.Signature));
                foreach (var f in ti.Cf.Fields) if (ti.Fields.ContainsKey(f.Name) && rt.GetField(f.Name, all) is { } fi) mm.F.Add(new(f.Name, f.Desc, f.Access, fi.MetadataToken, f.Signature));
            }
            _meta.Add(mm);
        }
        if (loaded is null) return Publish(_meta, n => _t[n].Runtime!);
        MetaStore.Attach(Store = new MetaStore(MetaBytes()) { Asm = loaded, Library = LibName is not null });
        return _meta.ToDictionary(c => c.Java, c => loaded.GetType(c.Net, true)!);
    }

    // ================================================================== translation cache (fix 8)

    readonly List<ClassMeta> _meta = new();
    /// metadata store of the last persisted Build
    public MetaStore? Store { get; private set; }
    byte[]? _image;
    /// the persisted image of the last Build (persisted mode only): a normal .NET assembly that references J2Net
    public byte[]? Image => _image;

    /// register the Java metadata of every class (reflection shim) and return Java internal name -> runtime type
    static Dictionary<string, Type> Publish(List<ClassMeta> meta, Func<string, Type> type)
    {
        var res = new Dictionary<string, Type>();
        foreach (var c in meta) { var rt = type(c.Java); res[c.Java] = rt; Publish1(c, rt); }
        return res;
    }

    /// cache key: the jar's bytes + translator version + the host build (host members the image binds to)
    public static string CacheKey(byte[] jar, bool lib = false)
    {
        var h = System.Security.Cryptography.SHA256.HashData(jar);
        var host = string.Join(",", HostAssemblies.Append(typeof(Translator).Assembly).Select(a => a.ManifestModule.ModuleVersionId.ToString("N"))) + (lib ? "" : "|" + Libs.Fingerprint());
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Convert.ToHexString(h) + "|" + Version + "|" + host + (Jdk.On ? "|jdk " + Jdk.Version + JdkGlue.GlueHash : ""))))[..32].ToLowerInvariant();
    }
    static string CachePath(string dir, string asmName, string key) => Path.Combine(dir, asmName + "-" + key);

    /// load a cached translation (null = miss); Problems/Features/ExternalRefs are restored
    public Dictionary<string, Type>? TryLoadCache(string dir, string key) => TryLoadStore(dir, key) is { } st ? st.Classes.ToDictionary(c => c, c => st.TypeOf(c)!) : null;

    /// load a cached translation without resolving its classes: metadata is read per class on first use
    public MetaStore? TryLoadStore(string dir, string key)
    {
        var p = CachePath(dir, _asmName, key);
        try
        {
            if (!File.Exists(p + ".dll") || !File.Exists(p + ".meta")) return null;
            var st = new MetaStore(File.ReadAllBytes(p + ".meta"));
            if (st.Version != Version) return null;
            st.Asm = new System.Runtime.Loader.AssemblyLoadContext(_asmName + "#" + Guid.NewGuid().ToString("N")).LoadFromAssemblyPath(Path.GetFullPath(p + ".dll"));
            Problems.Clear(); Problems.AddRange(st.Problems);
            Features.Clear(); foreach (var (k, v) in st.Features) Features[k] = v;
            ExternalRefs.Clear(); ExternalRefs.UnionWith(st.ExternalRefs);
            st.Library = LibName is not null;
            MetaStore.Attach(st);
            return st;
        }
        catch (Exception e) { Console.Error.WriteLine($"cache {p}: {e.GetType().Name} {e.Message} (translating)"); return null; }
    }

    /// save the persisted image + metadata of the last Build (persisted mode only)
    public void SaveCache(string dir, string key)
    {
        if (_image is null) return;
        var p = CachePath(dir, _asmName, key);
        try
        {
            Directory.CreateDirectory(dir);
            var tmp = "." + Environment.ProcessId + ".tmp";
            File.WriteAllBytes(p + ".dll" + tmp, _image);
            File.WriteAllBytes(p + ".meta" + tmp, MetaBytes());
            File.Move(p + ".dll" + tmp, p + ".dll", true); File.Move(p + ".meta" + tmp, p + ".meta", true);
        }
        catch (Exception e) { Console.Error.WriteLine($"cache save {p}: {e.Message}"); }
    }
    /// Java metadata of the last Build (see MetaStore)
    public byte[] MetaBytes() => MetaStore.Write(Version, _meta, Problems, ExternalRefs, Features);

    /// JIT every translated method now (RuntimeHelpers.PrepareMethod) and report InvalidProgram as a problem (scan / tests)
    public void JitCheck(Dictionary<string, Type> types)
    {
        foreach (var (n, t) in types.OrderBy(x => x.Key, StringComparer.Ordinal))
            foreach (var m in t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Cast<MethodBase>()
                         .Concat(t.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)))
            {
                if (m.IsAbstract) continue;
                try { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); }
                catch (Exception e) { Problem($"JIT {n}.{m.Name}: {e.GetType().Name} {e.Message}"); }
            }
    }

    void Create(TInfo ti)
    {
        if (ti.Created) return;
        ti.Created = true;
        if (ti.Parent is TypeBuilder ptb) Create(_byTb[ptb]);
        foreach (var i in ti.Itfs) if (i is TypeBuilder itb) Create(_byTb[itb]);
        ti.Runtime = ti.Tb.CreateType();
    }

    /// Java static final fields with ConstantValue are initialized by the JVM (not by <clinit>): emit them into a .cctor
    void EmitStaticConstants(TInfo ti)
    {
        if (ti.Cf.Methods.Any(m => m.Name == "<clinit>")) return;   // the translated <clinit> stores them first (Body.Emit)
        if (!ti.Cf.Fields.Any(f => f.IsStatic && f.ConstantValue is not null)) return;
        var il = ti.Tb.DefineTypeInitializer().GetILGenerator();
        EmitConstStores(ti, il);
        il.Emit(OpCodes.Ret);
    }

    void EmitConstStores(TInfo ti, ILGenerator il)
    {
        foreach (var f in ti.Cf.Fields.Where(f => f.IsStatic && f.ConstantValue is not null))
        {
            switch (f.ConstantValue) { case int i: il.Emit(OpCodes.Ldc_I4, i); break; case long l: il.Emit(OpCodes.Ldc_I8, l); break; case float x: il.Emit(OpCodes.Ldc_R4, x); break; case double d: il.Emit(OpCodes.Ldc_R8, d); break; case string s: il.Emit(OpCodes.Ldstr, s); break; }
            il.Emit(OpCodes.Stsfld, ti.Fields[f.Name]);
        }
    }

    /// Java toString/equals/hashCode -> .NET ToString/Equals/GetHashCode overrides (so .NET collections and string building see Java semantics)
    void EmitObjectOverrides(TInfo ti)
    {
        if (ti.Cf.IsInterface) return;
        void Ov(string jn, string jd, string nn, Type r, Type[] ps)
        {
            if (!ti.Methods.TryGetValue(jn + jd, out var jm) || ti.Cf.Methods.First(m => m.Name + m.Desc == jn + jd).IsStatic) return;
            var mb = ti.Tb.DefineMethod(nn, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, r, ps);
            var il = mb.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0); for (int i = 0; i < ps.Length; i++) il.Emit(OpCodes.Ldarg, i + 1);
            il.Emit(OpCodes.Callvirt, (MethodInfo)jm); il.Emit(OpCodes.Ret);
            ti.Tb.DefineMethodOverride(mb, typeof(object).GetMethod(nn, ps)!);
        }
        Ov("toString", "()Ljava/lang/String;", "ToString", typeof(string), Type.EmptyTypes);
        Ov("hashCode", "()I", "GetHashCode", typeof(int), Type.EmptyTypes);
        Ov("equals", "(Ljava/lang/Object;)Z", "Equals", typeof(bool), new[] { typeof(object) });
    }

    // ================================================================== member resolution

    /// How to call a Java method: Target (MethodInfo/ConstructorInfo) and whether the Java receiver becomes the first static argument (shim)
    sealed record CallTarget(MethodBase M, bool ShimStatic);

    CallTarget ResolveMethod(string owner, string name, string desc, bool isStatic)
    {
        if (!Jdk.On) return ResolveMethod0(owner, name, desc, isStatic);
        // glue replaces core members of the same signature (String.format, matches, split ... need the JDK's classes)
        if (JdkGlue.HasGlue(owner) && GlueMethod(owner, owner, name, desc, isStatic) is { } g0) return g0;
        try { return ResolveMethod0(owner, name, desc, isStatic); }
        catch (MissingMemberException) when (JdkFallback(owner, name, desc, isStatic) is { } f) { return f; }
    }
    /// full JDK mode: a member the C# core lacks: glue class (static methods, receiver first), then the JDK's own static method
    CallTarget? JdkFallback(string owner, string name, string desc, bool isStatic)
    {
        if (name == "<init>") return null;
        for (var o = owner; o is not null; o = _t.TryGetValue(o, out var oti) ? oti.Cf.SuperName is { Length: > 0 } sn ? sn : null : RuntimeType(o)?.BaseType is { } bt && bt != typeof(object) && Rt.Refl.DescOf(bt) is ['L', ..] bd ? bd[1..^1] : null)
        {
            if (o != owner && JdkGlue.HasGlue(o) && GlueMethod(o, o, name, desc, isStatic) is { } g) return g;
        }
        if (isStatic && (_t.ContainsKey(JdkGlue.Companion + owner) || Libs.Find(JdkGlue.Companion + owner) is not null))
            try { return ResolveMethod0(JdkGlue.Companion + owner, name, desc, true); } catch (MissingMemberException) { }
        return null;
    }

    CallTarget? GlueMethod(string glueOf, string recv, string name, string desc, bool isStatic)
    {
        var g = JdkGlue.GluePrefix + glueOf.Replace('/', '_');
        if (_inGlue == g) return null;
        if (name == "<init>") { if (glueOf != "java/lang/String") return null; name = "_new"; isStatic = true; desc = desc[..^1] + "Ljava/lang/String;"; }
        var d = isStatic ? desc : "(L" + recv + ";" + desc[1..];
        if (_t.TryGetValue(g, out var gti)) return gti.Methods.TryGetValue(name + d, out var gm) ? new(gm, !isStatic) : null;
        return Libs.Find(g) is { } gt && Rt.Refl.FindTranslated(gt, name, d, true) is { } lm ? new(lm, !isStatic) : null;
    }
    string? _inGlue;   // the glue class being translated: its own calls reach the core

    CallTarget ResolveMethod0(string owner, string name, string desc, bool isStatic)
    {
        var (ps, r) = MapMethodDesc(desc);
        static Type Loose(Type x) => x is TypeBuilder || Libs.IsLibType(x) || x.HasElementType && Loose(x.GetElementType()!) != x.GetElementType() ? typeof(object) : x;   // core methods declare JDK types as object
        // 1. translated class chain. JVMS 5.4.3.3 order: the class and its superclasses (incl. a runtime
        // superclass) first, then the superinterfaces, a default method before an abstract one. The old order (each level's
        // interfaces before its superclass) bound super.addAll(c) in fastutil's IntOpenHashSet to the abstract
        // IntCollection.addAll instead of AbstractIntCollection.addAll ('call' of an abstract method: Bad IL format).
        string? o = owner;
        List<List<string>>? itfLevels = null;
        while (o is not null && _t.TryGetValue(o, out var ti))
        {
            Define(ti);
            if (ti.Methods.TryGetValue(name + desc, out var mb)) return new(mb, false);
            (itfLevels ??= new()).Add(ti.Cf.Interfaces);
            if (ti.Cf.SuperName == "" || !_t.ContainsKey(ti.Cf.SuperName)) { o = ti.Cf.SuperName == "" ? "java/lang/Object" : ti.Cf.SuperName; break; }
            o = ti.Cf.SuperName;
        }
        if (itfLevels is not null)
        {
            if (o is not null && o != "java/lang/Object" && !_t.ContainsKey(o))
                try { return ResolveMethod(o, name, desc, isStatic); } catch (MissingMemberException) { }
            foreach (var lv in itfLevels) if (FindInInterfaces(lv, name, desc, ps, defaultsOnly: true) is { } dm) return new(dm, false);
            foreach (var lv in itfLevels) if (FindInInterfaces(lv, name, desc, ps) is { } im) return new(im, false);
        }
        owner = o ?? "java/lang/Object";
        if (owner.StartsWith('['))
        {
            // methods on arrays: clone() (shallow copy) and the java/lang/Object methods
            if (name == "clone") return new(typeof(Rt.Ops).GetMethod(nameof(Rt.Ops.arrClone))!, true);
            owner = "java/lang/Object";
        }
        if (!_t.ContainsKey(owner)) ExternalRefs.Add($"{owner}.{name}{desc}");
        // 2. shim static helper (String/Integer/Object/...)
        if (ShimStatics.TryGetValue(owner, out var st) && name != "<init>")
        {
            var sp = isStatic ? ps : new[] { owner == "java/lang/String" ? typeof(string) : owner == "java/lang/Class" ? typeof(Type) : typeof(object) }.Concat(ps).ToArray();
            sp = sp.Select(Loose).ToArray();
            var m = st.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, sp, null)
                 ?? (owner != "java/lang/Object" && !isStatic ? typeof(Rt.JObj).GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(object) }.Concat(ps).ToArray(), null) : null);
            if (m is null && !isStatic && Boxed.TryGetValue(owner, out var bxt) && bxt.IsPrimitive && bxt != typeof(bool) && bxt != typeof(char)) m = typeof(Rt.JNumber).GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, sp, null);
            if (m is null) throw new MissingMemberException($"shim {owner}.{name}{desc}");
            return new(m, !isStatic);
        }
        // 3. runtime host type
        var t = owner == "java/lang/Number" && name == "<init>" ? typeof(Rt.JNumberBase) : MapClass(owner);
        if (t is TypeBuilder) throw new MissingMemberException($"{owner}.{name}{desc} not found in translated chain");
        if (name == "<init>")
        {
            // 'new' of a missing class mapped to object bound Object::.ctor (a plain System.Object instead of NoClassDefFoundError)
            if (t == typeof(object) && owner != "java/lang/Object" && !(Boxed.TryGetValue(owner, out var bx0) && bx0.IsPrimitive)) throw new MissingMemberException($"host ctor {owner}{desc} (missing class)");
            // java.lang.String constructors are static factories Rt.JString._new (System.String has none of
            // String(String) / String() / String(byte[]); a new String must still be a distinct object, like the JVM)
            if (t == typeof(string) && typeof(Rt.JString).GetMethod("_new", BindingFlags.Public | BindingFlags.Static, null, ps.Select(Loose).ToArray(), null) is { } sf) return new(sf, false);
            if (Boxed.TryGetValue(owner, out var bxc) && bxc.IsPrimitive && ShimStatics[owner].GetMethod("_new", BindingFlags.Public | BindingFlags.Static, null, ps, null) is { } bf) return new(bf, false);
            // library constructors by descriptor (Gson's JsonPrimitive(Boolean|Number|Character) all map to (object))
            if (Libs.IsLibType(t)) { var lc = Rt.Refl.FindTranslated(t, "<init>", desc, false) ?? throw new MissingMemberException($"host ctor {owner}{desc}"); if (Environment.GetEnvironmentVariable("J2NET_DBGLIB") == "1") Console.Error.WriteLine($"LIBCTOR {owner}{desc} -> {lc.MetadataToken:x8}"); return new(lc, false); }
            var c = t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Jdk.On ? ps.Select(Loose).ToArray() : ps, null)
                ?? throw new MissingMemberException($"host ctor {owner}{desc}");
            return new(c, false);
        }
        var fl = BindingFlags.Public | BindingFlags.NonPublic | (isStatic ? BindingFlags.Static | BindingFlags.FlattenHierarchy : BindingFlags.Instance);
        // a translated library class: Java resolution by name + descriptor over its recorded metadata (descriptor-
        // suffixed overloads, bridges); a member inherited from a host base falls through to the .NET lookup
        if (Libs.IsLibType(t) && Rt.Refl.FindTranslated(t, name, desc, isStatic) is { } lm) return new(lm, false);
        // a runtime (host/library) member never names a type translated in this build: such a descriptor is not its member
        // (GetMethod would bind an assignable parameter: Iterable.forEach(Consumer) for forEach(BooleanConsumer))
        if (Jdk.On && IsHost(t.Assembly)) ps = ps.Select(Loose).ToArray();
        if (ps.Any(x => x is TypeBuilder || x.HasElementType && x.GetElementType() is TypeBuilder)) throw new MissingMemberException($"host {owner}.{name}{desc}");
        var mi = t.GetMethod(name, fl, null, ps, null);
        if (mi is null && (t.IsInterface || !isStatic)) foreach (var bi in t.GetInterfaces()) if ((mi = bi.GetMethod(name, fl, null, ps, null)) is not null) break;   // also default interface methods of a host class
        // only the java/lang/Object signatures (toString(String) of a missing class is not one: lazy link error)
        if (mi is null && !isStatic && name is "toString" or "hashCode" or "equals" or "getClass"
            && typeof(Rt.JObj).GetMethod(name, new[] { typeof(object) }.Concat(ps).ToArray()) is { } jo)
            return new(jo, true);
        // GetMethod also binds an array to an 'object' parameter: that is another overload
        if (mi is not null && mi.GetParameters() is var mps && Enumerable.Range(0, ps.Length).Any(i => ps[i].IsArray && !mps[i].ParameterType.IsArray)) mi = null;
        if (mi is null) throw new MissingMemberException($"host {owner}.{name}{desc}");
        if (Jdk.On && r != mi.ReturnType && !r.IsValueType && !mi.ReturnType.IsValueType && Loose(r) == typeof(object)) return new(mi, false);
        // Java covariant return types: the runtime member may return a base type (call site casts) or a more derived one
        if (mi.ReturnType != r && !(r == typeof(object) && !mi.ReturnType.IsValueType) && !(!r.IsValueType && !mi.ReturnType.IsValueType && (r.IsAssignableFrom(mi.ReturnType) || mi.ReturnType.IsAssignableFrom(r))))
            throw new MissingMemberException($"host {owner}.{name}{desc}: return {mi.ReturnType} != {r}");
        return new(mi, false);
    }

    MethodBase? FindInInterfaces(IEnumerable<string> itfs, string name, string desc, Type[] ps, bool defaultsOnly = false)
    {
        bool runtimePs = !ps.Any(x => x is TypeBuilder || x.HasElementType && x.GetElementType() is TypeBuilder);
        foreach (var itf in itfs)
        {
            if (_t.TryGetValue(itf, out var iti))
            {
                Define(iti);
                if (iti.Methods.TryGetValue(name + desc, out var im) && (!defaultsOnly || iti.Cf.Methods.FirstOrDefault(x => x.Name + x.Desc == name + desc) is { IsAbstract: false })) return im;
                if (FindInInterfaces(iti.Cf.Interfaces, name, desc, ps, defaultsOnly) is { } sub) return sub;
            }
            else if (runtimePs && MapItf(itf) is { IsInterface: true } rt)
            {
                MethodInfo? m = null;
                try
                {
                    m = rt.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, ps, null);
                    if (m is null) foreach (var bi in rt.GetInterfaces()) if ((m = bi.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, ps, null)) is not null) break;
                }
                catch (AmbiguousMatchException) { }
                if (m is not null && !m.GetParameters().Select(q => q.ParameterType).SequenceEqual(ps)) m = null;   // exact (GetMethod binds bool to an object parameter)
                if (m is not null && (!defaultsOnly || !m.IsAbstract)) return m;
            }
        }
        return null;
    }

    /// a Java default method in a sub-interface overrides the superinterfaces' method of the same erasure
    /// (fastutil: Int2ObjectMap.put(Integer,V) for java.util.Map.put, Int2ObjectFunction.get(Object) for fastutil Function.get).
    /// .NET counts a default interface method as an implementation of a base interface's method only with an explicit
    /// MethodImpl; without it every implementing class needed an AbstractMethodError stub for the base method.
    void DefineInterfaceOverrides(TInfo ti)
    {
        if (!ti.Cf.IsInterface) return;
        var defaults = ti.Cf.Methods.Where(m => !m.IsAbstract && !m.IsStatic && !m.IsPrivate && m.Name != "<clinit>" && !ti.Aliased.Contains(m.Name + m.Desc)).ToList();
        if (defaults.Count == 0) return;
        var seen = new HashSet<Type>();
        var bases = new List<(Type T, TInfo? Ti)>();
        void Visit(string itf)
        {
            if (_t.TryGetValue(itf, out var iti)) { if (seen.Add(iti.Tb)) { bases.Add((iti.Tb, iti)); foreach (var x in iti.Cf.Interfaces) Visit(x); } }
            else if (MapItf(itf) is { IsInterface: true } rt)
                foreach (var t in new[] { rt }.Concat(rt.GetInterfaces())) if (seen.Add(t)) bases.Add((t, null));
        }
        foreach (var i in ti.Cf.Interfaces) Visit(i);
        int fwdN = 0;
        // .NET: a MethodImpl in an interface must be final, so the default itself (which classes and sub-interfaces still
        // override by name) cannot be the implementation: a private final forwarder calls it virtually (C# explicit impl)
        void Over(MethodBuilder mb, MethodInfo baseM, Type[] ps, Type r)
        {
            var fwd = ti.Tb.DefineMethod("j2n$default$" + mb.Name + "$" + (fwdN++), MethodAttributes.Private | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig | MethodAttributes.NewSlot, r, ps);
            var il = fwd.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0); for (int i = 0; i < ps.Length; i++) il.Emit(OpCodes.Ldarg, i + 1);
            il.Emit(OpCodes.Callvirt, mb); il.Emit(OpCodes.Ret);
            ti.Tb.DefineMethodOverride(fwd, baseM);
            Feat("default method overrides superinterface");
        }
        foreach (var m in defaults)
        {
            var mb = ti.Methods[m.Name + m.Desc] as MethodBuilder; if (mb is null) continue;
            var (ps, r) = MapMethodDesc(m.Desc);
            foreach (var (bt, bti) in bases)
            {
                if (bti is not null)
                {
                    foreach (var bm in bti.Cf.Methods)
                        if (!bm.IsStatic && !bm.IsPrivate && bm.Name == m.Name && bti.Methods.TryGetValue(bm.Name + bm.Desc, out var bmb) && bmb is MethodBuilder bmbd
                            && !bti.Aliased.Contains(bm.Name + bm.Desc) && MapMethodDesc(bm.Desc) is var (bps, br) && br == r && bps.SequenceEqual(ps))
                        { try { Over(mb, bmbd, ps, r); } catch (Exception) { } }
                }
                else
                {
                    MethodInfo? bm = null;
                    if (ps.Any(x => x is TypeBuilder || x.HasElementType && x.GetElementType() is TypeBuilder) || r is TypeBuilder) continue;   // a runtime interface never names a translated type
                    try { bm = bt.GetMethod(m.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly, null, ps, null); } catch (AmbiguousMatchException) { }
                    if (bm is { IsVirtual: true } && bm.ReturnType == r && bm.GetParameters().Select(q => q.ParameterType).SequenceEqual(ps)) { try { Over(mb, bm, ps, r); } catch (Exception) { } }
                }
            }
        }
    }

    /// the .NET name a translated method got (DefineMembers): descriptor suffixes for missing classes / colliding overloads
    string ActualName(TInfo ti, MemberInfo m) => ti.Methods.TryGetValue(m.Name + m.Desc, out var mb) && mb is MethodBuilder b ? b.Name : NetName(m.Name, m.Desc);

    /// .NET interfaces a translated interface extends (transitively; dropped/missing ones are not there)
    HashSet<Type> ItfClosure(TInfo ti)
    {
        var res = new HashSet<Type>();
        void Add(Type t)
        {
            if (!res.Add(t)) return;
            if (t is TypeBuilder && _byTb.TryGetValue(t, out var xti)) { Define(xti); foreach (var i in xti.Itfs) Add(i); }
            else if (t is not TypeBuilder) foreach (var i in t.GetInterfaces()) res.Add(i);
        }
        Define(ti);
        foreach (var i in ti.Itfs) Add(i);
        return res;
    }

    /// .NET requires an abstract class to declare every interface method it does not implement (Java does not): add public
    /// abstract stubs so the type loads and subclasses override them by name + signature
    void DefineAbstractStubs(TInfo ti)
    {
        if (ti.Cf.IsInterface || ti.StubsDone) return;
        ti.StubsDone = true;
        if (ti.Cf.SuperName != "" && _t.TryGetValue(ti.Cf.SuperName, out var superTi)) DefineAbstractStubs(superTi);
        // a concrete class can also lack an interface method when a superclass/library it relied on is missing
        // (e.g. AbstractQueue.element, a codec base's decode): .NET refuses to load such a type (whole Build lost); the JVM loads
        // it and throws AbstractMethodError when the method is called. Concrete classes get throwing stubs.
        bool concrete = !ti.Cf.IsAbstract;
        void Stub(string name, Type r, Type[] ps, string itf)
        {
            if (!concrete) { (ti.Stubs ??= new()).Add(Key(name, ps)); ti.Tb.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Abstract | MethodAttributes.HideBySig, r, ps); return; }
            if (ObjectMethod(ti.Tb, name, ps)) return;
            var mb = ti.Tb.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, r, ps);
            var il = mb.GetILGenerator();
            il.Emit(OpCodes.Ldstr, "Receiver class " + ti.Cf.Name.Replace('/', '.') + " does not define or inherit an implementation of the resolved method '" + name + "' of interface " + itf.Replace('/', '.') + ".");
            il.Emit(OpCodes.Newobj, typeof(java.lang.AbstractMethodError).GetConstructor(new[] { typeof(string) })!); il.Emit(OpCodes.Throw);
            Problem($"{ti.Cf.Name}: interface method {itf}.{name} not implemented (AbstractMethodError stub)");
        }
        // an interface method that a host/library superclass provides, but not as a virtual method (Enum.name() for an interface with
        // name()): a forwarder with the interface's signature calls it
        void ViaBase(string name, Type r, Type[] ps, MethodInfo bm)
        {
            if (bm.IsVirtual && !bm.IsFinal && bm.IsPublic && bm.ReturnType == r) return;
            if (bm.ReturnType != r && (r.IsValueType || bm.ReturnType.IsValueType)) return;
            var mb = ti.Tb.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot, r, ps);
            var il = mb.GetILGenerator();
            for (int i = 0; i <= ps.Length; i++) il.Emit(OpCodes.Ldarg, i);
            il.Emit(OpCodes.Call, bm); if (r != bm.ReturnType && r != typeof(object)) il.Emit(OpCodes.Castclass, r); il.Emit(OpCodes.Ret);
        }
        var have = new HashSet<string>();
        var itfs = new List<string>();
        string Key(string n, Type[] ps) => n + "(" + string.Join(",", ps.Select(p => p.FullName ?? p.Name)) + ")";
        Type? runtimeParent = null;
        for (var c = ti; ;)
        {
            foreach (var m in c.Cf.Methods) if (!m.IsStatic && m.Name != "<init>") have.Add(Key(ActualName(c, m), MapMethodDesc(m.Desc).P));
            itfs.AddRange(c.Cf.Interfaces);
            if (c.Cf.SuperName != "" && _t.TryGetValue(c.Cf.SuperName, out var sup)) { c = sup; continue; }
            runtimeParent = c.Cf.SuperName == "" ? typeof(object) : MapClass(c.Cf.SuperName);
            break;
        }
        // default methods of the translated interfaces implement their superinterfaces' methods (MethodImpl,
        // DefineInterfaceOverrides): no stub for those
        // (only where the default's interface really extends the declaring one in .NET terms: a missing superinterface is dropped)
        var provided = new List<(string Key, HashSet<Type> Closure, Type Self, MethodBase M)>();
        {
            var dseen = new HashSet<string>();
            void Defaults(string itf)
            {
                if (!dseen.Add(itf) || !_t.TryGetValue(itf, out var iti)) return;
                HashSet<Type>? clo = null;
                foreach (var m in iti.Cf.Methods)
                    if (!m.IsAbstract && !m.IsStatic && !m.IsPrivate && m.Name != "<clinit>")
                        provided.Add((Key(ActualName(iti, m), MapMethodDesc(m.Desc).P), clo ??= ItfClosure(iti), iti.Tb, iti.Methods[m.Name + m.Desc]));
                foreach (var x in iti.Cf.Interfaces) Defaults(x);
            }
            foreach (var i in itfs) Defaults(i);
        }
        MethodInfo? Parent0(string n, Type[] ps)
        {
            if (runtimeParent is null || runtimeParent == typeof(object) || ps.Any(x => x is TypeBuilder || x.HasElementType && x.GetElementType() is TypeBuilder)) return null;
            var ms = runtimeParent.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Where(x => x.Name == n && !x.IsPrivate && !x.IsAssembly && x.GetParameters().Select(q => q.ParameterType).SequenceEqual(ps)).ToList();
            return ms.FirstOrDefault(x => !x.IsAbstract) ?? ms.FirstOrDefault();
        }
        bool Provided(string key, Type decl) => provided.Any(p => p.Key == key && (p.Self == decl || p.Closure.Contains(decl)));
        // an abstract superclass got a stub for an interface method, and this class adds an interface with a default for it: the
        // inherited stub would hide the default in .NET. Override it with a call of the (most specific) default.
        var inheritedStubs = new HashSet<string>();
        for (var c = ti; c.Cf.SuperName != "" && _t.TryGetValue(c.Cf.SuperName, out var sup2); c = sup2) if (sup2.Stubs is { } sst) inheritedStubs.UnionWith(sst);
        void OverStub(string name, Type r, Type[] ps)
        {
            var k = Key(name, ps);
            if (!inheritedStubs.Contains(k) || !have.Add(k)) return;
            var cand = provided.Where(p => p.Key == k).ToList();
            var best = cand.FirstOrDefault(p => !cand.Any(q => q.Self != p.Self && q.Closure.Contains(p.Self)));
            if (best.M is not MethodInfo dm) return;
            var mb = ti.Tb.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, r, ps);
            var il = mb.GetILGenerator();
            for (int i = 0; i <= ps.Length; i++) il.Emit(OpCodes.Ldarg, i);
            il.Emit(OpCodes.Call, dm); il.Emit(OpCodes.Ret);
        }
        var seen = new HashSet<string>();
        void Visit(string itf)
        {
            if (!seen.Add(itf)) return;
            if (_t.TryGetValue(itf, out var iti))
            {
                foreach (var m in iti.Cf.Methods.Where(m => m.IsAbstract && !m.IsStatic))
                {
                    var (ps, r) = MapMethodDesc(m.Desc);
                    var nn = ActualName(iti, m);
                    if (!have.Contains(Key(nn, ps)) && Provided(Key(nn, ps), iti.Tb)) { OverStub(nn, r, ps); continue; }
                    if (have.Add(Key(nn, ps)))
                        if (Parent0(nn, ps) is { } pm) { if (!pm.IsAbstract) ViaBase(nn, r, ps, pm); }
                        else Stub(nn, r, ps, itf);
                }
                foreach (var x in iti.Cf.Interfaces) Visit(x);
            }
            else if (MapItf(itf) is { IsInterface: true } rt)
            {
                foreach (var t in new[] { rt }.Concat(rt.GetInterfaces()))
                    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.IsAbstract))
                    {
                        var ps = m.GetParameters().Select(p => p.ParameterType).ToArray();
                        if (!have.Contains(Key(m.Name, ps)) && Provided(Key(m.Name, ps), t)) { OverStub(m.Name, m.ReturnType, ps); continue; }
                        if (have.Add(Key(m.Name, ps)))
                            if (Parent0(m.Name, ps) is { IsAbstract: false } pm) { if (!t.IsAssignableFrom(runtimeParent)) ViaBase(m.Name, m.ReturnType, ps, pm); }
                            else if (!RuntimeDefault(t, m, ps)) Stub(m.Name, m.ReturnType, ps, itf);
                    }
            }
        }
        // an interface of another assembly (JDK, library) has the method abstract, but a more specific one there has a default for it
        // (List.reversed for SequencedCollection.reversed, PrimitiveIterator.OfInt.forEachRemaining): nothing is missing
        List<Type>? rtItfs = null;
        bool RuntimeDefault(Type decl, MethodInfo m, Type[] ps)
        {
            if (rtItfs is null)
            {
                rtItfs = new(); var vs = new HashSet<string>();
                void Coll(string n) { if (!vs.Add(n)) return; if (_t.TryGetValue(n, out var x)) foreach (var y in x.Cf.Interfaces) Coll(y); else if (MapItf(n) is { IsInterface: true } r) foreach (var y in new[] { r }.Concat(r.GetInterfaces())) if (!rtItfs.Contains(y)) rtItfs.Add(y); }
                foreach (var i in itfs) Coll(i);
            }
            var subs = rtItfs.Where(u => u != decl && decl.IsAssignableFrom(u)).ToList();
            bool Same(MethodInfo x) => x.GetParameters().Select(q => q.ParameterType).SequenceEqual(ps);
            // its translation already carries the MethodImpl (DefineInterfaceOverrides)
            if (subs.Any(u => u.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Any(x => x.Name.StartsWith("j2n$default$" + m.Name + "$", StringComparison.Ordinal) && x.ReturnType == m.ReturnType && Same(x)))) return true;
            var ds = subs.SelectMany(u => u.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)).Where(x => x.Name == m.Name && !x.IsAbstract && Same(x) && x.ReturnType != m.ReturnType && !m.ReturnType.IsValueType && m.ReturnType.IsAssignableFrom(x.ReturnType)).ToList();
            // (same return type: the new method would implement the default's own slot too, and call itself for ever)
            if (ds.FirstOrDefault(x => !ds.Any(y => y != x && x.DeclaringType!.IsAssignableFrom(y.DeclaringType!) && y.DeclaringType != x.DeclaringType)) is not { } d) return false;
            var mb = ti.Tb.DefineMethod(m.Name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot, m.ReturnType, ps);
            var il = mb.GetILGenerator(); for (int i = 0; i <= ps.Length; i++) il.Emit(OpCodes.Ldarg, i);
            il.Emit(OpCodes.Callvirt, d); il.Emit(OpCodes.Ret);
            return true;
        }
        foreach (var i in itfs) Visit(i);
        // abstract methods of a runtime (host) base class that no translated class of the chain overrides (the
        // host's Java API differs from the application's: a missing overload, a changed signature). .NET refuses the type (and the
        // whole jar); the JVM throws AbstractMethodError at the call. Concrete classes get throwing overrides.
        if (concrete && runtimeParent is not null && runtimeParent != typeof(object))
        {
            for (var bt = runtimeParent; bt is not null && bt != typeof(object); bt = bt.BaseType)
                foreach (var m in bt.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.IsAbstract && !m.IsPrivate && !m.IsAssembly))
                {
                    var ps = m.GetParameters().Select(p => p.ParameterType).ToArray();
                    if (!have.Add(Key(m.Name, ps))) continue;
                    var impl = Parent0(m.Name, ps);
                    if (impl is { IsAbstract: false }) continue;
                    var mb = ti.Tb.DefineMethod(m.Name, (m.Attributes & MethodAttributes.MemberAccessMask) | MethodAttributes.Virtual | MethodAttributes.HideBySig, m.ReturnType, ps);
                    var il = mb.GetILGenerator();
                    il.Emit(OpCodes.Ldstr, "Receiver class " + ti.Cf.Name.Replace('/', '.') + " does not define or inherit an implementation of the resolved method 'abstract " + m.Name + "' of abstract class " + Rt.JClass.getName(bt) + ".");
                    il.Emit(OpCodes.Newobj, typeof(java.lang.AbstractMethodError).GetConstructor(new[] { typeof(string) })!); il.Emit(OpCodes.Throw);
                    Problem($"{ti.Cf.Name}: abstract method {Rt.JClass.getName(bt)}.{m.Name} not implemented (AbstractMethodError stub)");
                }
        }
    }

    readonly Dictionary<string, List<(string, Type[])>> _aom = new();
    /// the java/lang/Object methods an interface (or a superinterface) declares abstract
    List<(string Name, Type[] Ps)> AbstractObjectMethods(string itf)
    {
        if (_aom.TryGetValue(itf, out var l)) return l;
        var res = new HashSet<string>();
        if (_t.TryGetValue(itf, out var iti))
        {
            foreach (var m in iti.Cf.Methods) if (m.IsAbstract && m.Name + m.Desc is "equals(Ljava/lang/Object;)Z" or "hashCode()I" or "toString()Ljava/lang/String;") res.Add(m.Name);
            foreach (var x in iti.Cf.Interfaces) foreach (var (n, _) in AbstractObjectMethods(x)) res.Add(n);
        }
        else if (RuntimeType(itf) is { IsInterface: true } rt)
            foreach (var t in new[] { rt }.Concat(rt.GetInterfaces())) foreach (var m in t.GetMethods()) if (m.IsAbstract && (m.Name == "equals" && m.GetParameters() is [{ } p] && p.ParameterType == typeof(object) || m.Name is "hashCode" or "toString" && m.GetParameters().Length == 0)) res.Add(m.Name);
        return _aom[itf] = res.Select(n => (n, n == "equals" ? new[] { typeof(object) } : Type.EmptyTypes)).ToList();
    }

    /// equals/hashCode/toString declared abstract in an interface (Comparator, Map.Entry): every object has them
    static bool ObjectMethod(TypeBuilder tb, string name, Type[] ps)
    {
        var bm = (name, ps.Length) switch { ("equals", 1) when ps[0] == typeof(object) => nameof(Rt.BaseEquals), ("hashCode", 0) => nameof(Rt.BaseHash), ("toString", 0) => nameof(Rt.BaseString), _ => null };
        if (bm is null) return false;
        var hm = typeof(Rt).GetMethod(bm)!;
        var mb = tb.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, hm.ReturnType, ps);
        var il = mb.GetILGenerator();
        for (int i = 0; i <= ps.Length; i++) il.Emit(OpCodes.Ldarg, i);
        il.Emit(OpCodes.Call, hm); il.Emit(OpCodes.Ret);
        return true;
    }

    FieldInfo ResolveField(string owner, string name, bool isStatic)
    {
        if (!Jdk.On || !isStatic) return ResolveField0(owner, name, isStatic);
        if (JdkGlue.HasGlue(owner) && JdkGlue.GluePrefix + owner.Replace('/', '_') is var gn)
        {
            if (_t.TryGetValue(gn, out var gti)) { Define(gti); DefineMembers(gti); if (gti.Fields.TryGetValue(name, out var gf)) return gf; }
            else if (Libs.Find(gn)?.GetField(name, BindingFlags.Public | BindingFlags.Static) is { } lf) return lf;
        }
        try { return ResolveField0(owner, name, isStatic); }
        catch (MissingMemberException) when (_t.ContainsKey(JdkGlue.Companion + owner) || Libs.Find(JdkGlue.Companion + owner) is not null) { return ResolveField0(JdkGlue.Companion + owner, name, true); }
    }
    FieldInfo? ItfField(string itf, string name)
    {
        if (_t.TryGetValue(itf, out var ti)) { Define(ti); if (ti.Fields.TryGetValue(name, out var f)) return f; foreach (var i in ti.Cf.Interfaces) if (ItfField(i, name) is { } g) return g; return null; }
        if (RuntimeType(itf) is not { } rt) return null;
        foreach (var t in rt.GetInterfaces().Prepend(rt)) if (t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly) is { } f) return f;
        return null;
    }
    FieldInfo ResolveField0(string owner, string name, bool isStatic)
    {
        string? o = owner;
        while (o is not null && _t.TryGetValue(o, out var ti))
        {
            Define(ti);
            if (ti.Fields.TryGetValue(name, out var fb)) return fb;
            // JVMS 5.4.3.2: the direct superinterfaces before the superclass
            foreach (var i in ti.Cf.Interfaces) if (ItfField(i, name) is { } inf) return inf;
            o = ti.Cf.SuperName == "" ? null : ti.Cf.SuperName;
        }
        owner = o ?? "java/lang/Object";
        ExternalRefs.Add($"{owner}.{name} (field)");
        if (ShimStatics.TryGetValue(owner, out var sst) && sst.GetField(name, BindingFlags.Public | BindingFlags.Static) is { } sf) return sf;
        var t = MapClass(owner);
        if (isStatic && t.GetInterfaces().Select(i => i.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)).FirstOrDefault(x => x is not null) is { } itff && t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly) is null) return itff;
        return t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | (isStatic ? BindingFlags.Static | BindingFlags.FlattenHierarchy : BindingFlags.Instance))
            ?? throw new MissingMemberException($"host field {owner}.{name}");
    }

    // ================================================================== method bodies

    readonly struct SK(char k, string? uninit = null)
    {
        public readonly char K = k;            // I J F D A U(ninitialized new)
        public readonly string? New = uninit;   // class of 'new' for U
        public bool Wide => K is 'J' or 'D';
    }

    sealed partial class Body
    {
        readonly Translator T; readonly TInfo Ti; readonly MemberInfo M; readonly ILGenerator Il; readonly ClassFile Cf;
        readonly byte[] C;
        readonly Dictionary<int, Label> _labels = new();
        readonly Dictionary<int, List<SK>> _saved = new();
        readonly Dictionary<(int, char), LocalBuilder> _locals = new();
        readonly Dictionary<int, (int Arg, char K)> _args = new();
        readonly Dictionary<char, Stack<LocalBuilder>> _temps = new();
        List<SK> _st = new();

        public Body(Translator t, TInfo ti, MemberInfo m, ILGenerator il) { T = t; Ti = ti; M = m; Il = il; Cf = ti.Cf; C = m.Code!.Code; }

        static Type KType(char k) => k switch { 'I' => typeof(int), 'J' => typeof(long), 'F' => typeof(float), 'D' => typeof(double), _ => typeof(object) };
        static char KindOfType(Type t) => t == typeof(long) ? 'J' : t == typeof(float) ? 'F' : t == typeof(double) ? 'D' : t.IsPrimitive ? 'I' : 'A';

        void Push(char k) => _st.Add(new SK(k));
        SK Pop() { var s = _st[^1]; _st.RemoveAt(_st.Count - 1); return s; }
        void PopN(int n) { for (int i = 0; i < n; i++) Pop(); }

        int U1(int p) => C[p];
        int S1(int p) => (sbyte)C[p];
        int U2(int p) => (C[p] << 8) | C[p + 1];
        int S2(int p) => (short)((C[p] << 8) | C[p + 1]);
        int S4(int p) => (C[p] << 24) | (C[p + 1] << 16) | (C[p + 2] << 8) | C[p + 3];

        /// instruction length at pc (for the label pre-pass)
        int Len(int pc)
        {
            int op = C[pc];
            switch (op)
            {
                case 16: case 18: case 21: case 22: case 23: case 24: case 25: case 54: case 55: case 56: case 57: case 58: case 169: case 188: return 2;
                case 17: case 19: case 20: case 132: case 178: case 179: case 180: case 181: case 182: case 183: case 184: case 187: case 189: case 192: case 193: return 3;
                case >= 153 and <= 168: case 198: case 199: return 3;
                case 185: case 186: return 5;
                case 197: return 4;
                case 200: case 201: return 5;
                case 196: return C[pc + 1] == 132 ? 6 : 4;
                case 170: { int p = (pc + 4) & ~3; int lo = S4(p + 4), hi = S4(p + 8); return p + 12 + 4 * (hi - lo + 1) - pc; }
                case 171: { int p = (pc + 4) & ~3; int n = S4(p + 4); return p + 8 + 8 * n - pc; }
                default: return 1;
            }
        }

        Label L(int pc) => _labels.TryGetValue(pc, out var l) ? l : _labels[pc] = Il.DefineLabel();
        void Save(int target) { if (!_saved.ContainsKey(target)) _saved[target] = new List<SK>(_st); }

        LocalBuilder Temp(char k) { if (_temps.TryGetValue(k, out var s) && s.Count > 0) return s.Pop(); return Il.DeclareLocal(KType(k)); }
        void Free(char k, LocalBuilder lb) { if (!_temps.TryGetValue(k, out var s)) _temps[k] = s = new(); s.Push(lb); }

        void Load(int slot, char k)
        {
            if (_args.TryGetValue(slot, out var a) && a.K == k) { Il.Emit(OpCodes.Ldarg, a.Arg); }
            else Il.Emit(OpCodes.Ldloc, Local(slot, k));
            Push(k);
        }
        void Store(int slot, char k)
        {
            Pop();
            if (_args.TryGetValue(slot, out var a) && a.K == k) Il.Emit(OpCodes.Starg, a.Arg);
            else Il.Emit(OpCodes.Stloc, Local(slot, k));
        }
        LocalBuilder Local(int slot, char k) => _locals.TryGetValue((slot, k), out var lb) ? lb : _locals[(slot, k)] = Il.DeclareLocal(KType(k));

        // -------------------------------------------------------------- exception handling (v1)
        // Java exception tables are arbitrary pc ranges; IL needs nested structured regions. Instead of restructuring, a method
        // with handlers runs as a restartable dispatcher (same idea as a state machine):
        //   pend = 0; restart: .try { switch(pend) -> handler entry (push exception, br handler pc); <whole body> }
        //                    catch (object) { ex = Rt.Exc.J(caught); match ex against the handler list of the current
        //                                     'context' (ctx = set of table entries covering the faulting pc, in table order);
        //                                     pend = handler; leave restart  | no match: throw ex }
        // ctx is a local updated wherever the covering set changes (and at every branch target), so the faulting pc's ctx is
        // known without per-instruction bookkeeping. Returns inside the region become 'stloc ret; leave retLabel'.
        bool _eh;
        static readonly bool _noRegions = Environment.GetEnvironmentVariable("J2NET_EH_DISPATCH") == "1";   // test: the dispatcher for every method
        LocalBuilder? _ctxLoc, _pendLoc, _exLoc, _retLoc;
        Label _retLabel;

        public void Emit()
        {
            if (M.Name == "<clinit>") T.EmitConstStores(Ti, Il);   // JVM sets ConstantValue fields before <clinit>
            // argument slots
            int slot = 0, argi = 0;
            if (!M.IsStatic) _args[slot++] = (argi++, 'A');
            foreach (var k in ParamKinds(M.Desc)) { _args[slot] = (argi++, k); slot += k is 'J' or 'D' ? 2 : 1; }
            // label pre-pass
            var starts = new List<int>();
            for (int pc = 0; pc < C.Length; pc += Len(pc))
            {
                starts.Add(pc);
                int op = C[pc];
                if (op is >= 153 and <= 168 or 198 or 199) L(pc + S2(pc + 1));
                else if (op is 200) L(pc + S4(pc + 1));
                else if (op is 170 or 171)
                {
                    int p = (pc + 4) & ~3; L(pc + S4(p));
                    if (op == 170) { int lo = S4(p + 4), hi = S4(p + 8); for (int i = 0; i <= hi - lo; i++) L(pc + S4(p + 12 + 4 * i)); }
                    else { int n = S4(p + 4); for (int i = 0; i < n; i++) L(pc + S4(p + 12 + 8 * i)); }
                }
            }
            FindScalars(starts); FindLoops(starts);
            // Java StackOverflowError is catchable; a .NET stack overflow kills the process. Methods that call back into translated
            // code (the only way to recurse) probe the stack first: InsufficientExecutionStackException -> StackOverflowError.
            if (starts.Any(pc => C[pc] is >= 182 and <= 185 && T._t.ContainsKey(Cf.MemberRef(U2(pc + 1)).Owner)) && T.MayRecurse(Cf, M))
            {
                _recursive = true;
                Helper("probe");
            }
            var exs = M.Code!.Exceptions;
            if (exs.Count > 0 && !_noRegions && PlanRegions(starts, exs)) { T.Feat("exception handlers (try/catch/finally)"); if (_regions!.Count == 0) { _regions = null; EmitBody(starts, new()); } else EmitRegions(starts); return; }
            if (exs.Count > 0) T.Feat("exception dispatcher");
            _eh = exs.Count > 0;
            var ctxOf = new Dictionary<int, int>();
            var ctxLists = new List<List<int>> { new() };
            var hps = new List<int>();
            Label[] hentry = Array.Empty<Label>();
            if (_eh)
            {
                T.Feat("exception handlers (try/catch/finally)");
                foreach (var e in exs) if (!hps.Contains(e.HandlerPc)) hps.Add(e.HandlerPc);
                foreach (var hp in hps) { L(hp); _saved[hp] = new List<SK> { new SK('A') }; }
                var ids = new Dictionary<string, int> { [""] = 0 };
                foreach (var pc in starts)
                {
                    var lst = new List<int>();
                    for (int i = 0; i < exs.Count; i++) if (exs[i].StartPc <= pc && pc < exs[i].EndPc) lst.Add(i);
                    var key = string.Join(",", lst);
                    if (!ids.TryGetValue(key, out var id)) { ids[key] = id = ctxLists.Count; ctxLists.Add(lst); }
                    ctxOf[pc] = id;
                }
                _ctxLoc = Il.DeclareLocal(typeof(int)); _pendLoc = Il.DeclareLocal(typeof(int)); _exLoc = Il.DeclareLocal(typeof(java.lang.Throwable));
                var rt = M.Name is "<init>" or "<clinit>" ? typeof(void) : T.MapMethodDesc(M.Desc).R;
                if (rt != typeof(void)) _retLoc = Il.DeclareLocal(rt);
                _retLabel = Il.DefineLabel();
                Il.Emit(OpCodes.Ldc_I4_0); Il.Emit(OpCodes.Stloc, _pendLoc);
                var restart = Il.DefineLabel(); Il.MarkLabel(restart);
                Il.BeginExceptionBlock();
                hentry = hps.Select(_ => Il.DefineLabel()).ToArray();
                Il.Emit(OpCodes.Ldloc, _pendLoc); Il.Emit(OpCodes.Ldc_I4_1); Il.Emit(OpCodes.Sub); Il.Emit(OpCodes.Switch, hentry);
                EmitBody(starts, ctxOf);
                for (int i = 0; i < hps.Count; i++) { Il.MarkLabel(hentry[i]); Il.Emit(OpCodes.Ldloc, _exLoc); Il.Emit(OpCodes.Br, L(hps[i])); }
                Il.BeginCatchBlock(typeof(object));
                Il.Emit(OpCodes.Call, typeof(Rt.Exc).GetMethod(nameof(Rt.Exc.J))!); Il.Emit(OpCodes.Stloc, _exLoc);
                var cl = ctxLists.Select(_ => Il.DefineLabel()).ToArray();
                var noMatch = Il.DefineLabel();
                Il.Emit(OpCodes.Ldloc, _ctxLoc); Il.Emit(OpCodes.Switch, cl); Il.Emit(OpCodes.Br, noMatch);
                for (int c = 0; c < ctxLists.Count; c++)
                {
                    Il.MarkLabel(cl[c]);
                    foreach (var ei in ctxLists[c])
                    {
                        var e = exs[ei]; int hidx = hps.IndexOf(e.HandlerPc) + 1;
                        var next = Il.DefineLabel();
                        if (e.CatchType != 0)
                        {
                            var ccn = Cf.ClassName(e.CatchType);
                            // a catch type the host does not have can never match a thrown object: skip the entry
                            if (T._t.ContainsKey(ccn) is false && T.RuntimeType(ccn) is null) { T.Problem($"{Cf.Name}.{M}: catch type {ccn} unknown (handler never matches)"); Il.MarkLabel(next); continue; }
                            var ct = T.MapClass(ccn);
                            Il.Emit(OpCodes.Ldloc, _exLoc); Il.Emit(OpCodes.Isinst, ct); Il.Emit(OpCodes.Brfalse, next);
                        }
                        Il.Emit(OpCodes.Ldc_I4, hidx); Il.Emit(OpCodes.Stloc, _pendLoc); Il.Emit(OpCodes.Leave, restart);
                        Il.MarkLabel(next);
                    }
                    Il.Emit(OpCodes.Br, noMatch);
                }
                Il.MarkLabel(noMatch);
                Il.Emit(OpCodes.Ldloc, _exLoc); Il.Emit(OpCodes.Throw);
                Il.EndExceptionBlock();
                Il.MarkLabel(_retLabel);
                if (_retLoc is not null) Il.Emit(OpCodes.Ldloc, _retLoc);
                Il.Emit(OpCodes.Ret);
                return;
            }
            EmitBody(starts, ctxOf);
        }

        /// constant pool entries of the method's class constants and calls
        public List<CpEntry> Constants()
        {
            var l = new List<CpEntry>();
            for (int pc = 0; pc < C.Length; pc += Len(pc)) if (C[pc] is 18 or 19 or >= 182 and <= 184) l.Add(Cf.Cp[C[pc] == 18 ? U1(pc + 1) : U2(pc + 1)]!);
            return l;
        }

        /// resolves every member / class / bootstrap the method references, without emitting; returns the first failure
        public string? LinkCheck()
        {
            try
            {
                for (int pc = 0; pc < C.Length; pc += Len(pc))
                {
                    int op = C[pc];
                    switch (op)
                    {
                        // fields, methods and classes link lazily at their call site (Body.SiteError), like the JVM
                        case 168: case 169: case 201: return "jsr/ret (pre-Java-7 class file)";
                    }
                }
                return null;
            }
            catch (Exception e) { return e.Message; }
        }

        void EmitBody(List<int> starts, Dictionary<int, int> ctxOf)
        {
            bool reachable = true; int prevCtx = -1;
            foreach (var pc in starts)
            {
                if (!reachable) _st = _saved.TryGetValue(pc, out var sv) ? new List<SK>(sv) : new List<SK>();
                bool isLabel = _labels.TryGetValue(pc, out var lab);
                if (isLabel) Il.MarkLabel(lab);
                if (!_eh && (reachable || isLabel) && (_reach is null || _reach.ContainsKey(pc))) LoopCopy(pc, starts);
                if (_eh && (isLabel || ctxOf[pc] != prevCtx)) { Il.Emit(OpCodes.Ldc_I4, ctxOf[pc]); Il.Emit(OpCodes.Stloc, _ctxLoc!); }
                if (_eh) prevCtx = ctxOf[pc];
                _cur = pc;
                if (_skipPc == pc || _reach is not null && !_reach.ContainsKey(pc)) { reachable = false; continue; }
                reachable = Op(pc);
            }
            // a branch target that is not an instruction start of the emitted body (never seen with javac, but
            // obfuscated/shaded bytecode has it) left its label unmarked: the whole assembly failed to save/load. Mark such labels
            // here (after the last instruction, so only those branches reach it) and throw like the JVM's verifier would.
            var startSet = new HashSet<int>(starts);
            var stray = _labels.Where(kv => !startSet.Contains(kv.Key)).ToList();
            if (stray.Count > 0)
            {
                foreach (var kv in stray) Il.MarkLabel(kv.Value);
                T.Problem($"{Cf.Name}.{M}: branch target pc {string.Join(",", stray.Select(kv => kv.Key))} is not an instruction (VerifyError at run time)");
                Il.Emit(OpCodes.Ldstr, "Bad branch target in " + Cf.Name.Replace('/', '.') + "." + M.Name);
                Il.Emit(OpCodes.Newobj, typeof(java.lang.VerifyError).GetConstructor(new[] { typeof(string) })!); Il.Emit(OpCodes.Throw);
            }
        }

        void Return(bool value)
        {
            if (value) Pop();
            if (_eh || _open.Count > 0) { _retUsed = true; if (value) Il.Emit(OpCodes.Stloc, _retLoc!); Il.Emit(OpCodes.Leave, _retLabel); }
            else
            {
                // 'call; ret' is an implicit tail call for the .NET compilers: endless recursion became an endless loop (native AOT)
                // instead of a StackOverflowError
                if (_recursive) Il.Emit(OpCodes.Nop);
                Il.Emit(OpCodes.Ret);
            }
        }
        bool _recursive;

        static readonly Type[] NoTypes = Type.EmptyTypes;
        void Helper(string name) { var m = typeof(Rt.Ops).GetMethod(name)!; Il.Emit(OpCodes.Call, m); }

        /// emits one instruction; returns false if control does not fall through
        bool Op(int pc)
        {
            int op = C[pc];
            if (TestEmitFail is { } tf && M.Name == tf && pc > 8) throw new InvalidOperationException("test: emit failure (J2NET_TEST_EMITFAIL)");   // CloseFailedBody test hook
            T.Feat("op " + op.ToString("D3"));
            if (ScalarOp(pc)) return true;
            switch (op)
            {
                case 0: return true;
                case 1: Il.Emit(OpCodes.Ldnull); Push('A'); return true;
                case >= 2 and <= 8: Il.Emit(OpCodes.Ldc_I4, op - 3); Push('I'); return true;
                case 9: case 10: Il.Emit(OpCodes.Ldc_I8, (long)(op - 9)); Push('J'); return true;
                case >= 11 and <= 13: Il.Emit(OpCodes.Ldc_R4, (float)(op - 11)); Push('F'); return true;
                case 14: case 15: Il.Emit(OpCodes.Ldc_R8, (double)(op - 14)); Push('D'); return true;
                case 16: Il.Emit(OpCodes.Ldc_I4, S1(pc + 1)); Push('I'); return true;
                case 17: Il.Emit(OpCodes.Ldc_I4, S2(pc + 1)); Push('I'); return true;
                case 18: Ldc(U1(pc + 1)); return true;
                case 19: case 20: Ldc(U2(pc + 1)); return true;
                case 21: Load(U1(pc + 1), 'I'); return true;
                case 22: Load(U1(pc + 1), 'J'); return true;
                case 23: Load(U1(pc + 1), 'F'); return true;
                case 24: Load(U1(pc + 1), 'D'); return true;
                case 25: Load(U1(pc + 1), 'A'); return true;
                case >= 26 and <= 45: Load((op - 26) % 4, "IJFDA"[(op - 26) / 4]); return true;
                case >= 46 and <= 53:
                    PopN(2); ArrIdx(false, 'I');
                    Il.Emit(op switch { 46 => OpCodes.Ldelem_I4, 47 => OpCodes.Ldelem_I8, 48 => OpCodes.Ldelem_R4, 49 => OpCodes.Ldelem_R8, 50 => OpCodes.Ldelem_Ref, 51 => OpCodes.Ldelem_I1, 52 => OpCodes.Ldelem_U2, _ => OpCodes.Ldelem_I2 });
                    Push("IJFDAIII"[op - 46]); return true;
                case 54: Store(U1(pc + 1), 'I'); return true;
                case 55: Store(U1(pc + 1), 'J'); return true;
                case 56: Store(U1(pc + 1), 'F'); return true;
                case 57: Store(U1(pc + 1), 'D'); return true;
                case 58: Store(U1(pc + 1), 'A'); return true;
                case >= 59 and <= 78: Store((op - 59) % 4, "IJFDA"[(op - 59) / 4]); return true;
                case 83: PopN(3); Helper("aastore"); return true;
                case >= 79 and <= 86:
                    PopN(3); ArrIdx(true, "IJFDAIII"[op - 79]);
                    Il.Emit(op switch { 79 => OpCodes.Stelem_I4, 80 => OpCodes.Stelem_I8, 81 => OpCodes.Stelem_R4, 82 => OpCodes.Stelem_R8, 83 => OpCodes.Stelem_Ref, 84 => OpCodes.Stelem_I1, _ => OpCodes.Stelem_I2 });
                    return true;
                case 87: Pop(); Il.Emit(OpCodes.Pop); return true;
                case 88: { var a = Pop(); Il.Emit(OpCodes.Pop); if (!a.Wide) { Pop(); Il.Emit(OpCodes.Pop); } return true; }
                case 89:
                {
                    var a = _st[^1];
                    if (a.K == 'U') { _st.Add(a); return true; }   // new/dup: no IL (newobj at <init>)
                    Il.Emit(OpCodes.Dup); _st.Add(a); return true;
                }
                case 90: case 91: case 92: case 93: case 94: case 95: StackShuffle(op); return true;
                case >= 96 and <= 131: Arith(op); return true;
                case 132:
                {
                    int s = U1(pc + 1), c = S1(pc + 2);
                    Load(s, 'I'); Il.Emit(OpCodes.Ldc_I4, c); Il.Emit(OpCodes.Add); Store(s, 'I'); return true;
                }
                case >= 133 and <= 147: Conv(op); return true;
                case 148: PopN(2); Helper("lcmp"); Push('I'); return true;
                case 149: PopN(2); Helper("fcmpl"); Push('I'); return true;
                case 150: PopN(2); Helper("fcmpg"); Push('I'); return true;
                case 151: PopN(2); Helper("dcmpl"); Push('I'); return true;
                case 152: PopN(2); Helper("dcmpg"); Push('I'); return true;
                case >= 153 and <= 158:
                {
                    Pop(); int tgt = pc + S2(pc + 1); Save(tgt);
                    if (op == 153) Br(OpCodes.Brfalse, tgt);
                    else if (op == 154) Br(OpCodes.Brtrue, tgt);
                    else { Il.Emit(OpCodes.Ldc_I4_0); Br(op switch { 155 => OpCodes.Blt, 156 => OpCodes.Bge, 157 => OpCodes.Bgt, _ => OpCodes.Ble }, tgt); }
                    return true;
                }
                case >= 159 and <= 166:
                {
                    PopN(2); int tgt = pc + S2(pc + 1); Save(tgt);
                    Br(op switch { 159 or 165 => OpCodes.Beq, 160 or 166 => OpCodes.Bne_Un, 161 => OpCodes.Blt, 162 => OpCodes.Bge, 163 => OpCodes.Bgt, _ => OpCodes.Ble }, tgt);
                    return true;
                }
                case 167: { int tgt = pc + S2(pc + 1); Save(tgt); Br(OpCodes.Br, tgt); return false; }
                case 200: { int tgt = pc + S4(pc + 1); Save(tgt); Br(OpCodes.Br, tgt); return false; }
                case 168: case 169: case 201: throw new NotSupportedException("jsr/ret (pre-Java-7 class file)");
                case 170:
                {
                    Pop(); int p = (pc + 4) & ~3; int def = pc + S4(p), lo = S4(p + 4), hi = S4(p + 8);
                    var ls = new Label[hi - lo + 1];
                    for (int i = 0; i < ls.Length; i++) { int t = pc + S4(p + 12 + 4 * i); Save(t); ls[i] = SwitchTarget(t); }
                    Save(def);
                    if (lo != 0) { Il.Emit(OpCodes.Ldc_I4, lo); Il.Emit(OpCodes.Sub); }
                    Il.Emit(OpCodes.Switch, ls); Br(OpCodes.Br, def);
                    T.Feat("tableswitch"); return false;
                }
                case 171:
                {
                    Pop(); int p = (pc + 4) & ~3; int def = pc + S4(p), n = S4(p + 4);
                    var key = Temp('I'); Il.Emit(OpCodes.Stloc, key);
                    for (int i = 0; i < n; i++) Save(pc + S4(p + 12 + 8 * i));
                    // the keys are in ascending order: halve the range until few are left
                    void Search(int a, int b)
                    {
                        if (b - a <= 4) { for (int i = a; i < b; i++) { Il.Emit(OpCodes.Ldloc, key); Il.Emit(OpCodes.Ldc_I4, S4(p + 8 + 8 * i)); Br(OpCodes.Beq, pc + S4(p + 12 + 8 * i)); } return; }
                        int m = (a + b) / 2; var upper = Il.DefineLabel(); var done = Il.DefineLabel();
                        Il.Emit(OpCodes.Ldloc, key); Il.Emit(OpCodes.Ldc_I4, S4(p + 8 + 8 * m)); Il.Emit(OpCodes.Bge, upper);
                        Search(a, m); Il.Emit(OpCodes.Br, done);
                        Il.MarkLabel(upper); Search(m, b); Il.MarkLabel(done);
                    }
                    Search(0, n);
                    Free('I', key); Save(def); Br(OpCodes.Br, def);
                    T.Feat("lookupswitch"); return false;
                }
                case >= 172 and <= 176: Return(true); return false;
                case 177: Return(false); return false;
                case 178: case 179: case 180: case 181:
                {
                    var (o, n, d, _) = Cf.MemberRef(U2(pc + 1));
                    bool st = op is 178 or 179;
                    char k = KindOfDesc(d);
                    FieldInfo f;
                    try { f = T.ResolveField(o, n, st); }
                    catch (Exception e) when (e is MissingMemberException or NotSupportedException)
                    {
                        T.Problem($"{Cf.Name}.{M}: {e.Message} (NoSuchFieldError at run time)");
                        OwnerCheck(o);
                        return SiteError(typeof(java.lang.NoSuchFieldError), "Class " + o.Replace('/', '.') + " does not have member field '" + JavaType(d) + " " + n + "'",
                            op switch { 178 => 0, 179 => 1, 180 => 1, _ => 2 }, op is 178 or 180 ? k : '\0');
                    }
                    bool vol = T._volatile.Contains(f); if (vol) { Il.Emit(OpCodes.Volatile); T.Feat("volatile field access"); }
                    if (op == 178) { Il.Emit(OpCodes.Ldsfld, f); Push(k); }
                    else if (op == 179) { Pop(); Il.Emit(OpCodes.Stsfld, f); }
                    else if (op == 180) { Pop(); Il.Emit(OpCodes.Ldfld, f); Push(k); }
                    else { PopN(2); Il.Emit(OpCodes.Stfld, f); }
                    // JLS 17.4: a volatile write is seen before every later volatile read of the same thread. The IL prefix only gives release order;
                    // without the full fence a lock of the "write my flag, then read yours" kind can lose a wake-up.
                    if (vol && (op == 179 || op == 181)) Il.Emit(OpCodes.Call, typeof(System.Threading.Interlocked).GetMethod(nameof(System.Threading.Interlocked.MemoryBarrier))!);
                    return true;
                }
                case 182: case 183: case 184: case 185: Invoke(op, pc); return true;
                case 186: Indy(pc); return true;
                case 187: _st.Add(new SK('U', Cf.ClassName(U2(pc + 1)))); return true;
                case 188:
                {
                    Pop(); Helper("chkSize");
                    Il.Emit(OpCodes.Newarr, U1(pc + 1) switch { 4 => typeof(bool), 5 => typeof(char), 6 => typeof(float), 7 => typeof(double), 8 => typeof(sbyte), 9 => typeof(short), 10 => typeof(int), _ => typeof(long) });
                    Push('A'); return true;
                }
                case 189 when MissingClass(Cf.ClassName(U2(pc + 1))): T.Problem($"{Cf.Name}.{M}: missing class {Cf.ClassName(U2(pc + 1))} (NoClassDefFoundError at run time)"); Pop(); return SiteError(typeof(java.lang.NoClassDefFoundError), Cf.ClassName(U2(pc + 1)), 0, 'A');
                // HotSpot checks null before resolving the class of checkcast/instanceof: (Missing) null passes and
                // null instanceof Missing is false; a non-null object throws NoClassDefFoundError
                case 192 or 193 when MissingClass(Cf.ClassName(U2(pc + 1))):
                {
                    var mcn = Cf.ClassName(U2(pc + 1));
                    T.Problem($"{Cf.Name}.{M}: missing class {mcn} (NoClassDefFoundError at run time)"); Pop();
                    var isNull = Il.DefineLabel();
                    Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Brfalse, isNull); Il.Emit(OpCodes.Pop);
                    Il.Emit(OpCodes.Ldstr, mcn); Il.Emit(OpCodes.Newobj, typeof(java.lang.NoClassDefFoundError).GetConstructor(new[] { typeof(string) })!); Il.Emit(OpCodes.Throw);
                    Il.MarkLabel(isNull);
                    if (op == 193) { Il.Emit(OpCodes.Pop); Il.Emit(OpCodes.Ldc_I4_0); Push('I'); } else Push('A');
                    T.Feat("lazy link error site");
                    return true;
                }
                case 189: Pop(); Helper("chkSize"); Il.Emit(OpCodes.Newarr, T.ArrayOf(T.MapClass(Cf.ClassName(U2(pc + 1)))).GetElementType()!); Push('A'); return true;
                case 190: Pop(); Il.Emit(OpCodes.Ldlen); Il.Emit(OpCodes.Conv_I4); Push('I'); return true;
                case 191: Pop(); Il.Emit(OpCodes.Throw); T.Feat("athrow"); return false;
                case 192:
                {
                    var cn = Cf.ClassName(U2(pc + 1));
                    if (VirtualItf.Contains(cn)) { Il.Emit(OpCodes.Ldstr, cn); Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.CheckCast))!); return true; }
                    var t = Boxed.TryGetValue(cn, out var bt0) && bt0 != typeof(object) ? bt0 : T.MapClass(cn);
                    if (t.IsValueType) Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.CheckBox))!.MakeGenericMethod(t));   // checkcast Integer: type check only
                    else if (t != typeof(object)) Il.Emit(OpCodes.Castclass, t);
                    return true;
                }
                case 193:
                {
                    Pop(); var cn = Cf.ClassName(U2(pc + 1));
                    if (VirtualItf.Contains(cn)) { Il.Emit(OpCodes.Ldstr, cn); Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.InstOf))!); Push('I'); return true; }
                    var t = Boxed.TryGetValue(cn, out var bt) ? bt : T.MapClass(cn);
                    if (t == typeof(object)) { Il.Emit(OpCodes.Ldnull); Il.Emit(OpCodes.Cgt_Un); }
                    else { Il.Emit(OpCodes.Isinst, t); Il.Emit(OpCodes.Ldnull); Il.Emit(OpCodes.Cgt_Un); }
                    Push('I'); return true;
                }
                case 194: Pop(); Helper("monitorEnter"); T.Feat("monitor"); return true;
                case 195: Pop(); Helper("monitorExit"); return true;
                case 196:
                {
                    int wop = C[pc + 1], idx = U2(pc + 2);
                    if (wop == 132) { int c = S2(pc + 4); Load(idx, 'I'); Il.Emit(OpCodes.Ldc_I4, c); Il.Emit(OpCodes.Add); Store(idx, 'I'); return true; }
                    if (wop is >= 21 and <= 25) { Load(idx, "IJFDA"[wop - 21]); return true; }
                    if (wop is >= 54 and <= 58) { Store(idx, "IJFDA"[wop - 54]); return true; }
                    throw new NotSupportedException("wide " + wop);
                }
                case 197:
                {
                    // multianewarray: Java arrays of arrays = .NET jagged arrays; Ops.multiNew allocates the given dimensions
                    var at = T.MapClass(Cf.ClassName(U2(pc + 1))); int nd = U1(pc + 3);
                    var tmp = new LocalBuilder[nd];
                    for (int i = nd - 1; i >= 0; i--) { tmp[i] = Temp('I'); Il.Emit(OpCodes.Stloc, tmp[i]); Pop(); }
                    Il.Emit(OpCodes.Ldtoken, at); Il.Emit(OpCodes.Call, typeof(Type).GetMethod(nameof(Type.GetTypeFromHandle))!);
                    Il.Emit(OpCodes.Ldc_I4, nd); Il.Emit(OpCodes.Newarr, typeof(int));
                    for (int i = 0; i < nd; i++) { Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i); Il.Emit(OpCodes.Ldloc, tmp[i]); Il.Emit(OpCodes.Stelem_I4); Free('I', tmp[i]); }
                    Helper("multiNew"); Il.Emit(OpCodes.Castclass, at);
                    Push('A'); T.Feat("multianewarray"); return true;
                }
                case 198: case 199:
                {
                    Pop(); int tgt = pc + S2(pc + 1); Save(tgt);
                    Br(op == 198 ? OpCodes.Brfalse : OpCodes.Brtrue, tgt); return true;
                }
            }
            throw new NotSupportedException("opcode " + op);
        }

        /// Java array index check (AIOOBE "Index i out of bounds for length n"; null array -> NRE -> NPE):
        /// stack [arr, idx(, val)] -> same stack, after Ops.chkIdx(arr.Length, idx)
        void ArrIdx(bool store, char vk)
        {
            if (_copy is not null && _copy.Safe.Contains(_cur)) return;
            LocalBuilder? v = null;
            if (store) { v = Temp(vk); Il.Emit(OpCodes.Stloc, v); }
            var i = Temp('I'); Il.Emit(OpCodes.Stloc, i);
            Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldlen); Il.Emit(OpCodes.Conv_I4); Il.Emit(OpCodes.Ldloc, i); Helper("chkIdx");
            Free('I', i);
            if (v is not null) { Il.Emit(OpCodes.Ldloc, v); Free(vk, v); }
        }

        /// lazy linking: the instruction throws a LinkageError when it runs (the rest of the method works). The stack model
        /// drops the operands and pushes the result kind; code after the throw is unreachable for the JIT.
        bool SiteError(Type err, string msg, int pops, char push)
        {
            if (_missingOwner is { } mo) { err = typeof(java.lang.NoClassDefFoundError); msg = mo; _missingOwner = null; }
            Il.Emit(OpCodes.Ldstr, msg); Il.Emit(OpCodes.Newobj, err.GetConstructor(new[] { typeof(string) })!); Il.Emit(OpCodes.Throw);
            PopN(pops); if (push != '\0') Push(push);
            // the code after the throw is dead, but the IL writer derives the method's maximum stack depth from it: put the values the
            // model expects on the (dead) stack, or a later pop makes the computed depth too small
            foreach (var x in _st)
                switch (x.K) { case 'U': break; case 'I': Il.Emit(OpCodes.Ldc_I4_0); break; case 'J': Il.Emit(OpCodes.Ldc_I8, 0L); break; case 'F': Il.Emit(OpCodes.Ldc_R4, 0f); break; case 'D': Il.Emit(OpCodes.Ldc_R8, 0d); break; default: Il.Emit(OpCodes.Ldnull); break; }
            T.Feat("lazy link error site");
            return true;
        }
        string? _missingOwner;   // set before SiteError when the member's class itself is missing (JVM: NoClassDefFoundError)
        void OwnerCheck(string owner) { _missingOwner = MissingClass(owner) ? owner : null; }
        static string JavaType(string d)
        {
            int dims = 0; while (d[dims] == '[') dims++;
            var b = d[dims] switch { 'I' => "int", 'J' => "long", 'Z' => "boolean", 'B' => "byte", 'C' => "char", 'S' => "short", 'F' => "float", 'D' => "double", 'V' => "void", _ => d[(dims + 1)..d.IndexOf(';')].Replace('/', '.') };
            return b + string.Concat(Enumerable.Repeat("[]", dims));
        }
        static string JavaParams(string desc)
        {
            var l = new List<string>(); int i = 1;
            while (desc[i] != ')') { int s0 = i; while (desc[i] == '[') i++; if (desc[i] == 'L') i = desc.IndexOf(';', i); i++; l.Add(JavaType(desc[s0..i])); }
            return string.Join(", ", l);
        }
        /// class operand of new/anewarray/checkcast/instanceof/ldc that no translated, host type provides
        bool MissingClass(string cn) => !cn.StartsWith('[') && !VirtualItf.Contains(cn) && !ShimStatics.ContainsKey(cn)   /* a shim-static owner (Math, System...) exists: its missing member is NoSuchMethodError */ && !Boxed.ContainsKey(cn) && cn is not ("java/lang/Object" or "java/lang/String" or "java/lang/Class")
            && !T._t.ContainsKey(cn) && T.RuntimeType(cn) is null;

        static char KindOfDesc(string d) { int i = 0; return KindOf(d, ref i); }

        void Ldc(int idx)
        {
            var e = Cf.Cp[idx]!;
            switch (e.Tag)
            {
                case CpTag.Integer: Il.Emit(OpCodes.Ldc_I4, e.I); Push('I'); break;
                case CpTag.Float: Il.Emit(OpCodes.Ldc_R4, e.F); Push('F'); break;
                case CpTag.Long: Il.Emit(OpCodes.Ldc_I8, e.L); Push('J'); break;
                case CpTag.Double: Il.Emit(OpCodes.Ldc_R8, e.D); Push('D'); break;
                case CpTag.String: Il.Emit(OpCodes.Ldstr, Cf.Utf8(e.A)); Push('A'); break;
                case CpTag.Class:
                    // Integer.class etc. = the .NET primitive type (same Class object as getClass() of a boxed value)
                    // a missing class (java.util.Calendar for Gson's TypeAdapters) is a distinct stub Class named like it,
                    // not Object.class (the JDK classes exist on the JVM; maps keyed by such classes must not collide with Object)
                    if (MissingClass(Cf.Utf8(e.A))) { Il.Emit(OpCodes.Ldstr, Cf.Utf8(e.A)); Il.Emit(OpCodes.Call, typeof(Rt.Refl).GetMethod(nameof(Rt.Refl.MissingClass))!); Push('A'); T.Feat("ldc missing class"); break; }
                    Il.Emit(OpCodes.Ldtoken, Boxed.TryGetValue(Cf.Utf8(e.A), out var bxt) && bxt != typeof(object) ? bxt : T.MapClass(Cf.Utf8(e.A)));
                    Il.Emit(OpCodes.Call, typeof(Type).GetMethod(nameof(Type.GetTypeFromHandle))!);
                    Push('A'); T.Feat("ldc class"); break;
                case CpTag.MethodType: case CpTag.MethodHandle: EmitConst(idx); Push('A'); T.Feat("ldc " + e.Tag); break;
                case CpTag.Dynamic:
                {
                    var cd = Cf.NameAndType(e.B).Desc; EmitConst(idx); var ct = T.MapDesc(cd);
                    if (ct.IsValueType) Il.Emit(OpCodes.Unbox_Any, ct); else if (ct != typeof(object)) Il.Emit(OpCodes.Castclass, ct);
                    Push(KindOfDesc(cd)); break;
                }
                default: throw new NotSupportedException("ldc " + e.Tag);
            }
        }

        void StackShuffle(int op)
        {
            // dup_x1, dup_x2, dup2, dup2_x1, dup2_x2, swap via temporaries (JVMS category rules: J/D count as one wide value)
            var vals = new List<SK>();
            int take = op switch
            {
                90 => 2, 95 => 2,
                91 => _st[^2].Wide ? 2 : 3,
                92 => _st[^1].Wide ? 1 : 2,
                93 => _st[^1].Wide ? 2 : 3,
                _ => _st[^1].Wide ? (_st[^2].Wide ? 2 : 3) : (_st[^3].Wide ? 3 : 4),
            };
            for (int i = 0; i < take; i++) vals.Add(_st[^(i + 1)]);   // vals[0] = top
            var tmp = new LocalBuilder[take];
            for (int i = 0; i < take; i++) { tmp[i] = Temp(vals[i].K == 'U' ? 'A' : vals[i].K); Il.Emit(OpCodes.Stloc, tmp[i]); Pop(); }
            void Put(int i) { Il.Emit(OpCodes.Ldloc, tmp[i]); _st.Add(vals[i]); }
            switch (op)
            {
                case 95: Put(0); Put(1); break;                                    // swap
                case 90: Put(0); Put(1); Put(0); break;                            // dup_x1
                case 91: if (take == 2) { Put(0); Put(1); Put(0); } else { Put(0); Put(2); Put(1); Put(0); } break;   // dup_x2
                case 92: if (take == 1) { Put(0); Put(0); } else { Put(1); Put(0); Put(1); Put(0); } break;        // dup2
                case 93: if (take == 2) { Put(0); Put(1); Put(0); } else { Put(1); Put(0); Put(2); Put(1); Put(0); } break;   // dup2_x1
                default:
                    if (take == 2) { Put(0); Put(1); Put(0); }
                    else if (take == 3 && vals[0].Wide) { Put(0); Put(2); Put(1); Put(0); }
                    else if (take == 3) { Put(1); Put(0); Put(2); Put(1); Put(0); }
                    else { Put(1); Put(0); Put(3); Put(2); Put(1); Put(0); }
                    break;
            }
            for (int i = 0; i < take; i++) Free(vals[i].K == 'U' ? 'A' : vals[i].K, tmp[i]);
            T.Feat("stack shuffle " + op);
        }

        void Arith(int op)
        {
            int kind = (op - 96) % 4; char k = "IJFD"[kind];
            int grp = (op - 96) / 4;   // 0 add 1 sub 2 mul 3 div 4 rem 5 neg; 6.. shifts/logic
            if (op <= 115)
            {
                PopN(2);
                if (grp == 3 && k is 'I' or 'J') Helper(k == 'I' ? "idiv" : "ldiv");
                else if (grp == 4 && k is 'I' or 'J') Helper(k == 'I' ? "irem" : "lrem");
                else Il.Emit(grp switch { 0 => OpCodes.Add, 1 => OpCodes.Sub, 2 => OpCodes.Mul, 3 => OpCodes.Div, _ => OpCodes.Rem });
                Push(k); return;
            }
            if (op <= 119) { Il.Emit(OpCodes.Neg); return; }
            switch (op)
            {
                case 120: case 121: case 122: case 123: case 124: case 125:
                {
                    PopN(2); bool l = (op & 1) == 1;
                    Il.Emit(OpCodes.Ldc_I4, l ? 63 : 31); Il.Emit(OpCodes.And);
                    Il.Emit(op is 120 or 121 ? OpCodes.Shl : op is 122 or 123 ? OpCodes.Shr : OpCodes.Shr_Un);
                    Push(l ? 'J' : 'I'); return;
                }
                default:
                    PopN(2); bool lg = (op & 1) == 1;
                    Il.Emit(op is 126 or 127 ? OpCodes.And : op is 128 or 129 ? OpCodes.Or : OpCodes.Xor);
                    Push(lg ? 'J' : 'I'); return;
            }
        }

        void Conv(int op)
        {
            Pop();
            switch (op)
            {
                case 133: Il.Emit(OpCodes.Conv_I8); Push('J'); break;
                case 134: Il.Emit(OpCodes.Conv_R4); Push('F'); break;
                case 135: Il.Emit(OpCodes.Conv_R8); Push('D'); break;
                case 136: Il.Emit(OpCodes.Conv_I4); Push('I'); break;
                case 137: Il.Emit(OpCodes.Conv_R4); Push('F'); break;
                case 138: Il.Emit(OpCodes.Conv_R8); Push('D'); break;
                case 139: Helper("f2i"); Push('I'); break;
                case 140: Helper("f2l"); Push('J'); break;
                case 141: Il.Emit(OpCodes.Conv_R8); Push('D'); break;
                case 142: Helper("d2i"); Push('I'); break;
                case 143: Helper("d2l"); Push('J'); break;
                case 144: Il.Emit(OpCodes.Conv_R4); Push('F'); break;
                case 145: Il.Emit(OpCodes.Conv_I1); Push('I'); break;
                case 146: Il.Emit(OpCodes.Conv_U2); Push('I'); break;
                case 147: Il.Emit(OpCodes.Conv_I2); Push('I'); break;
            }
        }

        void Invoke(int op, int pc)
        {
            var (o, n, d, _) = Cf.MemberRef(U2(pc + 1));
            var pk = ParamKinds(d);
            bool st = op == 184;
            if (st && o == "java/lang/invoke/MethodHandles" && n == "lookup") { EmitType(Ti.Tb); Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.LookupFor))!); Push('A'); return; }
            if (op == 182 && o == "java/lang/invoke/VarHandle" && java.lang.invoke.VarHandle.Mode(n) is >= 0 and var vm) { Poly(d, vm); return; }
            if (op == 182 && o == "java/lang/invoke/MethodHandle" && n is "invoke" or "invokeExact" && o == "java/lang/invoke/MethodHandle") { Poly(d, -1); return; }
            CallTarget ct;
            try { ct = T.ResolveMethod(o, n, d, st); }
            catch (Exception e) when (e is MissingMemberException or NotSupportedException)
            {
                T.Problem($"{Cf.Name}.{M}: {e.Message} (NoSuchMethodError at run time)");
                OwnerCheck(o);
                if (n == "<init>")
                {
                    PopN(pk.Count); var recv = Pop();
                    if (recv.K == 'U' && _st.Count > 0 && _st[^1].K == 'U' && _st[^1].New == recv.New) _st[^1] = new SK('A');
                    SiteError(typeof(java.lang.NoSuchMethodError), "'void " + o.Replace('/', '.') + ".<init>(" + JavaParams(d) + ")'", 0, '\0'); return;
                }
                SiteError(typeof(java.lang.NoSuchMethodError), "'" + JavaType(d[(d.IndexOf(')') + 1)..]) + " " + o.Replace('/', '.') + "." + n + "(" + JavaParams(d) + ")'",
                    pk.Count + (st ? 0 : 1), RetKind(d) is var rk2 && rk2 != 'V' ? rk2 : '\0');
                return;
            }
            PopN(pk.Count);
            if (n == "<init>")
            {
                var recv = Pop();
                if (recv.K == 'U')
                {
                    if (ct.M is MethodInfo factory) Il.Emit(OpCodes.Call, factory);   // String factories
                    else Il.Emit(OpCodes.Newobj, (ConstructorInfo)ct.M);
                    // the dup'ed placeholder of the same 'new' becomes the object (IL stack already holds it)
                    if (_st.Count > 0 && _st[^1].K == 'U' && _st[^1].New == recv.New) { _st[^1] = new SK('A'); }
                    else Il.Emit(OpCodes.Pop);
                }
                else Il.Emit(OpCodes.Call, (ConstructorInfo)ct.M);   // super(...) / this(...)
                return;
            }
            if (op == 183 && ct.M.IsAbstract)
            {
                // super.m() where only an interface declares m here (the superclass's implementation is missing in the host)
                T.Problem($"{Cf.Name}.{M}: super call of abstract {o}.{n}{d} (AbstractMethodError at run time)");
                SiteError(typeof(java.lang.AbstractMethodError), o.Replace('/', '.') + "." + n, 1, RetKind(d) is var rk3 && rk3 != 'V' ? rk3 : '\0'); return;
            }
            if (!st) Pop();
            var mi = (MethodInfo)ct.M;
            // super.equals/hashCode/toString() that ends at Object: identity semantics, never a virtual call back into the override
            if (op == 183 && mi.DeclaringType == typeof(Rt.JObj) && n is "equals" or "hashCode" or "toString") mi = typeof(Rt).GetMethod(n == "equals" ? nameof(Rt.BaseEquals) : n == "hashCode" ? nameof(Rt.BaseHash) : nameof(Rt.BaseString))!;
            if (ct.ShimStatic || mi.IsStatic) Il.Emit(OpCodes.Call, mi);
            else if (op == 183) Il.Emit(OpCodes.Call, mi);           // invokespecial: private / super.m()
            else Il.Emit(OpCodes.Callvirt, mi);
            var rk = RetKind(d);
            if (rk == 'A')
            {
                var want = T.MapMethodDesc(d).R;
                // arrays of translated types are SymbolTypes: IsAssignableFrom on them throws (method body lost)
                static bool Built(Type t) { while (t.HasElementType) t = t.GetElementType()!; return t is TypeBuilder || t is GenericTypeParameterBuilder; }
                if (want != typeof(object) && want != mi.ReturnType && !want.IsValueType && !Built(want) && !Built(mi.ReturnType) && mi.ReturnType.IsAssignableFrom(want)) Il.Emit(OpCodes.Castclass, want);
            }
            if (rk != 'V') Push(rk);
        }

        /// signature-polymorphic call: arguments travel in an object[]
        void Poly(string d, int vm)
        {
            T.Feat("signature-polymorphic call");
            var (ps, r) = T.MapMethodDesc(d);
            ArgArray(ps); Pop();
            if (vm >= 0) { var a = Il.DeclareLocal(typeof(object[])); Il.Emit(OpCodes.Stloc, a); Il.Emit(OpCodes.Ldc_I4, vm); Il.Emit(OpCodes.Ldloc, a); Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.Vh))!); }
            else Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.Mh))!);
            FromObject(d, r);
        }
        /// pops the arguments off the stack into a new object[] (left on the IL stack, not on the model stack)
        void ArgArray(Type[] ps)
        {
            var tmp = SpillArgs(ps);
            Il.Emit(OpCodes.Ldc_I4, ps.Length); Il.Emit(OpCodes.Newarr, typeof(object));
            for (int i = 0; i < ps.Length; i++) { Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i); Il.Emit(OpCodes.Ldloc, tmp[i]); BoxIfNeeded(ps[i]); Il.Emit(OpCodes.Stelem_Ref); }
        }
        /// object result -> the descriptor's return type, pushed on the model stack
        void FromObject(string d, Type r)
        {
            if (r == typeof(void)) { Il.Emit(OpCodes.Pop); return; }
            if (r.IsValueType) { EmitType(MapPrim(d[(d.IndexOf(')') + 1)..])); Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.Ret))!); Il.Emit(OpCodes.Unbox_Any, r); }
            else if (r != typeof(object)) Il.Emit(OpCodes.Castclass, r);
            Push(RetKind(d));
        }
        static Type MapPrim(string d) => Rt.Refl.ClassOfDescPublic(d, null);
        /// bootstrap argument / ldc constant as an object on the IL stack
        void EmitConst(int cpi)
        {
            var e = Cf.Cp[cpi]!;
            switch (e.Tag)
            {
                case CpTag.String: Il.Emit(OpCodes.Ldstr, Cf.Utf8(e.A)); return;
                case CpTag.Integer: Il.Emit(OpCodes.Ldc_I4, e.I); Il.Emit(OpCodes.Box, typeof(int)); return;
                case CpTag.Long: Il.Emit(OpCodes.Ldc_I8, e.L); Il.Emit(OpCodes.Box, typeof(long)); return;
                case CpTag.Float: Il.Emit(OpCodes.Ldc_R4, e.F); Il.Emit(OpCodes.Box, typeof(float)); return;
                case CpTag.Double: Il.Emit(OpCodes.Ldc_R8, e.D); Il.Emit(OpCodes.Box, typeof(double)); return;
                case CpTag.Class: { var cn = Cf.Utf8(e.A); if (MissingClass(cn)) throw new NotSupportedException("constant of missing class " + cn); EmitClass(cn); return; }
                case CpTag.MethodType: Il.Emit(OpCodes.Ldstr, Cf.Utf8(e.A)); EmitType(Ti.Tb); Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.LdcType))!); return;
                case CpTag.MethodHandle:
                {
                    var (o, n, d, _) = Cf.MemberRef(e.B);
                    if (MissingClass(o)) throw new NotSupportedException("method handle of missing class " + o);
                    Il.Emit(OpCodes.Ldc_I4, e.A); EmitClass(o); Il.Emit(OpCodes.Ldstr, n); Il.Emit(OpCodes.Ldstr, d); EmitType(Ti.Tb);
                    Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.LdcHandle))!); return;
                }
                case CpTag.Dynamic:
                {
                    var bm = Cf.Bootstraps[e.A]; var (n, d) = Cf.NameAndType(e.B);
                    var fld = Ti.Tb.DefineField("$j2n$cd" + T._switchN++, typeof(object[]), FieldAttributes.Public | FieldAttributes.Static);
                    var have = Il.DefineLabel();
                    Il.Emit(OpCodes.Ldsfld, fld); Il.Emit(OpCodes.Brtrue, have);
                    Il.Emit(OpCodes.Ldc_I4_1); Il.Emit(OpCodes.Newarr, typeof(object)); Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4_0);
                    EmitConst(bm.MethodRef); EmitType(Ti.Tb); Il.Emit(OpCodes.Ldstr, n); Il.Emit(OpCodes.Ldstr, d); EmitConsts(bm.Args);
                    Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.Condy))!);
                    Il.Emit(OpCodes.Stelem_Ref); Il.Emit(OpCodes.Stsfld, fld);
                    Il.MarkLabel(have); Il.Emit(OpCodes.Ldsfld, fld); Il.Emit(OpCodes.Ldc_I4_0); Il.Emit(OpCodes.Ldelem_Ref); T.Feat("condy"); return;
                }
            }
            throw new NotSupportedException("constant " + e.Tag);
        }
        void EmitClass(string cn) => EmitType(Boxed.TryGetValue(cn, out var bt) && bt != typeof(object) ? bt : T.MapClass(cn));
        void EmitConsts(int[] args)
        {
            Il.Emit(OpCodes.Ldc_I4, args.Length); Il.Emit(OpCodes.Newarr, typeof(object));
            for (int i = 0; i < args.Length; i++) { Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i); EmitConst(args[i]); Il.Emit(OpCodes.Stelem_Ref); }
        }
        /// any other bootstrap method: linked at the first call, the CallSite is kept in a static field
        void GenericIndy(string iname, string idesc, BootstrapMethod bm)
        {
            var (ps, r) = T.MapMethodDesc(idesc);
            var fld = Ti.Tb.DefineField("$j2n$cs" + T._switchN++, typeof(java.lang.invoke.CallSite), FieldAttributes.Public | FieldAttributes.Static);
            ArgArray(ps); var a = Il.DeclareLocal(typeof(object[])); Il.Emit(OpCodes.Stloc, a);
            var have = Il.DefineLabel();
            Il.Emit(OpCodes.Ldsfld, fld); Il.Emit(OpCodes.Brtrue, have);
            EmitConst(bm.MethodRef); EmitType(Ti.Tb); Il.Emit(OpCodes.Ldstr, iname); Il.Emit(OpCodes.Ldstr, idesc); EmitConsts(bm.Args);
            Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.Bootstrap))!); Il.Emit(OpCodes.Stsfld, fld);
            Il.MarkLabel(have); Il.Emit(OpCodes.Ldsfld, fld); Il.Emit(OpCodes.Ldloc, a); Il.Emit(OpCodes.Call, typeof(Rt.Invoke).GetMethod(nameof(Rt.Invoke.Site))!);
            FromObject(idesc, r);
        }

        // -------------------------------------------------------------- invokedynamic

        void Indy(int pc)
        {
            var e = Cf.Cp[U2(pc + 1)]!;
            var bm = Cf.Bootstraps[e.A];
            var (iname, idesc) = Cf.NameAndType(e.B);
            var mh = Cf.Cp[bm.MethodRef]!; var (bo, bn, _, _) = Cf.MemberRef(mh.B);
            switch (bo + "." + bn)
            {
                case "java/lang/invoke/LambdaMetafactory.metafactory":
                case "java/lang/invoke/LambdaMetafactory.altMetafactory":
                    T.Feat("indy LambdaMetafactory");
                    {
                        var implH = Cf.Cp[bm.Args[1]]!; var (io, inm, idsc, _) = Cf.MemberRef(implH.B);
                        try { T.ResolveMethod(io, inm, idsc, implH.A == 6); }
                        catch (Exception le) when (le is MissingMemberException or NotSupportedException)
                        {
                            T.Problem($"{Cf.Name}.{M}: lambda target {le.Message} (NoSuchMethodError at run time)");
                            OwnerCheck(io);
                            SiteError(typeof(java.lang.NoSuchMethodError), "'" + JavaType(idsc[(idsc.IndexOf(')') + 1)..]) + " " + io.Replace('/', '.') + "." + inm + "(" + JavaParams(idsc) + ")'", ParamKinds(idesc).Count, 'A');
                            return;
                        }
                    }
                    Lambda(iname, idesc, bm); return;
                case "java/lang/invoke/StringConcatFactory.makeConcatWithConstants":
                case "java/lang/invoke/StringConcatFactory.makeConcat":
                    T.Feat("indy StringConcatFactory"); Concat(idesc, bm, bn == "makeConcat"); return;
                case "java/lang/runtime/ObjectMethods.bootstrap":
                    T.Feat("indy ObjectMethods (record)"); RecordMethod(iname, idesc, bm); return;
                case "java/lang/runtime/SwitchBootstraps.typeSwitch":
                case "java/lang/runtime/SwitchBootstraps.enumSwitch":
                    T.Feat("indy SwitchBootstraps." + bn); SwitchSite(bm, bn == "enumSwitch", idesc); return;
            }
            T.Feat("indy " + bo + "." + bn); GenericIndy(iname, idesc, bm);
        }

        /// SwitchBootstraps.typeSwitch / enumSwitch: (selector, restartIndex) -> case index. The label array is built once per
        /// call site and cached in a static field of the class; Rt.TypeSwitch / Rt.EnumSwitch implement the JDK matching rules.
        void SwitchSite(BootstrapMethod bm, bool isEnum, string idesc)
        {
            if (!isEnum && ClassSwitch(bm, idesc)) return;
            PopN(2);
            var selT = T.MapMethodDesc(idesc).P[0];
            if (selT.IsValueType)
            {
                // primitive selector (record pattern components, primitive patterns): box it under the restart index
                var ri = Temp('I'); Il.Emit(OpCodes.Stloc, ri); Il.Emit(OpCodes.Box, selT); Il.Emit(OpCodes.Ldloc, ri); Free('I', ri);
            }
            var fld = Ti.Tb.DefineField("$j2n$sw" + T._switchN++, typeof(object[]), FieldAttributes.Public | FieldAttributes.Static);
            var have = Il.DefineLabel();
            Il.Emit(OpCodes.Ldsfld, fld); Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Brtrue, have); Il.Emit(OpCodes.Pop);
            Il.Emit(OpCodes.Ldc_I4, bm.Args.Length); Il.Emit(OpCodes.Newarr, typeof(object));
            for (int i = 0; i < bm.Args.Length; i++)
            {
                Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i); EmitLabel(bm.Args[i]); Il.Emit(OpCodes.Stelem_Ref);
            }
            Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Stsfld, fld);
            Il.MarkLabel(have);
            Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(isEnum ? nameof(Rt.EnumSwitch) : nameof(Rt.TypeSwitch))!);
            Push('I');
        }
        /// all labels are classes: a chain of type tests, no label array. When the tableswitch/lookupswitch on the result follows
        /// directly, every test jumps straight to its case.
        bool ClassSwitch(BootstrapMethod bm, string idesc)
        {
            if (T.MapMethodDesc(idesc).P[0].IsValueType || bm.Args.Any(a => Cf.Cp[a]!.Tag != CpTag.Class || MissingClass(Cf.ClassName(a)))) return false;
            PopN(2);
            int n = bm.Args.Length, sw = _cur + 5;
            var cases = new Dictionary<int, int>(); int def = -1;
            if (sw < C.Length && !_labels.ContainsKey(sw) && C[sw] is 170 or 171)
            {
                int p = (sw + 4) & ~3; def = sw + S4(p);
                if (C[sw] == 170) { int lo = S4(p + 4), hi = S4(p + 8); for (int i = lo; i <= hi; i++) cases[i] = sw + S4(p + 12 + 4 * (i - lo)); }
                else for (int i = 0; i < S4(p + 4); i++) cases[S4(p + 8 + 8 * i)] = sw + S4(p + 12 + 8 * i);
                _skipPc = sw;
            }
            var end = Il.DefineLabel();
            void Result(OpCode when, int k)
            {
                if (def >= 0) { int t = cases.TryGetValue(k, out var c) ? c : def; Save(t); Br(when, t); return; }
                var no = Il.DefineLabel();
                if (when != OpCodes.Br) Il.Emit(when == OpCodes.Brtrue ? OpCodes.Brfalse : OpCodes.Brtrue, no);
                Il.Emit(OpCodes.Ldc_I4, k); Il.Emit(OpCodes.Br, end); Il.MarkLabel(no);
            }
            var ri = Temp('I'); var sel = Temp('A');
            Il.Emit(OpCodes.Stloc, ri); Il.Emit(OpCodes.Stloc, sel);
            Il.Emit(OpCodes.Ldloc, sel); Result(OpCodes.Brfalse, -1);
            for (int i = 0; i < n; i++)
            {
                var cn = Cf.ClassName(bm.Args[i]); var skip = Il.DefineLabel();
                if (i > 0) { Il.Emit(OpCodes.Ldloc, ri); Il.Emit(OpCodes.Ldc_I4, i); Il.Emit(OpCodes.Bgt, skip); }
                else { Il.Emit(OpCodes.Ldloc, ri); Il.Emit(OpCodes.Brtrue, skip); }
                Il.Emit(OpCodes.Ldloc, sel);
                if (VirtualItf.Contains(cn)) { Il.Emit(OpCodes.Ldstr, cn); Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.InstOf))!); }
                else Il.Emit(OpCodes.Isinst, Boxed.TryGetValue(cn, out var bt) ? bt : T.MapClass(cn));
                Result(OpCodes.Brtrue, i);
                Il.MarkLabel(skip);
            }
            Result(OpCodes.Br, n);
            Il.MarkLabel(end);
            Free('I', ri); Free('A', sel);
            if (def < 0) Push('I');
            return true;
        }
        void EmitType(Type t) { Il.Emit(OpCodes.Ldtoken, t); Il.Emit(OpCodes.Call, typeof(Type).GetMethod(nameof(Type.GetTypeFromHandle))!); }
        /// one switch label constant: Class, String, Integer, or condy (primitiveClass, EnumDesc via ConstantBootstraps.invoke)
        void EmitLabel(int cpi)
        {
            var e = Cf.Cp[cpi]!;
            switch (e.Tag)
            {
                case CpTag.String: Il.Emit(OpCodes.Ldstr, Cf.Utf8(e.A)); return;
                case CpTag.Integer: Il.Emit(OpCodes.Ldc_I4, e.I); Il.Emit(OpCodes.Box, typeof(int)); return;
                case CpTag.Class:
                {
                    var cn = Cf.Utf8(e.A);
                    if (VirtualItf.Contains(cn)) { Il.Emit(OpCodes.Ldstr, cn); Il.Emit(OpCodes.Newobj, typeof(Rt.VLabel).GetConstructor(new[] { typeof(string) })!); return; }
                    EmitType(Boxed.TryGetValue(cn, out var bt) && bt != typeof(object) ? bt : T.MapClass(cn));
                    return;
                }
                case CpTag.Dynamic:
                {
                    var cbm = Cf.Bootstraps[e.A]; var (cname, _) = Cf.NameAndType(e.B);
                    var (bo, bn, _, _) = Cf.MemberRef(Cf.Cp[cbm.MethodRef]!.B);
                    if (bo == "java/lang/invoke/ConstantBootstraps" && bn == "primitiveClass")
                    {
                        EmitType(MapDesc(cname)); Il.Emit(OpCodes.Newobj, typeof(Rt.PrimLabel).GetConstructor(new[] { typeof(Type) })!); return;
                    }
                    if (bo == "java/lang/invoke/ConstantBootstraps" && bn == "invoke" && cbm.Args.Length == 3
                        && Cf.MemberRef(Cf.Cp[cbm.Args[0]]!.B) is { Owner: "java/lang/Enum$EnumDesc", Name: "of" })
                    {
                        // EnumDesc.of(ClassDesc.of("binary.Name"), "CONST")
                        var cd = Cf.Cp[cbm.Args[1]]!; var cdbm = Cf.Bootstraps[cd.A];
                        var bin = Cf.Utf8(Cf.Cp[cdbm.Args[1]]!.A);
                        EmitType(T.MapClass(bin.Replace('.', '/'))); Il.Emit(OpCodes.Ldstr, Cf.Utf8(Cf.Cp[cbm.Args[2]]!.A));
                        Il.Emit(OpCodes.Newobj, typeof(Rt.EnumLabel).GetConstructor(new[] { typeof(Type), typeof(string) })!); return;
                    }
                    throw new NotSupportedException($"switch label condy {bo}.{bn}");
                }
            }
            throw new NotSupportedException("switch label " + e.Tag);
        }
        Type MapDesc(string d) => T.MapDesc(d);

        /// pops the indy arguments into temporaries (bottom first in the returned array)
        LocalBuilder[] SpillArgs(Type[] ps)
        {
            var tmp = new LocalBuilder[ps.Length];
            for (int i = ps.Length - 1; i >= 0; i--) { tmp[i] = Il.DeclareLocal(ps[i]); Il.Emit(OpCodes.Stloc, tmp[i]); Pop(); }
            return tmp;
        }

        void BoxIfNeeded(Type t) { if (t.IsValueType) Il.Emit(OpCodes.Box, t); }

        void Concat(string idesc, BootstrapMethod bm, bool noRecipe)
        {
            var (ps, _) = T.MapMethodDesc(idesc);
            if (FastConcat(ps, bm, noRecipe)) return;
            var tmp = SpillArgs(ps);
            if (!noRecipe) Il.Emit(OpCodes.Ldstr, Cf.Utf8(Cf.Cp[bm.Args[0]]!.A));
            Il.Emit(OpCodes.Ldc_I4, ps.Length); Il.Emit(OpCodes.Newarr, typeof(object));
            for (int i = 0; i < ps.Length; i++)
            {
                Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i); Il.Emit(OpCodes.Ldloc, tmp[i]);
                // Java char/boolean/byte/short keep their own string form (char 'x', boolean "true")
                BoxIfNeeded(ps[i]); Il.Emit(OpCodes.Stelem_Ref);
            }
            if (noRecipe) { Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.ConcatAll))!); Push('A'); return; }
            int nc = bm.Args.Length - 1;
            Il.Emit(OpCodes.Ldc_I4, nc); Il.Emit(OpCodes.Newarr, typeof(object));
            for (int i = 0; i < nc; i++)
            {
                Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i);
                var ce = Cf.Cp[bm.Args[i + 1]]!;
                switch (ce.Tag)
                {
                    case CpTag.String: Il.Emit(OpCodes.Ldstr, Cf.Utf8(ce.A)); break;
                    case CpTag.Integer: Il.Emit(OpCodes.Ldc_I4, ce.I); Il.Emit(OpCodes.Box, typeof(int)); break;
                    case CpTag.Long: Il.Emit(OpCodes.Ldc_I8, ce.L); Il.Emit(OpCodes.Box, typeof(long)); break;
                    default: throw new NotSupportedException("concat constant " + ce.Tag);
                }
                Il.Emit(OpCodes.Stelem_Ref);
            }
            Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.Concat))!);
            Push('A');
        }

        bool FastConcat(Type[] ps, BootstrapMethod bm, bool noRecipe)
        {
            // pieces: argument index or constant text
            var parts = new List<(int Arg, string? Text)>(); var text = new System.Text.StringBuilder(); int ai = 0, ci = 1;
            void Flush() { if (text.Length > 0) { parts.Add((-1, text.ToString())); text.Clear(); } }
            if (noRecipe) for (int i = 0; i < ps.Length; i++) parts.Add((i, null));
            else
                foreach (var ch in Cf.Utf8(Cf.Cp[bm.Args[0]]!.A))
                {
                    if (ch == '\u0001') { Flush(); parts.Add((ai++, null)); }
                    else if (ch != '\u0002') text.Append(ch);
                    else
                    {
                        var ce = Cf.Cp[bm.Args[ci++]]!;
                        if (ce.Tag == CpTag.String) text.Append(Cf.Utf8(ce.A)); else if (ce.Tag == CpTag.Integer) text.Append(ce.I); else if (ce.Tag == CpTag.Long) text.Append(ce.L); else return false;
                    }
                }
            Flush();
            if (parts.Any(p => p.Arg >= ps.Length)) return false;
            var tmp = SpillArgs(ps);
            for (int i = 0; i < ps.Length; i++)
                if (!ps[i].IsValueType && ps[i] != typeof(string))
                {
                    var str = Il.DeclareLocal(typeof(string));
                    Il.Emit(OpCodes.Ldloc, tmp[i]); Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.Str), new[] { typeof(object) })!); Il.Emit(OpCodes.Stloc, str); tmp[i] = str;
                }
            var cb = typeof(Rt.ConcatBuf);
            if (parts.Count == 2 && parts.All(p => p.Text is not null || !ps[p.Arg].IsValueType))
            {
                foreach (var (a, t) in parts)
                    if (t is not null) Il.Emit(OpCodes.Ldstr, t);
                    else { var have = Il.DefineLabel(); Il.Emit(OpCodes.Ldloc, tmp[a]); Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Brtrue, have); Il.Emit(OpCodes.Pop); Il.Emit(OpCodes.Ldstr, "null"); Il.MarkLabel(have); }
                Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.Concat2))!); Push('A'); return true;
            }
            Il.Emit(OpCodes.Call, cb.GetMethod("Begin")!);
            foreach (var (a, t) in parts)
            {
                if (t is not null) { if (t.Length == 1) { Il.Emit(OpCodes.Ldc_I4, (int)t[0]); Il.Emit(OpCodes.Callvirt, cb.GetMethod("C")!); } else { Il.Emit(OpCodes.Ldstr, t); Il.Emit(OpCodes.Callvirt, cb.GetMethod("S")!); } continue; }
                Il.Emit(OpCodes.Ldloc, tmp[a]);
                var pt = tmp[a].LocalType;
                Il.Emit(OpCodes.Callvirt, cb.GetMethod(pt == typeof(string) ? "S" : pt == typeof(char) ? "C" : pt == typeof(bool) ? "Z" : pt == typeof(long) ? "J" : pt == typeof(double) ? "D" : pt == typeof(float) ? "F" : "I")!);
            }
            Il.Emit(OpCodes.Callvirt, cb.GetMethod("End")!); Push('A');
            return true;
        }

        void RecordMethod(string iname, string idesc, BootstrapMethod bm)
        {
            var recType = Ti.Tb;
            var names = Cf.Utf8(Cf.Cp[bm.Args[1]]!.A);
            var getters = bm.Args.Skip(2).Select(a => Cf.MemberRef(Cf.Cp[a]!.B)).Select(r => T.ResolveField(r.Owner, r.Name, false)).ToList();
            string simple = Cf.InnerClasses.FirstOrDefault(ic => Cf.ClassName(ic.Inner) == Cf.Name && ic.Name != 0) is { } ice ? Cf.Utf8(ice.Name) : Cf.Name[(Cf.Name.LastIndexOfAny(new[] { '/', '$' }) + 1)..];
            void Vals(LocalBuilder recv, bool castOther)
            {
                Il.Emit(OpCodes.Ldc_I4, getters.Count); Il.Emit(OpCodes.Newarr, typeof(object));
                for (int i = 0; i < getters.Count; i++)
                {
                    Il.Emit(OpCodes.Dup); Il.Emit(OpCodes.Ldc_I4, i); Il.Emit(OpCodes.Ldloc, recv);
                    if (castOther) Il.Emit(OpCodes.Castclass, recType);
                    Il.Emit(OpCodes.Ldfld, getters[i]); BoxIfNeeded(getters[i].FieldType); Il.Emit(OpCodes.Stelem_Ref);
                }
            }
            switch (iname)
            {
                case "toString":
                {
                    Pop(); var r = Il.DeclareLocal(typeof(object)); Il.Emit(OpCodes.Stloc, r);
                    Il.Emit(OpCodes.Ldstr, simple); Il.Emit(OpCodes.Ldstr, names); Vals(r, false);
                    Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.RecordToString))!); Push('A'); return;
                }
                case "hashCode":
                {
                    Pop(); var r = Il.DeclareLocal(typeof(object)); Il.Emit(OpCodes.Stloc, r);
                    Il.Emit(OpCodes.Ldc_I4_0);
                    foreach (var g in getters)
                    {
                        Il.Emit(OpCodes.Ldc_I4, 31); Il.Emit(OpCodes.Mul); Il.Emit(OpCodes.Ldloc, r); Il.Emit(OpCodes.Ldfld, g);
                        var ft = g.FieldType;
                        Il.Emit(OpCodes.Call, !ft.IsValueType ? typeof(Rt).GetMethod(nameof(Rt.Hash))! : typeof(Rt).GetMethod(nameof(Rt.H), new[] { ft == typeof(bool) || ft == typeof(long) || ft == typeof(double) || ft == typeof(float) ? ft : typeof(int) })!);
                        Il.Emit(OpCodes.Add);
                    }
                    Push('I'); return;
                }
                case "equals":
                {
                    PopN(2);
                    var other = Il.DeclareLocal(typeof(object)); var r = Il.DeclareLocal(typeof(object));
                    Il.Emit(OpCodes.Stloc, other); Il.Emit(OpCodes.Stloc, r);
                    var lf = Il.DefineLabel(); var end = Il.DefineLabel();
                    Il.Emit(OpCodes.Ldloc, other); Il.Emit(OpCodes.Isinst, recType); Il.Emit(OpCodes.Brfalse, lf);
                    var eq = typeof(Rt).GetMethod(nameof(Rt.Eq))!;   // Objects.equals
                    foreach (var g in getters)
                    {
                        if (g.FieldType.IsValueType)
                        {
                            Il.Emit(OpCodes.Ldloc, r); Il.Emit(OpCodes.Ldfld, g); Il.Emit(OpCodes.Ldloc, other); Il.Emit(OpCodes.Castclass, recType); Il.Emit(OpCodes.Ldfld, g);
                            if (g.FieldType == typeof(double) || g.FieldType == typeof(float)) { Il.Emit(OpCodes.Call, typeof(Rt).GetMethod(nameof(Rt.Same), new[] { g.FieldType, g.FieldType })!); Il.Emit(OpCodes.Brfalse, lf); }
                            else Il.Emit(OpCodes.Bne_Un, lf);
                            continue;
                        }
                        Il.Emit(OpCodes.Ldloc, r); Il.Emit(OpCodes.Ldfld, g); BoxIfNeeded(g.FieldType);
                        Il.Emit(OpCodes.Ldloc, other); Il.Emit(OpCodes.Castclass, recType); Il.Emit(OpCodes.Ldfld, g); BoxIfNeeded(g.FieldType);
                        Il.Emit(OpCodes.Call, eq); Il.Emit(OpCodes.Brfalse, lf);
                    }
                    Il.Emit(OpCodes.Ldc_I4_1); Il.Emit(OpCodes.Br, end);
                    Il.MarkLabel(lf); Il.Emit(OpCodes.Ldc_I4_0); Il.MarkLabel(end);
                    Push('I'); return;
                }
            }
            throw new NotSupportedException("ObjectMethods " + iname);
        }

        /// LambdaMetafactory: closure class implementing the functional interface; captured indy args -> fields
        void Lambda(string iname, string idesc, BootstrapMethod bm)
        {
            var (capTypes, itf) = T.MapMethodDesc(idesc);
            var samDesc = Cf.Utf8(Cf.Cp[bm.Args[0]]!.A);
            var implH = Cf.Cp[bm.Args[1]]!;
            int refKind = implH.A;
            var (io, inm, idsc, _) = Cf.MemberRef(implH.B);
            var (samPs, samR) = T.MapMethodDesc(samDesc);

            var tb = T._mod.DefineType($"{Cf.Name.Replace('/', '.')}$$Lambda${T._lambdaN++}", TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class, typeof(object), itf.IsInterface ? new[] { itf } : Type.EmptyTypes);   // missing functional interface -> plain closure
            // altMetafactory: flags (1 serializable, 2 marker interfaces, 4 bridges)
            var bridges = new List<string>();
            if (bm.Args.Length > 3)
            {
                int ai = 3, flags = Cf.Cp[bm.Args[ai++]]!.I;
                if ((flags & 1) != 0) tb.AddInterfaceImplementation(typeof(java.io.Serializable));
                if ((flags & 2) != 0) for (int k = Cf.Cp[bm.Args[ai++]]!.I; k > 0; k--) if (T.MapClass(Cf.ClassName(bm.Args[ai++])) is { IsInterface: true } mk && mk != itf && mk != typeof(java.io.Serializable)) tb.AddInterfaceImplementation(mk);
                if ((flags & 4) != 0) for (int k = Cf.Cp[bm.Args[ai++]]!.I; k > 0; k--) bridges.Add(Cf.Utf8(Cf.Cp[bm.Args[ai++]]!.A));
            }
            var fields = capTypes.Select((t, i) => tb.DefineField("cap" + i, t, FieldAttributes.Assembly | FieldAttributes.InitOnly)).ToArray();
            var ctor = tb.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, capTypes);
            var cil = ctor.GetILGenerator();
            cil.Emit(OpCodes.Ldarg_0); cil.Emit(OpCodes.Call, typeof(object).GetConstructor(Type.EmptyTypes)!);
            for (int i = 0; i < fields.Length; i++) { cil.Emit(OpCodes.Ldarg_0); cil.Emit(OpCodes.Ldarg, i + 1); cil.Emit(OpCodes.Stfld, fields[i]); }
            cil.Emit(OpCodes.Ret);

            // the SAM's actual .NET name (descriptor-suffixed in translated / library interfaces)
            var samName = iname;
            var itfJava = idesc[(idesc.IndexOf(')') + 2)..^1];
            if (itf is TypeBuilder || Libs.IsLibType(itf)) { try { samName = T.ResolveMethod(itfJava, iname, samDesc, false).M.Name; } catch (Exception) { samName = itf is TypeBuilder ? T.NetName(iname, samDesc) : iname; } }
            var sam = tb.DefineMethod(samName, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Final, samR, samPs);
            var il = sam.GetILGenerator();
            // sources: captured fields then SAM parameters
            var srcTypes = capTypes.Concat(samPs).ToList();
            void LoadSrc(int i) { if (i < fields.Length) { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, fields[i]); } else il.Emit(OpCodes.Ldarg, i - fields.Length + 1); }
            bool isStatic = refKind == 6, isNew = refKind == 8;
            var ct = T.ResolveMethod(io, inm, idsc, isStatic);
            var (implPs, implR) = T.MapMethodDesc(idsc);
            var targets = new List<Type>();
            if (!isStatic && !isNew) targets.Add(ct.ShimStatic ? ((MethodInfo)ct.M).GetParameters()[0].ParameterType : T.MapClass(io));
            targets.AddRange(implPs);
            if (targets.Count != srcTypes.Count) throw new NotSupportedException($"lambda arity {io}.{inm}{idsc} vs {samDesc} + {capTypes.Length} captured");
            for (int i = 0; i < targets.Count; i++) { LoadSrc(i); Adapt(il, srcTypes[i], targets[i]); }
            if (isNew) il.Emit(OpCodes.Newobj, (ConstructorInfo)ct.M);
            else
            {
                var mi = (MethodInfo)ct.M;
                il.Emit(ct.ShimStatic || mi.IsStatic || refKind == 7 || !mi.IsVirtual ? OpCodes.Call : OpCodes.Callvirt, mi);
            }
            var produced = isNew ? T.MapClass(io) : implR;
            if (samR == typeof(void)) { if (produced != typeof(void)) il.Emit(OpCodes.Pop); }
            else Adapt(il, produced, samR);
            il.Emit(OpCodes.Ret);
            foreach (var bd in bridges)
            {
                var (bps, br) = T.MapMethodDesc(bd);
                if (br == samR && bps.SequenceEqual(samPs) || bps.Length != samPs.Length) continue;
                var bmb = tb.DefineMethod(T.InheritedItfName(itfJava, iname, bd) ?? iname, MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot, br, bps);
                var bil = bmb.GetILGenerator(); bil.Emit(OpCodes.Ldarg_0);
                for (int i = 0; i < bps.Length; i++) { bil.Emit(OpCodes.Ldarg, i + 1); Adapt(bil, bps[i], samPs[i]); }
                bil.Emit(OpCodes.Call, sam); if (br != typeof(void)) Adapt(bil, samR, br); bil.Emit(OpCodes.Ret);
            }
            foreach (var (on, ops) in T.AbstractObjectMethods(itfJava)) if (on != samName) ObjectMethod(tb, on, ops);
            T._closures.Add(tb);

            // call site: captured args are on the stack -> new closure
            PopN(capTypes.Length);
            Il.Emit(OpCodes.Newobj, ctor);
            Push('A');
        }

        /// value conversion between lambda signature types (boxing / unboxing / casts), JLS 5.3 subset
        static void Adapt(ILGenerator il, Type from, Type to)
        {
            if (from == to || to == typeof(void)) return;
            if (to.IsValueType && !from.IsValueType) { il.Emit(OpCodes.Unbox_Any, to); return; }
            if (!to.IsValueType && from.IsValueType)
            {
                // JVM boxing goes through valueOf (Integer/Long/Short/Byte/Character caches, Boolean.TRUE/FALSE)
                var bm = typeof(Rt).GetMethod(nameof(Rt.Box), new[] { from });
                if (bm is not null) il.Emit(OpCodes.Call, bm); else il.Emit(OpCodes.Box, from);
                return;
            }
            if (to.IsValueType && from.IsValueType)
            {
                il.Emit(to == typeof(long) ? OpCodes.Conv_I8 : to == typeof(float) ? OpCodes.Conv_R4 : to == typeof(double) ? OpCodes.Conv_R8 : OpCodes.Conv_I4);
                return;
            }
            static bool Built2(Type t) { while (t.HasElementType) t = t.GetElementType()!; return t is TypeBuilder || t is GenericTypeParameterBuilder; }   // 
            if (to != typeof(object) && !(!Built2(to) && !Built2(from) && to.IsAssignableFrom(from))) il.Emit(OpCodes.Castclass, to);
        }
    }
}
