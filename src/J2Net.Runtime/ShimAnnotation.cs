// Run-time visible annotations. The translator stores them resolved (type and member names, constants) in the class metadata and emits
// one implementation class per annotation interface (<name>$$J2NAnn, derived from Rt.AnnBase), so no code is generated at run time.
using System.Globalization;
using J2Net;

namespace java.lang
{
    public interface Deprecated : java.lang.annotation.Annotation { string since(); bool forRemoval(); }
    public interface FunctionalInterface : java.lang.annotation.Annotation { }
}
namespace java.lang.annotation { public interface Inherited : Annotation { } }

namespace J2Net
{
    public static partial class Rt
    {
        /// base of the generated annotation classes
        public abstract class AnnBase : java.lang.annotation.Annotation
        {
            internal Type T = null!; internal Dictionary<string, object> V = null!;
            public Type annotationType() => T;
            public object Get(string n) => V[n] is Array a ? a.Clone() : V[n];
            static bool Same(object a, object? b) => a is Array x ? b is Array y && x.Length == y.Length && Enumerable.Range(0, x.Length).All(i => Eq(x.GetValue(i), y.GetValue(i))) : Eq(a, b);
            static int H(object v) => v is Array a ? a.Cast<object>().Aggregate(1, (h, x) => unchecked(31 * h + Hash(x))) : Hash(v);
            public virtual bool equals(object? o) => o is AnnBase b && b.T == T && V.All(p => Same(p.Value, b.V[p.Key]));
            public virtual int hashCode() => V.Aggregate(0, (h, p) => unchecked(h + ((127 * JString.hashCode(p.Key)) ^ H(p.Value))));
            public virtual string toString() => "@" + JClass.getCanonicalName(T) + "(" + (V.Count == 1 && V.ContainsKey("value") ? Text(V["value"]) : string.Join(", ", V.Select(p => p.Key + "=" + Text(p.Value)))) + ")";
            static string Text(object v) => v switch
            {
                Array a => "{" + string.Join(", ", a.Cast<object>().Select(Text)) + "}",
                string s => "\"" + string.Concat(s.Select(c => Quote(c, '"'))) + "\"", char c => "'" + Quote(c, '\'') + "'", Type t => JClass.getCanonicalName(t) + ".class", long l => l + "L",
                sbyte b => "(byte)0x" + ((byte)b).ToString("x2"), float f => Str(f) + "f", java.lang.Enum e => e.name(), _ => Str(v),
            };
            static string Quote(char c, char q) => c switch { '\n' => "\\n", '\t' => "\\t", '\r' => "\\r", '\b' => "\\b", '\f' => "\\f", '\\' => "\\\\", _ when c == q => "\\" + c, _ => c.ToString() };
            public override bool Equals(object? o) => equals(o); public override int GetHashCode() => hashCode(); public override string ToString() => toString();
        }

        sealed class DeprecatedImpl : AnnBase, java.lang.Deprecated { public string since() => (string)Get("since"); public bool forRemoval() => (bool)Get("forRemoval"); }
        sealed class FunctionalImpl : AnnBase, java.lang.FunctionalInterface { }
        sealed class InheritedImpl : AnnBase, java.lang.annotation.Inherited { }

