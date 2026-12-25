// minimal Java .class reader (JVMS 25 ch.4). Own code, no third-party library.
// Reads: constant pool (all tags up to Java 25), access flags, this/super/interfaces, fields, methods, and the attributes the
// translator needs: Code (+ exception table), BootstrapMethods, InnerClasses, Record, NestHost, NestMembers, PermittedSubclasses,
// Signature, ConstantValue, SourceFile. Unknown attributes are kept as raw bytes.
using System.Buffers.Binary;
using System.Text;

namespace J2Net;

public enum CpTag : byte
{
    Utf8 = 1, Integer = 3, Float = 4, Long = 5, Double = 6, Class = 7, String = 8, Fieldref = 9, Methodref = 10,
    InterfaceMethodref = 11, NameAndType = 12, MethodHandle = 15, MethodType = 16, Dynamic = 17, InvokeDynamic = 18,
    Module = 19, Package = 20,
}

/// One constant pool entry (union-style; fields used depend on Tag)
public sealed class CpEntry
{
    public CpTag Tag;
    public string? Utf8;
    public int I; public long L; public float F; public double D;
    public int A, B;   // index pairs: Class(name)=A, String=A, *ref(class=A, nat=B), NameAndType(name=A, desc=B), MethodHandle(kind=A, ref=B),
                       // MethodType(desc=A), (Invoke)Dynamic(bsm=A, nat=B)
}

public sealed class ExceptionEntry { public int StartPc, EndPc, HandlerPc, CatchType; }

public sealed class CodeAttr
{
    public int MaxStack, MaxLocals;
    public byte[] Code = Array.Empty<byte>();
    public List<ExceptionEntry> Exceptions = new();
}

public sealed class MemberInfo
{
    public int Access;
    public string Name = "", Desc = "";
    public CodeAttr? Code;
    public string? Signature;
    public object? ConstantValue;
    public byte[]? Annotations, AnnotationDefault;   // resolved form, see ClassFile.ResolveAnnotations
    public bool IsStatic => (Access & 0x0008) != 0;
    public bool IsPrivate => (Access & 0x0002) != 0;
    public bool IsAbstract => (Access & 0x0400) != 0;
    public bool IsNative => (Access & 0x0100) != 0;
    public bool IsFinal => (Access & 0x0010) != 0;
    public bool IsPublic => (Access & 0x0001) != 0;
    public bool IsProtected => (Access & 0x0004) != 0;
    public bool IsSynthetic => (Access & 0x1000) != 0;
    public bool IsBridge => (Access & 0x0040) != 0;
    public override string ToString() => Name + Desc;
}

public sealed class BootstrapMethod { public int MethodRef; public int[] Args = Array.Empty<int>(); }
public sealed class InnerClassEntry { public int Inner, Outer, Name, Access; }
public sealed class RecordComponent { public string Name = "", Desc = ""; public string? Signature; }

public sealed class ClassFile
{
    public int Minor, Major, Access;
    public CpEntry?[] Cp = Array.Empty<CpEntry?>();
    public string Name = "", SuperName = "";   // internal names (a/b/C); SuperName "" for java/lang/Object
    public List<string> Interfaces = new();
    public List<MemberInfo> Fields = new(), Methods = new();
    public List<BootstrapMethod> Bootstraps = new();
    public List<InnerClassEntry> InnerClasses = new();
    public List<RecordComponent>? Record;
    public string? NestHost, SourceFile, Signature;
    public byte[]? Annotations;
    public List<string> NestMembers = new(), PermittedSubclasses = new();
    public Dictionary<string, byte[]> OtherAttributes = new();

    public bool IsInterface => (Access & 0x0200) != 0;
    public bool IsAbstract => (Access & 0x0400) != 0;
    public bool IsEnum => (Access & 0x4000) != 0;
    public bool IsRecord => Record is not null;
    public bool IsSealed => PermittedSubclasses.Count > 0;

