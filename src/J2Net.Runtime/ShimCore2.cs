// Further java.lang members of the C# core (used by JDK classes in full JDK mode and by libraries).
using System.Text;
using J2Net;

namespace java.lang
{
    public sealed partial class StringBuilder
    {
        public StringBuilder repeat(int cp, int n) { if (n < 0) throw new IllegalArgumentException("count is negative: " + n); var s = char.ConvertFromUtf32(cp); if (s.Length == 1) B.Append(s[0], n); else for (int i = 0; i < n; i++) B.Append(s); return this; }
        public StringBuilder repeat(object? cs, int n) { if (n < 0) throw new IllegalArgumentException("count is negative: " + n); var s = Rt.Str(cs); for (int i = 0; i < n; i++) B.Append(s); return this; }
        public int codePointAt(int i) => Rt.JString.codePointAt(B.ToString(), i);
        public int codePointBefore(int i) => Rt.JString.codePointBefore(B.ToString(), i);
        public int codePointCount(int a, int b) => Rt.JString.codePointCount(B.ToString(), a, b);
        public int offsetByCodePoints(int i, int n) => Rt.JString.offsetByCodePoints(B.ToString(), i, n);
    }
    public partial class Thread
    {
        internal static ref byte FieldRef(object? o, string name)
        {
            var t = System.Runtime.CompilerServices.Unsafe.As<Thread>(o)!;
            switch (name)
            {
                case "threadLocalRandomSeed": return ref System.Runtime.CompilerServices.Unsafe.As<long, byte>(ref t.threadLocalRandomSeed);
                case "threadLocalRandomProbe": return ref System.Runtime.CompilerServices.Unsafe.As<int, byte>(ref t.threadLocalRandomProbe);
                case "threadLocalRandomSecondarySeed": return ref System.Runtime.CompilerServices.Unsafe.As<int, byte>(ref t.threadLocalRandomSecondarySeed);
                case "parkBlocker": return ref System.Runtime.CompilerServices.Unsafe.As<object?, byte>(ref t.parkBlocker);
                case "threadLocals": return ref System.Runtime.CompilerServices.Unsafe.As<object?, byte>(ref t.threadLocals);
                case "inheritableThreadLocals": return ref System.Runtime.CompilerServices.Unsafe.As<object?, byte>(ref t.inheritableThreadLocals);
                case "inheritedAccessControlContext": return ref System.Runtime.CompilerServices.Unsafe.As<object?, byte>(ref t.inheritedAccessControlContext);
                case "contextClassLoader": return ref System.Runtime.CompilerServices.Unsafe.As<object?, byte>(ref t.contextClassLoader);
            }
            throw new NoSuchFieldError(name);
        }
        public static bool isVirtualSupported() => false;
        public static Thread[] getAllThreads() => new[] { currentThread() };
        public static void dumpStack() { }
        internal void setInterrupt() => interrupt();
        internal void clearInterrupt() => interrupted();
        public void uncaughtExceptionHandler(UncaughtExceptionHandler? h) => setUncaughtExceptionHandler(h);
        public void daemon(bool on) => setDaemon(on);
        public void priority(int p) => setPriority(p);
        public object? scopedValueBindings() => null;
        internal static readonly object NEW_THREAD_BINDINGS = new();
        public static object? findScopedValueBindings() => null;
        public object? threadContainer() => null;
        public object? headStackableScopes() => null;
    }
}
namespace J2Net
{
    public static partial class Rt
    {
        public static partial class JObj
        {
            public static void wait(object o, long ms, int nanos) => wait(o, ms + (nanos > 0 ? 1 : 0));
        }
        public static partial class JInteger { public static object _new(int v) => v; public static object _new(string s) => parseInt(s); }
        public static partial class JLong { public static object _new(long v) => v; public static object _new(string s) => parseLong(s); }
        public static partial class JShort { public static object _new(short v) => v; }
        public static partial class JByte { public static object _new(sbyte v) => v; }
        public static partial class JBoolean { public static object _new(bool v) => v; }
        public static partial class JCharacter { public static object _new(char v) => v; }
        public static partial class JDouble { public static object _new(double v) => v; }
        public static partial class JFloat { public static object _new(float v) => v; public static object _new(double v) => (float)v; }