        public static class Annotations
        {
            /// annotation types of the core: implementation and default values
            static readonly Dictionary<Type, (Func<AnnBase> New, Dictionary<string, object> Defaults)> Core = new()
            {
                [typeof(java.lang.Deprecated)] = (() => new DeprecatedImpl(), new() { ["forRemoval"] = false, ["since"] = "" }),
                [typeof(java.lang.FunctionalInterface)] = (() => new FunctionalImpl(), new()), [typeof(java.lang.annotation.Inherited)] = (() => new InheritedImpl(), new()),
            };
            static readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], object[]> _cache = new();
            /// annotations of a class ("") or member (name + descriptor, "f:" + field name)
            public static object[] Of(Type owner, string key)
            {
                if (Refl.Extra(owner)?.Ann is not { } d || !d.TryGetValue(key, out var b)) return System.Array.Empty<object>();
                return _cache.GetValue(b, x => Decode(x, owner.Assembly));
            }
            static object[] Decode(byte[] b, System.Reflection.Assembly loader)
            {
                using var r = new BinaryReader(new MemoryStream(b));
                var l = new List<object>(); for (int n = r.ReadInt32(); n > 0; n--) if (One(r, loader) is { } a) l.Add(a);
                return l.ToArray();
            }
            static object? One(BinaryReader r, System.Reflection.Assembly loader)
            {
                var name = r.ReadString(); var t = Refl.ClassFromLoader(name, loader);
                var raw = new Dictionary<string, object?>(); for (int n = r.ReadInt32(); n > 0; n--) { var k = r.ReadString(); raw[k] = Value(r, loader); }
                if (Core.TryGetValue(t, out var core)) { var c = core.New(); c.T = t; c.V = core.Defaults.ToDictionary(p => p.Key, p => raw.TryGetValue(p.Key, out var x) ? x! : p.Value); return c; }
                // an annotation class that nobody has is ignored, as on the JVM
                if (!t.IsInterface || t.Assembly.GetType(t.FullName + "$$J2NAnn") is not { } impl) return null;
                var a = (AnnBase)Activator.CreateInstance(impl)!; a.T = t; a.V = new();
                foreach (var m in Refl.DeclaredMethods(t))
                {
                    if ((m.Acc & 8) != 0 || m.Params.Length != 0) continue;
                    object? v = raw.TryGetValue(m.Name, out var x) ? x : Refl.Extra(t)?.Ann.TryGetValue("d:" + m.Name + m.Desc, out var db) == true ? Default(db, t.Assembly) : null;
                    if (v is null) continue;
                    a.V[m.Name] = v is object?[] arr ? Typed(arr, m) : v;
                }
                return a;
            }
            static object? Default(byte[] b, System.Reflection.Assembly loader) { using var r = new BinaryReader(new MemoryStream(b)); return Value(r, loader); }
            static Array Typed(object?[] a, Refl.MM m) { var et = m.Target is System.Reflection.MethodInfo { ReturnType: { IsArray: true } rt } ? rt.GetElementType()! : typeof(object); var r = Array.CreateInstance(et, a.Length); for (int i = 0; i < a.Length; i++) r.SetValue(a[i], i); return r; }
            static object? Value(BinaryReader r, System.Reflection.Assembly loader)
            {
                switch (r.ReadChar())
                {
                    case 'B': return (sbyte)r.ReadInt32(); case 'C': return (char)r.ReadInt32(); case 'S': return (short)r.ReadInt32(); case 'Z': return r.ReadInt32() != 0; case 'I': return r.ReadInt32();
                    case 'J': return r.ReadInt64(); case 'F': return r.ReadSingle(); case 'D': return r.ReadDouble(); case 's': return r.ReadString();
                    case 'e': { var t = Refl.ClassFromLoader(r.ReadString(), loader); var n = r.ReadString(); return JClass.isEnum(t) ? java.lang.Enum.valueOf(t, n) : null; }
                    case 'c': return Refl.ClassOfDescPublic(r.ReadString(), loader);
                    case '@': return One(r, loader);
                    default: { var a = new object?[r.ReadInt32()]; for (int i = 0; i < a.Length; i++) a[i] = Value(r, loader); return a; }
                }
            }
            static bool Has(Type annotation, string meta) => Of(annotation, "").Any(m => JClass.getName(((AnnBase)m).T) == meta);
            public static object[] OfClass(Type t, bool inherited)
            {
                var own = Of(t, ""); if (!inherited || t.IsInterface || t.BaseType is not { } b || b == typeof(object)) return own;
                return own.Concat(OfClass(b, true).Where(a => Has(((AnnBase)a).T, "java.lang.annotation.Inherited") && !own.Any(o => ((AnnBase)o).T == ((AnnBase)a).T))).ToArray();
            }
            public static object? Find(object[] l, Type a) { Nn(a); return l.FirstOrDefault(x => ((AnnBase)x).T == a); }
            /// the annotation itself or the content of its container (value() array of the same type)
            public static object[] ByType(object[] l, Type a)
            {
                Nn(a); var r = l.Where(x => ((AnnBase)x).T == a).ToList();
                if (r.Count == 0) foreach (var x in l) if (((AnnBase)x).V.TryGetValue("value", out var v) && v is object[] c && c.GetType().GetElementType() == a) r.AddRange(c);
                return Arr(r, a);
            }
            public static object[] Arr(IEnumerable<object> l, Type? t = null) { var s = l.ToList(); var a = (object[])Array.CreateInstance(t ?? typeof(java.lang.annotation.Annotation), s.Count); for (int i = 0; i < a.Length; i++) a[i] = s[i]; return a; }
        }
    }
}