    // ------------------------------------------------------------------ constant pool helpers
    public string Utf8(int i) => Cp[i]?.Utf8 ?? throw new FormatException($"cp#{i} not Utf8");
    public string ClassName(int i) => Utf8(Cp[i]!.A);
    public (string Name, string Desc) NameAndType(int i) => (Utf8(Cp[i]!.A), Utf8(Cp[i]!.B));
    /// Field/Method/InterfaceMethod ref: (owner, name, desc, isInterface)
    public (string Owner, string Name, string Desc, bool Itf) MemberRef(int i)
    {
        var e = Cp[i]!; var (n, d) = NameAndType(e.B);
        return (ClassName(e.A), n, d, e.Tag == CpTag.InterfaceMethodref);
    }

    // ------------------------------------------------------------------ parsing
    public static ClassFile Parse(byte[] b)
    {
        var r = new Reader(b);
        if (r.U4() != 0xCAFEBABE) throw new FormatException("not a class file");
        var cf = new ClassFile { Minor = r.U2(), Major = r.U2() };
        if (cf.Major > 71) throw new FormatException($"class file version {cf.Major} > 71 (Java 27)");
        // preview features of 26 and 27 may mean anything; the final format of both is that of 25
        if (cf.Major > 69 && cf.Minor == 65535) throw new FormatException($"class file version {cf.Major}.65535 uses preview features of Java {cf.Major - 44}");
        int n = r.U2();
        cf.Cp = new CpEntry?[n];
        for (int i = 1; i < n; i++)
        {
            var e = new CpEntry { Tag = (CpTag)r.U1() };
            switch (e.Tag)
            {
                case CpTag.Utf8: e.Utf8 = ModifiedUtf8(r.Bytes(r.U2())); break;
                case CpTag.Integer: e.I = (int)r.U4(); break;
                case CpTag.Float: e.F = BitConverter.Int32BitsToSingle((int)r.U4()); break;
                case CpTag.Long: e.L = (long)r.U8(); break;
                case CpTag.Double: e.D = BitConverter.Int64BitsToDouble((long)r.U8()); break;
                case CpTag.Class: case CpTag.String: case CpTag.MethodType: case CpTag.Module: case CpTag.Package: e.A = r.U2(); break;
                case CpTag.Fieldref: case CpTag.Methodref: case CpTag.InterfaceMethodref: case CpTag.NameAndType:
                case CpTag.Dynamic: case CpTag.InvokeDynamic: e.A = r.U2(); e.B = r.U2(); break;
                case CpTag.MethodHandle: e.A = r.U1(); e.B = r.U2(); break;
                default: throw new FormatException($"cp tag {(int)e.Tag} at #{i}");
            }
            cf.Cp[i] = e;
            if (e.Tag is CpTag.Long or CpTag.Double) i++;   // 8-byte constants take two slots
        }
        cf.Access = r.U2();
        cf.Name = cf.ClassName(r.U2());
        int sup = r.U2(); cf.SuperName = sup == 0 ? "" : cf.ClassName(sup);
        int ni = r.U2(); for (int i = 0; i < ni; i++) cf.Interfaces.Add(cf.ClassName(r.U2()));
        int nf = r.U2(); for (int i = 0; i < nf; i++) cf.Fields.Add(cf.ReadMember(r));
        int nm = r.U2(); for (int i = 0; i < nm; i++) cf.Methods.Add(cf.ReadMember(r));
        int na = r.U2();
        for (int i = 0; i < na; i++)
        {
            var name = cf.Utf8(r.U2()); int len = (int)r.U4(); var a = new Reader(r.Bytes(len));
            switch (name)
            {
                case "BootstrapMethods":
                    for (int k = a.U2(); k > 0; k--) { var bm = new BootstrapMethod { MethodRef = a.U2() }; bm.Args = new int[a.U2()]; for (int j = 0; j < bm.Args.Length; j++) bm.Args[j] = a.U2(); cf.Bootstraps.Add(bm); }
                    break;
                case "InnerClasses":
                    for (int k = a.U2(); k > 0; k--) cf.InnerClasses.Add(new InnerClassEntry { Inner = a.U2(), Outer = a.U2(), Name = a.U2(), Access = a.U2() });
                    break;
                case "Record":
                    cf.Record = new();
                    for (int k = a.U2(); k > 0; k--)
                    {
                        var rc = new RecordComponent { Name = cf.Utf8(a.U2()), Desc = cf.Utf8(a.U2()) };
                        for (int m = a.U2(); m > 0; m--) { var an = cf.Utf8(a.U2()); int al = (int)a.U4(); if (an == "Signature" && al == 2) rc.Signature = cf.Utf8(a.U2()); else a.Skip(al); }   // Signature kept (generic record components), annotations skipped
                        cf.Record.Add(rc);
                    }
                    break;
                case "NestHost": cf.NestHost = cf.ClassName(a.U2()); break;
                case "NestMembers": for (int k = a.U2(); k > 0; k--) cf.NestMembers.Add(cf.ClassName(a.U2())); break;
                case "PermittedSubclasses": for (int k = a.U2(); k > 0; k--) cf.PermittedSubclasses.Add(cf.ClassName(a.U2())); break;
                case "SourceFile": cf.SourceFile = cf.Utf8(a.U2()); break;
                case "Signature": cf.Signature = cf.Utf8(a.U2()); break;
                case "RuntimeVisibleAnnotations": cf.Annotations = cf.ResolveAnnotations(a); break;
                default: cf.OtherAttributes[name] = a.Rest(); break;
            }
        }
        return cf;
    }