        public static partial class JString
        {
            public const bool COMPACT_STRINGS = false;
            public static void getChars(string s, int a, int b, char[] dst, int d)
            {
                Bounds(a, b, s.Length); Nn(dst);
                if (d < 0 || d > dst.Length - (b - a)) throw new java.lang.ArrayIndexOutOfBoundsException("Range [" + d + ", " + d + " + " + (b - a) + ") out of bounds for length " + dst.Length);
                s.CopyTo(a, dst, d, b - a);
            }
            public static void getBytes(string s, int a, int b, sbyte[] dst, int d) { Bounds(a, b, s.Length); for (int i = a; i < b; i++) dst[d++] = (sbyte)s[i]; }
            /// bytes of the compact string form at a character position (coder 0 = Latin-1, 1 = UTF-16 little-endian)
            public static void getBytes(string s, sbyte[] dst, int at, sbyte coder)
            {
                if (coder == 0) { foreach (var c in s) dst[at++] = (sbyte)c; return; }
                at <<= 1; foreach (var c in s) { dst[at++] = (sbyte)c; dst[at++] = (sbyte)(c >> 8); }
            }
            public static int codePointBefore(string s, int i) { CheckIndex(i - 1, s.Length, true); return i > 1 && char.IsLowSurrogate(s[i - 1]) && char.IsHighSurrogate(s[i - 2]) ? char.ConvertToUtf32(s[i - 2], s[i - 1]) : s[i - 1]; }
            public static int offsetByCodePoints(string s, int i, int n)
            {
                if (i < 0 || i > s.Length) throw new java.lang.IndexOutOfBoundsException();
                for (; n > 0; n--) { if (i >= s.Length) throw new java.lang.IndexOutOfBoundsException(); i += char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]) ? 2 : 1; }
                for (; n < 0; n++) { if (i <= 0) throw new java.lang.IndexOutOfBoundsException(); i -= char.IsLowSurrogate(s[i - 1]) && i > 1 && char.IsHighSurrogate(s[i - 2]) ? 2 : 1; }
                return i;
            }
            public static void checkIndex(int i, int len) => CheckIndex(i, len, true);
            public static void checkOffset(int i, int len) => Offset(i, len);
            public static void checkBoundsBeginEnd(int a, int b, int len) => Bounds(a, b, len);
            public static int checkBoundsOffCount(int off, int n, int len) { if ((off | n) < 0 || off > len - n) throw new java.lang.StringIndexOutOfBoundsException("Range [" + off + ", " + off + " + " + n + ") out of bounds for length " + len); return off; }
            public static string copyValueOf(char[] c, int off, int n) => new(c, off, n);
            public static string valueOfCodePoint(int cp) => cp is >= 0xD800 and <= 0xDFFF ? ((char)cp).ToString() : char.ConvertFromUtf32(cp);
            public static int indexOf(string s, int ch, int a, int b) { Bounds(a, b, s.Length); int i = indexOf(s[..b], ch, a); return i; }
            public static int indexOf(string s, string p, int a, int b) { Bounds(a, b, s.Length); return s[..b].IndexOf(p, a, StringComparison.Ordinal); }
            public static bool contentEquals(string s, java.lang.StringBuffer b) => s == b.toString();
            public static string stripIndent(string s)
            {
                if (s.Length == 0) return "";
                var ls = s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'); bool nl = s[^1] is '\n' or '\r';
                int min = int.MaxValue;
                for (int i = 0; i < ls.Length; i++) if (!string.IsNullOrWhiteSpace(ls[i]) || i == ls.Length - 1) min = Math.Min(min, ls[i].Length - ls[i].TrimStart().Length);
                if (nl) min = 0 + Math.Min(min, 0);
                return string.Join("\n", ls.Select(l => string.IsNullOrWhiteSpace(l) ? "" : l[Math.Min(min, l.Length)..].TrimEnd()));
            }
            public static object transform(string s, java.util.function.Function f) => f.apply(s)!;
        }
        public static partial class JCharSequence
        {
            public static void getChars(object o, int a, int b, char[] dst, int d) => JString.getChars(Str(Nn(o)), a, b, dst, d);
        }
        public static partial class JClass
        {
            public static Type getPrimitiveClass(string n) => Refl.Prims.First(p => p.Value.name == n).Key;
            public static Type? forPrimitiveName(string n) => Refl.Prims.FirstOrDefault(p => p.Value.name == Nn(n) as string).Key;
            public static string descriptorString(Type t) => Refl.DescOf(t);
            public static string toGenericString(Type t) => toString(t);
            public static Type arrayType(Type t) => Refl.Prims.TryGetValue(t, out var p) ? p.net.MakeArrayType() : t.IsPrimitive ? typeof(object[]) : t.MakeArrayType();
            public static Type? componentType(Type t) => getComponentType(t);
            public static Type asSubclass(Type t, Type s) => isAssignableFrom(s, t) ? t : throw new java.lang.ClassCastException(toString(t));
            public static object? getEnclosingMethod(Type t) => null;
            public static object? getEnclosingConstructor(Type t) => null;
            public static object[]? getSigners(Type t) => null;
            public static Type[] getClasses(Type t) => Type.EmptyTypes;
            public static Type[] getDeclaredClasses(Type t) => Type.EmptyTypes;
            public static Type[] getPermittedSubclasses(Type t) => Type.EmptyTypes;
            public static bool isUnnamedClass(Type t) => false;
        }
    }
}
