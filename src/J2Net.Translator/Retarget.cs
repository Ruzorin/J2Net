// Retargets a translated image so that ordinary .NET projects can reference it at compile time.
//
// Reflection.Emit (PersistedAssemblyBuilder) writes references to the runtime's implementation assemblies, above all
// System.Private.CoreLib. Compilers only see reference assemblies (System.Runtime, System.Collections, ...), so a
// project that references the image directly fails with CS0012 ("type 'Object' is defined in an assembly that is not
// referenced: System.Private.CoreLib"). This rewriter copies the image table by table, row for row (so every token in
// the IL stays valid), and points each type reference that resolves to a System.Private.* assembly at the reference
// assembly that publicly defines the type, taken from a reference-assembly directory such as
// <dotnet>/packs/Microsoft.NETCore.App.Ref/<ver>/ref/net10.0. At run time those reference names resolve to the
// framework's facades, which forward to the same types, so behaviour does not change.
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace J2Net
{
    public static class Retarget
    {
        /// the reference-assembly directory of the newest installed Microsoft.NETCore.App.Ref pack for this runtime's major version
        public static string? DefaultRefDir()
        {
            var root = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(typeof(object).Assembly.Location)));  // <dotnet>/shared
            if (root is null) return null;
            var packs = Path.Combine(Path.GetDirectoryName(root)!, "packs", "Microsoft.NETCore.App.Ref");
            if (!Directory.Exists(packs)) return null;
            string tfm = "net" + Environment.Version.Major + ".0";
            return Directory.GetDirectories(packs).OrderByDescending(d => d, StringComparer.Ordinal)
                .Select(d => Path.Combine(d, "ref", tfm)).FirstOrDefault(Directory.Exists);
        }

        /// "Namespace.Name" -> defining reference assembly, for every public top-level type in the directory
        static Dictionary<string, AssemblyName> IndexReferences(string refDir)
        {
            var map = new Dictionary<string, AssemblyName>(StringComparer.Ordinal);
            foreach (var file in Directory.GetFiles(refDir, "*.dll").OrderBy(f => Path.GetFileName(f) == "System.Runtime.dll" ? 0 : 1).ThenBy(f => f, StringComparer.Ordinal))
            {
                using var pe = new PEReader(File.OpenRead(file));
                if (!pe.HasMetadata) continue;
                var md = pe.GetMetadataReader();
                if (!md.IsAssembly) continue;
                var an = md.GetAssemblyDefinition().GetAssemblyName();
                foreach (var h in md.TypeDefinitions)
                {
                    var td = md.GetTypeDefinition(h);
                    if ((td.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public) continue;
                    var full = Full(md.GetString(td.Namespace), md.GetString(td.Name));
                    map.TryAdd(full, an);
                }
            }
            return map;
        }
        static string Full(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;

        /// rewrite `image`; throws InvalidOperationException naming the types that no reference assembly provides
        public static byte[] Rewrite(byte[] image, string refDir, IReadOnlyDictionary<string, byte[]>? resources = null)
        {
            var index = IndexReferences(refDir);
            using var pe = new PEReader(ImmutableArray.Create(image));
            var md = pe.GetMetadataReader();
            var mb = new MetadataBuilder();

            // user strings: ldstr operands are heap offsets, so they are remapped while the IL is copied
            var usMap = new Dictionary<int, int>();
            for (var us = MetadataTokens.UserStringHandle(1); md.GetHeapSize(HeapIndex.UserString) > 1 && !us.IsNil; us = md.GetNextHandle(us))
                usMap[MetadataTokens.GetHeapOffset(us)] = MetadataTokens.GetHeapOffset(mb.GetOrAddUserString(md.GetUserString(us)));
            StringHandle S(StringHandle h) => h.IsNil ? default : mb.GetOrAddString(md.GetString(h));
            BlobHandle B(BlobHandle h) => h.IsNil ? default : mb.GetOrAddBlob(md.GetBlobBytes(h));
            GuidHandle G(GuidHandle h) => h.IsNil ? default : mb.GetOrAddGuid(md.GetGuid(h));

            foreach (var t in new[] { TableIndex.FieldPtr, TableIndex.MethodPtr, TableIndex.ParamPtr, TableIndex.EventPtr, TableIndex.PropertyPtr, TableIndex.FieldMarshal, TableIndex.DeclSecurity, TableIndex.ImplMap, TableIndex.File, TableIndex.ExportedType, TableIndex.ManifestResource, TableIndex.EncLog, TableIndex.EncMap, TableIndex.AssemblyOS, TableIndex.AssemblyProcessor, TableIndex.AssemblyRefOS, TableIndex.AssemblyRefProcessor })
                if (md.GetTableRowCount(t) != 0) throw new NotSupportedException("retarget: table " + t + " is not supported");

            var mod = md.GetModuleDefinition();
            mb.AddModule(mod.Generation, S(mod.Name), G(mod.Mvid), G(mod.GenerationId), G(mod.BaseGenerationId));
            if (md.IsAssembly)
            {
                var a = md.GetAssemblyDefinition();
                mb.AddAssembly(S(a.Name), a.Version, S(a.Culture), B(a.PublicKey), a.Flags, a.HashAlgorithm);
            }

            // assembly references: System.Private.* rows become System.Runtime; other needed reference assemblies are appended
            bool Private(AssemblyReferenceHandle h) => md.GetString(md.GetAssemblyReference(h).Name).StartsWith("System.Private.", StringComparison.Ordinal);
            var missing = new List<string>();
            var wanted = new Dictionary<TypeReferenceHandle, AssemblyName>();
            foreach (var h in md.TypeReferences)
            {
                var tr = md.GetTypeReference(h);
                if (tr.ResolutionScope.Kind != HandleKind.AssemblyReference || !Private((AssemblyReferenceHandle)tr.ResolutionScope)) continue;
                var full = Full(md.GetString(tr.Namespace), md.GetString(tr.Name));
                if (index.TryGetValue(full, out var an)) wanted[h] = an; else missing.Add(full);
            }
            if (missing.Count > 0) throw new InvalidOperationException("not in the reference assemblies: " + string.Join(", ", missing.Distinct().Take(20)));
            var runtimeRef = index.TryGetValue("System.Object", out var objAsm) ? objAsm : throw new InvalidOperationException("no System.Object in " + refDir);
            var refRows = new Dictionary<string, AssemblyReferenceHandle>(StringComparer.Ordinal);
            AssemblyReferenceHandle AddRef(AssemblyName an) => mb.AddAssemblyReference(mb.GetOrAddString(an.Name!), an.Version!, default,
                an.GetPublicKeyToken() is { Length: > 0 } tok ? mb.GetOrAddBlob(tok) : default, default, default);
            foreach (var h in md.AssemblyReferences)
            {
                var r = md.GetAssemblyReference(h);
                if (Private(h) && !refRows.ContainsKey(runtimeRef.Name!)) refRows[runtimeRef.Name!] = AddRef(runtimeRef);
                else if (Private(h)) AddRef(runtimeRef);   // keeps the row count; unused duplicate
                else { var row = mb.AddAssemblyReference(S(r.Name), r.Version, S(r.Culture), B(r.PublicKeyOrToken), r.Flags, B(r.HashValue)); refRows.TryAdd(md.GetString(r.Name), row); }
            }
            foreach (var an in wanted.Values.DistinctBy(x => x.Name))
                if (!refRows.ContainsKey(an.Name!)) refRows[an.Name!] = AddRef(an);

            foreach (var h in md.TypeReferences)
            {
                var tr = md.GetTypeReference(h);
                EntityHandle scope = wanted.TryGetValue(h, out var an) ? refRows[an.Name!] : tr.ResolutionScope;
                mb.AddTypeReference(scope, S(tr.Namespace), S(tr.Name));
            }

            // definitions, copied in row order so that list columns and tokens stay valid
            int nextField = 1, nextMethod = 1;
            foreach (var h in md.TypeDefinitions)
            {
                var td = md.GetTypeDefinition(h);
                mb.AddTypeDefinition(td.Attributes, S(td.Namespace), S(td.Name), td.BaseType,
                    MetadataTokens.FieldDefinitionHandle(nextField), MetadataTokens.MethodDefinitionHandle(nextMethod));
                nextField += td.GetFields().Count; nextMethod += td.GetMethods().Count;
                var layout = td.GetLayout();
                if (!layout.IsDefault) mb.AddTypeLayout(h, (ushort)layout.PackingSize, (uint)layout.Size);
            }
            foreach (var h in md.FieldDefinitions)
            {
                var f = md.GetFieldDefinition(h);
                if (f.GetRelativeVirtualAddress() != 0) throw new NotSupportedException("retarget: field RVA data");
                mb.AddFieldDefinition(f.Attributes, S(f.Name), B(f.Signature));
                if (f.GetOffset() >= 0) mb.AddFieldLayout(h, f.GetOffset());
                var c = f.GetDefaultValue();
                if (!c.IsNil) { var cv = md.GetConstant(c); mb.AddConstant(h, ReadConstant(md, cv)); }
            }
            var il = new BlobBuilder();
            var bodies = new MethodBodyStreamEncoder(il);
            int nextParam = 1;
            foreach (var h in md.MethodDefinitions)
            {
                var m = md.GetMethodDefinition(h);
                int offset = -1;
                if (m.RelativeVirtualAddress != 0)
                {
                    var body = pe.GetMethodBody(m.RelativeVirtualAddress);
                    var regions = body.ExceptionRegions;
                    bool small = ExceptionRegionEncoder.IsSmallRegionCount(regions.Length) && regions.All(r => ExceptionRegionEncoder.IsSmallExceptionRegion(r.TryOffset, r.TryLength) && ExceptionRegionEncoder.IsSmallExceptionRegion(r.HandlerOffset, r.HandlerLength));
                    var code = RemapStrings(body.GetILBytes()!, usMap);
                    var enc = bodies.AddMethodBody(code.Length, body.MaxStack, regions.Length, small, body.LocalSignature,
                        body.LocalVariablesInitialized ? MethodBodyAttributes.InitLocals : MethodBodyAttributes.None);
                    new BlobWriter(enc.Instructions).WriteBytes(code);
                    foreach (var r in regions)
                        enc.ExceptionRegions.Add(r.Kind, r.TryOffset, r.TryLength, r.HandlerOffset, r.HandlerLength, r.CatchType, r.FilterOffset);
                    offset = enc.Offset;
                }
                mb.AddMethodDefinition(m.Attributes, m.ImplAttributes, S(m.Name), B(m.Signature), offset, MetadataTokens.ParameterHandle(nextParam));
                nextParam += m.GetParameters().Count;
            }
            for (int prow = 1; prow <= md.GetTableRowCount(TableIndex.Param); prow++)
            {
                var h = MetadataTokens.ParameterHandle(prow);
                var p = md.GetParameter(h);
                mb.AddParameter(p.Attributes, S(p.Name), p.SequenceNumber);
                var c = p.GetDefaultValue();
                if (!c.IsNil) mb.AddConstant(h, ReadConstant(md, md.GetConstant(c)));
            }
            foreach (var h in md.TypeDefinitions)
                foreach (var ii in md.GetTypeDefinition(h).GetInterfaceImplementations())
                    mb.AddInterfaceImplementation(h, md.GetInterfaceImplementation(ii).Interface);
            foreach (var h in md.MemberReferences) { var r = md.GetMemberReference(h); mb.AddMemberReference(r.Parent, S(r.Name), B(r.Signature)); }
            for (int row = 1; row <= md.GetTableRowCount(TableIndex.StandAloneSig); row++)
                mb.AddStandaloneSignature(B(md.GetStandaloneSignature(MetadataTokens.StandaloneSignatureHandle(row)).Signature));
            for (int row = 1; row <= md.GetTableRowCount(TableIndex.TypeSpec); row++)
                mb.AddTypeSpecification(B(md.GetTypeSpecification(MetadataTokens.TypeSpecificationHandle(row)).Signature));
            for (int row = 1; row <= md.GetTableRowCount(TableIndex.ModuleRef); row++)
                mb.AddModuleReference(S(md.GetModuleReference(MetadataTokens.ModuleReferenceHandle(row)).Name));
            for (int row = 1; row <= md.GetTableRowCount(TableIndex.MethodSpec); row++)
            {
                var s = md.GetMethodSpecification(MetadataTokens.MethodSpecificationHandle(row));
                mb.AddMethodSpecification(s.Method, B(s.Signature));
            }
            foreach (var h in md.TypeDefinitions)
            {
                var td = md.GetTypeDefinition(h);
                if (td.IsNested) mb.AddNestedType(h, td.GetDeclaringType());
            }
            // events and properties (row order kept), their maps and the method semantics
            int nextEvent = 1, nextProp = 1;
            foreach (var h in md.TypeDefinitions)
            {
                var td = md.GetTypeDefinition(h);
                if (td.GetEvents().Count > 0) { mb.AddEventMap(h, MetadataTokens.EventDefinitionHandle(nextEvent)); nextEvent += td.GetEvents().Count; }
                if (td.GetProperties().Count > 0) { mb.AddPropertyMap(h, MetadataTokens.PropertyDefinitionHandle(nextProp)); nextProp += td.GetProperties().Count; }
            }
            foreach (var h in md.EventDefinitions) { var e = md.GetEventDefinition(h); mb.AddEvent(e.Attributes, S(e.Name), e.Type); }
            foreach (var h in md.PropertyDefinitions) { var p = md.GetPropertyDefinition(h); mb.AddProperty(p.Attributes, S(p.Name), B(p.Signature)); }
            foreach (var h in md.EventDefinitions)
            {
                var a = md.GetEventDefinition(h).GetAccessors();
                if (!a.Adder.IsNil) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Adder, a.Adder);
                if (!a.Remover.IsNil) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Remover, a.Remover);
                if (!a.Raiser.IsNil) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Raiser, a.Raiser);
                foreach (var o in a.Others) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Other, o);
            }
            foreach (var h in md.PropertyDefinitions)
            {
                var a = md.GetPropertyDefinition(h).GetAccessors();
                if (!a.Getter.IsNil) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Getter, a.Getter);
                if (!a.Setter.IsNil) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Setter, a.Setter);
                foreach (var o in a.Others) mb.AddMethodSemantics(h, MethodSemanticsAttributes.Other, o);
            }
            foreach (var h in md.TypeDefinitions)
                foreach (var mi in md.GetTypeDefinition(h).GetMethodImplementations())
                {
                    var x = md.GetMethodImplementation(mi);
                    mb.AddMethodImplementation(h, x.MethodBody, x.MethodDeclaration);
                }
            // generic parameters (sorted by owner in the source; the builder keeps that order) and their constraints
            var gps = new List<GenericParameterHandle>();
            for (int row = 1; row <= md.GetTableRowCount(TableIndex.GenericParam); row++) gps.Add(MetadataTokens.GenericParameterHandle(row));
            foreach (var h in gps) { var g = md.GetGenericParameter(h); mb.AddGenericParameter(g.Parent, g.Attributes, S(g.Name), g.Index); }
            foreach (var h in gps)
                foreach (var ch in md.GetGenericParameter(h).GetConstraints())
                    mb.AddGenericParameterConstraint(h, md.GetGenericParameterConstraint(ch).Type);
            foreach (var h in md.CustomAttributes) { var c = md.GetCustomAttribute(h); mb.AddCustomAttribute(c.Parent, c.Constructor, B(c.Value)); }

            // embedded resources: 4-byte length + data, 8-byte aligned
            var res = new BlobBuilder();
            foreach (var (name, data) in resources ?? new Dictionary<string, byte[]>())
            {
                res.Align(8); mb.AddManifestResource(ManifestResourceAttributes.Public, mb.GetOrAddString(name), default, (uint)res.Count);
                res.WriteInt32(data.Length); res.WriteBytes(data);
            }

            var entry = pe.PEHeaders.CorHeader!.EntryPointTokenOrRelativeVirtualAddress;
            var peb = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.Dll | Characteristics.ExecutableImage), new MetadataRootBuilder(mb), il, managedResources: res.Count == 0 ? null : res,
                entryPoint: entry == 0 ? default : (MethodDefinitionHandle)MetadataTokens.EntityHandle(entry), flags: CorFlags.ILOnly);
            var output = new BlobBuilder();
            peb.Serialize(output);
            return output.ToArray();
        }

        /// operand size of every IL opcode, from the runtime's own opcode table
        static readonly Dictionary<ushort, System.Reflection.Emit.OperandType> Operands = typeof(System.Reflection.Emit.OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (System.Reflection.Emit.OpCode)f.GetValue(null)!)
            .ToDictionary(op => (ushort)op.Value, op => op.OperandType);

        /// copy of an IL stream with every ldstr token pointed at the string's offset in the new heap
        static byte[] RemapStrings(byte[] code, Dictionary<int, int> usMap)
        {
            var il = (byte[])code.Clone();
            for (int pc = 0; pc < il.Length; )
            {
                ushort op = il[pc] == 0xFE ? (ushort)(0xFE00 | il[pc + 1]) : il[pc];
                pc += il[pc] == 0xFE ? 2 : 1;
                var kind = Operands[op];
                if (kind == System.Reflection.Emit.OperandType.InlineString)
                {
                    int token = BitConverter.ToInt32(il, pc);
                    BitConverter.TryWriteBytes(il.AsSpan(pc), 0x70000000 | usMap[token & 0xFFFFFF]);
                }
                pc += kind switch
                {
                    System.Reflection.Emit.OperandType.InlineNone => 0,
                    System.Reflection.Emit.OperandType.ShortInlineBrTarget or System.Reflection.Emit.OperandType.ShortInlineI or System.Reflection.Emit.OperandType.ShortInlineVar => 1,
                    System.Reflection.Emit.OperandType.InlineVar => 2,
                    System.Reflection.Emit.OperandType.InlineI8 or System.Reflection.Emit.OperandType.InlineR => 8,
                    System.Reflection.Emit.OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, pc),
                    _ => 4,
                };
            }
            return il;
        }

        static object? ReadConstant(MetadataReader md, Constant c)
        {
            var r = md.GetBlobReader(c.Value);
            return c.TypeCode switch
            {
                ConstantTypeCode.Boolean => r.ReadBoolean(), ConstantTypeCode.Char => r.ReadChar(), ConstantTypeCode.SByte => r.ReadSByte(),
                ConstantTypeCode.Byte => r.ReadByte(), ConstantTypeCode.Int16 => r.ReadInt16(), ConstantTypeCode.UInt16 => r.ReadUInt16(),
                ConstantTypeCode.Int32 => r.ReadInt32(), ConstantTypeCode.UInt32 => r.ReadUInt32(), ConstantTypeCode.Int64 => r.ReadInt64(),
                ConstantTypeCode.UInt64 => r.ReadUInt64(), ConstantTypeCode.Single => r.ReadSingle(), ConstantTypeCode.Double => r.ReadDouble(),
                ConstantTypeCode.String => r.ReadUTF16(r.Length), _ => null,
            };
        }
    }
}