    MemberInfo ReadMember(Reader r)
    {
        var m = new MemberInfo { Access = r.U2(), Name = Utf8(r.U2()), Desc = Utf8(r.U2()) };
        for (int k = r.U2(); k > 0; k--)
        {
            var name = Utf8(r.U2()); int len = (int)r.U4(); var a = new Reader(r.Bytes(len));
            switch (name)
            {
                case "Code":
                    var c = new CodeAttr { MaxStack = a.U2(), MaxLocals = a.U2() };
                    c.Code = a.Bytes((int)a.U4());
                    for (int e = a.U2(); e > 0; e--) c.Exceptions.Add(new ExceptionEntry { StartPc = a.U2(), EndPc = a.U2(), HandlerPc = a.U2(), CatchType = a.U2() });
                    m.Code = c;   // nested Code attributes (LineNumberTable, StackMapTable...) ignored
                    break;
                case "Signature": m.Signature = Utf8(a.U2()); break;
                case "RuntimeVisibleAnnotations": m.Annotations = ResolveAnnotations(a); break;
                case "AnnotationDefault": { var dm = new MemoryStream(); using (var dw = new BinaryWriter(dm)) ElementValue(a, dw); m.AnnotationDefault = dm.ToArray(); break; }
                case "ConstantValue":
                    var cv = Cp[a.U2()]!;
                    m.ConstantValue = cv.Tag switch { CpTag.Integer => cv.I, CpTag.Long => cv.L, CpTag.Float => cv.F, CpTag.Double => cv.D, CpTag.String => Utf8(cv.A), _ => null };
                    break;
            }
        }
        return m;
    }

    /// JVMS 4.7.16 annotations with the constant pool indices replaced by their values (decoded by Rt.Annotations)
    byte[] ResolveAnnotations(Reader a)
    {
        var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
        int n = a.U2(); w.Write(n); for (; n > 0; n--) Annotation(a, w);
        w.Flush(); return ms.ToArray();
    }
    void Annotation(Reader a, BinaryWriter w)
    {
        w.Write(Utf8(a.U2())[1..^1]); int n = a.U2(); w.Write(n);
        for (; n > 0; n--) { w.Write(Utf8(a.U2())); ElementValue(a, w); }
    }
    void ElementValue(Reader a, BinaryWriter w)
    {
        char t = (char)a.U1(); w.Write(t);
        switch (t)
        {
            case 'J': w.Write(Cp[a.U2()]!.L); break; case 'F': w.Write(Cp[a.U2()]!.F); break; case 'D': w.Write(Cp[a.U2()]!.D); break; case 's': case 'c': w.Write(Utf8(a.U2())); break;
            case 'e': w.Write(Utf8(a.U2())[1..^1]); w.Write(Utf8(a.U2())); break;
            case '@': Annotation(a, w); break;
            case '[': { int n = a.U2(); w.Write(n); for (; n > 0; n--) ElementValue(a, w); break; }
            default: w.Write(Cp[a.U2()]!.I); break;
        }
    }

    /// JVMS 4.4.7 modified UTF-8 (0xC0 0x80 = NUL, surrogate pairs as two 3-byte sequences)
    static string ModifiedUtf8(byte[] b)
    {
        var sb = new StringBuilder(b.Length);
        for (int i = 0; i < b.Length;)
        {
            int c = b[i];
            if (c < 0x80) { sb.Append((char)c); i++; }
            else if ((c & 0xE0) == 0xC0) { sb.Append((char)(((c & 0x1F) << 6) | (b[i + 1] & 0x3F))); i += 2; }
            else { sb.Append((char)(((c & 0x0F) << 12) | ((b[i + 1] & 0x3F) << 6) | (b[i + 2] & 0x3F))); i += 3; }
        }
        return sb.ToString();
    }

    sealed class Reader(byte[] b)
    {
        int _p;
        public int U1() => b[_p++];
        public int U2() { int v = BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(_p)); _p += 2; return v; }
        public uint U4() { var v = BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(_p)); _p += 4; return v; }
        public ulong U8() { var v = BinaryPrimitives.ReadUInt64BigEndian(b.AsSpan(_p)); _p += 8; return v; }
        public byte[] Bytes(int n) { var v = b.AsSpan(_p, n).ToArray(); _p += n; return v; }
        public void Skip(int n) => _p += n;
        public byte[] Rest() => Bytes(b.Length - _p);
    }

    /// Human-readable dump (j2net dump command)
    public string Dump()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"class {Name} v{Major}.{Minor} access 0x{Access:X4} extends {(SuperName == "" ? "-" : SuperName)}" + (Interfaces.Count > 0 ? " implements " + string.Join(",", Interfaces) : ""));
        if (Record is not null) sb.AppendLine("  Record: " + string.Join(", ", Record.Select(c => c.Name + ":" + c.Desc)));
        if (NestHost is not null) sb.AppendLine("  NestHost: " + NestHost);
        if (NestMembers.Count > 0) sb.AppendLine("  NestMembers: " + string.Join(", ", NestMembers));
        if (PermittedSubclasses.Count > 0) sb.AppendLine("  PermittedSubclasses: " + string.Join(", ", PermittedSubclasses));
        foreach (var ic in InnerClasses) sb.AppendLine($"  InnerClass {ClassName(ic.Inner)} outer {(ic.Outer == 0 ? "-" : ClassName(ic.Outer))} name {(ic.Name == 0 ? "-" : Utf8(ic.Name))} 0x{ic.Access:X4}");
        foreach (var f in Fields) sb.AppendLine($"  field 0x{f.Access:X4} {f.Name} {f.Desc}");
        foreach (var m in Methods) sb.AppendLine($"  method 0x{m.Access:X4} {m.Name}{m.Desc}" + (m.Code is { } c ? $" code {c.Code.Length} B, stack {c.MaxStack}, locals {c.MaxLocals}, handlers {c.Exceptions.Count}" : ""));
        for (int i = 0; i < Bootstraps.Count; i++)
        {
            var bm = Bootstraps[i]; var mh = Cp[bm.MethodRef]!; var (o, n, _, _) = MemberRef(mh.B);
            sb.AppendLine($"  bsm#{i} {o}.{n} args [{string.Join(", ", bm.Args.Select(DescribeConst))}]");
        }
        return sb.ToString();
    }

    public string DescribeConst(int i)
    {
        var e = Cp[i]!;
        return e.Tag switch
        {
            CpTag.String => "\"" + Utf8(e.A).Replace("\u0001", "\\1").Replace("\u0002", "\\2") + "\"",
            CpTag.Integer => e.I.ToString(), CpTag.Long => e.L + "L", CpTag.Float => e.F + "f", CpTag.Double => e.D + "d",
            CpTag.Class => "class " + Utf8(e.A),
            CpTag.MethodType => "mt " + Utf8(e.A),
            CpTag.MethodHandle => $"mh{e.A} {MemberRef(e.B).Owner}.{MemberRef(e.B).Name}{MemberRef(e.B).Desc}",
            _ => e.Tag.ToString(),
        };
    }
}
