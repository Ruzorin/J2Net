// JDK shim core: static helpers the translated IL calls for java.lang value types (String, boxed primitives, Math,
// System, Objects), JVM arithmetic, string concatenation / record helpers, and java.util.Formatter (String.format).
// Mapping rules (see Translator.MapClass):
//   java/lang/Object -> object, java/lang/String -> string, java/lang/Class -> System.Type,
//   boxed primitives (Integer, Long, Boolean, ...) -> object holding a .NET boxed primitive,
//   everything else in java/** -> a C# type with the same name (ShimLang.cs, ShimColl*.cs, ShimConc.cs, ...).
// Static and instance methods of String / Integer / Object / ... are routed to static helper classes in J2Net.Rt
// (receiver as first parameter), see Translator.ShimStatics. Java methods keep their Java names so the translator resolves
// them by name + erased signature.
using System.Globalization;
using System.Numerics;
using System.Text;

namespace java.util.function
{
    public interface Consumer { void accept(object? t); Consumer andThen(Consumer after) => new J2Net.Rt.Fn.ConsumerThen(this, after); }
    public partial interface BiConsumer { void accept(object? t, object? u); }
    public interface Function { object? apply(object? t); Function andThen(Function after) => new J2Net.Rt.Fn.FnThen(this, after); Function compose(Function before) => new J2Net.Rt.Fn.FnThen(before, this); static Function identity() => J2Net.Rt.Fn.Identity.I; }
    public partial interface BiFunction { object? apply(object? t, object? u); }
    public interface Supplier { object? get(); }
    public interface Predicate { bool test(object? t); Predicate negate() => new J2Net.Rt.Fn.Not(this); Predicate and(Predicate o) => new J2Net.Rt.Fn.And(this, o); Predicate or(Predicate o) => new J2Net.Rt.Fn.Or(this, o); static Predicate not(Predicate p) => new J2Net.Rt.Fn.Not(p); static Predicate isEqual(object? o) => new J2Net.Rt.Fn.IsEqual(o); }
    public partial interface BiPredicate { bool test(object? t, object? u); }
    public interface ToIntFunction { int applyAsInt(object? t); }
    public interface ToLongFunction { long applyAsLong(object? t); }
    public interface ToDoubleFunction { double applyAsDouble(object? t); }
    public interface IntFunction { object? apply(int v); }
    public partial interface IntPredicate { bool test(int v); }
    public partial interface IntConsumer { void accept(int v); }
    public partial interface IntUnaryOperator { int applyAsInt(int v); }
    public interface IntBinaryOperator { int applyAsInt(int a, int b); }
    public interface LongBinaryOperator { long applyAsLong(long a, long b); }
    public partial interface LongUnaryOperator { long applyAsLong(long v); }
    public interface DoubleBinaryOperator { double applyAsDouble(double a, double b); }
    public interface IntSupplier { int getAsInt(); }
    public interface LongSupplier { long getAsLong(); }
    public interface DoubleSupplier { double getAsDouble(); }
    public interface BooleanSupplier { bool getAsBoolean(); }
    public interface IntToLongFunction { long applyAsLong(int v); }
    public interface IntToDoubleFunction { double applyAsDouble(int v); }
    public interface ObjIntConsumer { void accept(object? t, int v); }
    // the rest of java.util.function (fastutil's primitive functions extend them)
    public partial interface LongConsumer { void accept(long v); }
    public partial interface DoubleConsumer { void accept(double v); }
    public interface LongFunction { object? apply(long v); }
    public interface DoubleFunction { object? apply(double v); }
    public partial interface LongPredicate { bool test(long v); }
    public partial interface DoublePredicate { bool test(double v); }
    public partial interface DoubleUnaryOperator { double applyAsDouble(double v); }
    public interface LongToIntFunction { int applyAsInt(long v); }
    public interface LongToDoubleFunction { double applyAsDouble(long v); }
    public interface DoubleToIntFunction { int applyAsInt(double v); }
    public interface DoubleToLongFunction { long applyAsLong(double v); }
    public interface ToIntBiFunction { int applyAsInt(object? t, object? u); }
    public interface ToLongBiFunction { long applyAsLong(object? t, object? u); }
    public interface ToDoubleBiFunction { double applyAsDouble(object? t, object? u); }
    public interface ObjLongConsumer { void accept(object? t, long v); }
    public interface ObjDoubleConsumer { void accept(object? t, double v); }
    public interface UnaryOperator : Function { static new UnaryOperator identity() => J2Net.Rt.Fn.Identity.I; }
    public partial interface BinaryOperator : BiFunction { }
}

namespace java.util.logging
{
    public sealed class Level
    {
        public readonly string Name; public readonly int Value;
        Level(string n, int v) { Name = n; Value = v; }
        public static readonly Level SEVERE = new("SEVERE", 1000), WARNING = new("WARNING", 900), INFO = new("INFO", 800),
            CONFIG = new("CONFIG", 700), FINE = new("FINE", 500), FINER = new("FINER", 400), FINEST = new("FINEST", 300),
            ALL = new("ALL", int.MinValue), OFF = new("OFF", int.MaxValue);
        public string getName() => Name;
        public int intValue() => Value;
        public override string ToString() => Name;
    }
}

namespace J2Net
{
    /// Static helpers the translated IL calls (receiver of instance methods = first parameter)
    public static partial class Rt
    {
        /// true on threads started by translated code (executors, java.lang.Thread, async futures); an embedding host can
        /// check it to marshal calls into non-thread-safe host APIs
        [ThreadStatic] public static bool BgThread;
        public static readonly bool TraceTasks = Environment.GetEnvironmentVariable("J2NET_TRACE_TASKS") == "1";   // executor / delayedExecutor trace

        /// JVM boxing conversion (valueOf caches) for adapted lambda signatures
        public static object Box(int v) => JInteger.valueOf(v);
        public static object Box(long v) => JLong.valueOf(v);
        public static object Box(short v) => JShort.valueOf(v);
        public static object Box(sbyte v) => JByte.valueOf(v);
        public static object Box(char v) => JCharacter.valueOf(v);
        public static object Box(bool v) => JBoolean.valueOf(v);

        /// small functional-interface combinators (default methods of java.util.function)
        public static partial class Fn
        {
            public sealed class ConsumerThen(java.util.function.Consumer a, java.util.function.Consumer b) : java.util.function.Consumer { public void accept(object? t) { a.accept(t); b.accept(t); } }
            public sealed class FnThen(java.util.function.Function a, java.util.function.Function b) : java.util.function.Function { public object? apply(object? t) => b.apply(a.apply(t)); }
            public sealed class Identity : java.util.function.UnaryOperator { public static readonly Identity I = new(); public object? apply(object? t) => t; }
            public sealed class Not(java.util.function.Predicate p) : java.util.function.Predicate { public bool test(object? t) => !p.test(t); }
            public sealed class And(java.util.function.Predicate a, java.util.function.Predicate b) : java.util.function.Predicate { public bool test(object? t) => a.test(t) && b.test(t); }
            public sealed class Or(java.util.function.Predicate a, java.util.function.Predicate b) : java.util.function.Predicate { public bool test(object? t) => a.test(t) || b.test(t); }
            public sealed class IsEqual(object? o) : java.util.function.Predicate { public bool test(object? t) => Eq(o, t); }
        }

        /// a Java byte[] (its element type must really be the signed byte: getClass(), Array.newInstance)
        public static sbyte[]? SB(byte[]? b) { if (b is null) return null; var r = new sbyte[b.Length]; Buffer.BlockCopy(b, 0, r, 0, r.Length); return r; }

        /// java.lang.Object's own equals / hashCode / toString
        public static bool BaseEquals(object a, object? b) => ReferenceEquals(a, b);
        public static int BaseHash(object a) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(a);
        public static string BaseString(object a) => JClass.getName(a.GetType()) + "@" + Hash(a).ToString("x");

        /// java/lang/Object methods on any object (null receiver -> NPE, as invokevirtual on null does)
        public static partial class JObj
        {
            public static string toString(object o) => Str(Nn(o));
            public static bool equals(object o, object? b) => Nn(o) is string or double or float ? Eq(o, b) : o.Equals(b);
            public static int hashCode(object o) => Hash(Nn(o));
            public static Type getClass(object o) => Nn(o)!.GetType();
            static readonly Func<object, object> Memberwise = typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.CreateDelegate<Func<object, object>>();
            /// JDK: Object.clone: shallow field copy for Cloneable classes, CloneNotSupportedException otherwise
            public static object clone(object o)
            {
                Nn(o);
                if (o is Array a) return a.Clone();
                if (o is not java.lang.Cloneable) throw new java.lang.CloneNotSupportedException(JClass.getName(o.GetType()));
                return Memberwise(o);
            }
            public static void notify(object o) => System.Threading.Monitor.Pulse(o);
            public static void notifyAll(object o) => System.Threading.Monitor.PulseAll(o);
            public static void wait(object o) => System.Threading.Monitor.Wait(o);
            public static void wait(object o, long ms) => System.Threading.Monitor.Wait(o, TimeSpan.FromMilliseconds(ms));
        }

        /// java/lang/Number, CharSequence, Comparable, Iterable methods on values that may be .NET primitives / strings
        /// base of Java classes that extend java.lang.Number (translated: Gson LazilyParsedNumber, fastutil; shim:
        /// BigInteger/BigDecimal). Number itself is 'object' for boxed values; Number.xxxValue() on such an object dispatches here.
        public abstract class JNumberBase
        {
            public abstract int intValue(); public abstract long longValue(); public abstract float floatValue(); public abstract double doubleValue();
            public virtual short shortValue() => (short)intValue();
            public virtual sbyte byteValue() => (sbyte)intValue();
        }
        public static partial class JNumber
        {
            public static int intValue(object o) => Nn(o) switch { int i => i, long l => (int)l, short s => s, sbyte b => b, double d => Ops.d2i(d), float f => Ops.f2i(f), java.util.concurrent.atomic.AtomicInteger a => a.get(), java.util.concurrent.atomic.AtomicLong a => (int)a.get(), JNumberBase n => n.intValue(), _ => throw new java.lang.ClassCastException() };
            public static long longValue(object o) => Nn(o) switch { int i => i, long l => l, short s => s, sbyte b => b, double d => Ops.d2l(d), float f => Ops.f2l(f), java.util.concurrent.atomic.AtomicInteger a => a.get(), java.util.concurrent.atomic.AtomicLong a => a.get(), JNumberBase n => n.longValue(), _ => throw new java.lang.ClassCastException() };
            public static double doubleValue(object o) => Nn(o) switch { int i => i, long l => l, short s => s, sbyte b => b, double d => d, float f => f, java.util.concurrent.atomic.AtomicInteger a => a.get(), java.util.concurrent.atomic.AtomicLong a => a.get(), JNumberBase n => n.doubleValue(), _ => throw new java.lang.ClassCastException() };
            public static float floatValue(object o) => Nn(o) switch { float f => f, JNumberBase n => n.floatValue(), _ => (float)doubleValue(o) };
            public static short shortValue(object o) => o is JNumberBase n ? n.shortValue() : (short)intValue(o);
            public static sbyte byteValue(object o) => o is JNumberBase n ? n.byteValue() : (sbyte)intValue(o);
        }
        public static partial class JCharSequence
        {
            public static int length(object o) => Nn(o) switch { string s => s.Length, java.lang.StringBuilder b => b.length(), java.lang.CharSequence c => c.length(), _ => Str(o).Length };
            public static char charAt(object o, int i) => Nn(o) switch { string s => JString.charAt(s, i), java.lang.StringBuilder b => b.charAt(i), java.lang.CharSequence c => c.charAt(i), _ => JString.charAt(Str(o), i) };
            public static bool isEmpty(object o) => length(o) == 0;
            public static object subSequence(object o, int a, int b) => o is java.lang.CharSequence c and not java.lang.StringBuilder ? c.subSequence(a, b) : JString.substring(Str(Nn(o)), a, b);
            public static string toString(object o) => Str(Nn(o));
            public static int compare(object a, object b) => JString.compareTo(Str(Nn(a)), Str(Nn(b)));
        }
        public static class JComparable
        {
            public static int compareTo(object a, object? b) => Cmp(Nn(a), b);
        }
        /// natural ordering (Comparable.compareTo) for shim values and translated Comparable classes
        public static int Cmp(object? a, object? b)
        {
            switch (Nn(a))
            {
                case string s: return JString.compareTo(s, (string)Nn(b)!);
                case int i: return i.CompareTo((int)Nn(b)!);
                case long l: return l.CompareTo((long)Nn(b)!);
                case double d: return JDouble.compare(d, (double)Nn(b)!);
                case float f: return JFloat.compare(f, (float)Nn(b)!);
                case char c: return c - (char)Nn(b)!;
                case short s: return s - (short)Nn(b)!;
                case sbyte s: return s - (sbyte)Nn(b)!;
                case bool x: return x == (bool)Nn(b)! ? 0 : x ? 1 : -1;
                case java.lang.Comparable c: return c.compareTo(b);
            }
            throw new java.lang.ClassCastException("class " + JClass.getName(a!.GetType()) + " cannot be cast to class java.lang.Comparable");
        }
        public static bool IsComparable(object? o) => o is string or int or long or double or float or char or short or sbyte or bool or java.lang.Comparable;

        /// instanceof / checkcast for Java types that .NET values implement only virtually (String is a CharSequence and Comparable, ...)
        public static bool InstOf(object? o, string javaName) => o is not null && javaName switch
        {
            "java/lang/Comparable" => IsComparable(o),
            "java/lang/reflect/Type" => o is Type or java.lang.reflect.ParameterizedType or java.lang.reflect.GenericArrayType or java.lang.reflect.WildcardType or java.lang.reflect.TypeVariable,
            "java/lang/reflect/GenericDeclaration" => o is Type or java.lang.reflect.Executable,
            "java/lang/reflect/AnnotatedElement" => o is Type or java.lang.reflect.AccessibleObject or java.lang.reflect.RecordComponent,
            "java/lang/CharSequence" => o is string or java.lang.StringBuilder or java.lang.StringBuffer or java.lang.CharSequence,
            "java/lang/Number" => o is int or long or double or float or short or sbyte or java.util.concurrent.atomic.AtomicInteger or java.util.concurrent.atomic.AtomicLong or JNumberBase,
            "java/io/Serializable" => o is string or int or long or double or float or char or short or sbyte or bool or java.io.Serializable or java.lang.Enum or java.lang.Throwable,
            _ => false,
        };
        // ------------------------------------------------------------------ SwitchBootstraps (JDK 21+ pattern / enum switch)
        public sealed class VLabel(string javaName) { public readonly string Name = javaName; }
        public sealed class PrimLabel(Type t) { public readonly Type T = t; }
        public sealed class EnumLabel(Type t, string name) { public readonly Type T = t; public readonly string Name = name; }
        static bool LabelMatch(object target, object label) => label switch
        {
            Type c => c == typeof(object) || c.IsInstanceOfType(target),
            VLabel v => InstOf(target, v.Name),
            PrimLabel p => p.T == typeof(int) ? target is int or short or sbyte or char : p.T == typeof(long) ? target is long or int or short or sbyte or char
                : p.T == typeof(double) ? target is double or float : p.T.IsInstanceOfType(target),
            int k => target switch { int i => i == k, long l => (int)l == k, short s => s == k, sbyte b => b == k, char c => c == k, _ => false },
            EnumLabel el => target is java.lang.Enum e && e.getDeclaringClass() == el.T && e.name() == el.Name,
            string s => target is string t && t == s,
            _ => Eq(label, target),
        };
        /// JDK: SwitchBootstraps.typeSwitch: first label index >= restart that matches; -1 for null; labels.length if none
        public static int TypeSwitch(object? target, int restart, object[] labels)
        {
            if (target is null) return -1;
            for (int i = restart; i < labels.Length; i++) if (LabelMatch(target, labels[i])) return i;
            return labels.Length;
        }
        /// JDK: SwitchBootstraps.enumSwitch: String labels are constant names of the selector's enum class
        public static int EnumSwitch(object? target, int restart, object[] labels)
        {
            if (target is null) return -1;
            var e = (java.lang.Enum)target;
            for (int i = restart; i < labels.Length; i++)
            {
                if (labels[i] is string n ? e.name() == n : LabelMatch(target, labels[i])) return i;
            }
            return labels.Length;
        }

        /// checkcast Integer / Long / ... (type test only, the value stays boxed)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static object? CheckBox<T>(object? o) where T : struct => o is null or T ? o : CheckType(o, typeof(T));
        public static object? CheckType(object? o, Type t) => o is null || t.IsInstanceOfType(o) ? o : throw new java.lang.ClassCastException(Exc.CastMessage(o.GetType().FullName!, t.FullName!));
        public static object? CheckCast(object? o, string javaName) => o is null || InstOf(o, javaName) ? o : throw new java.lang.ClassCastException(Exc.CastMessage(o.GetType().FullName!, javaName.Replace('/', '.')));

        public static partial class JString
        {
            /// JDK: java.lang.String.hashCode: s[0]*31^(n-1) + ... (string switch and HashMap order parity)
            public static readonly java.util.Comparator CASE_INSENSITIVE_ORDER = new java.util.Cmp.Fn((a, b) => compareToIgnoreCase((string)a!, (string)b!));
            public static int hashCode(string s)
            {
                // four characters per step: the multiplications no longer wait for each other
                int h = 0, i = 0, n = s.Length; var t = s.AsSpan();
                for (; n - i >= 4; i += 4) h = unchecked(923521 * h + 29791 * t[i] + 961 * t[i + 1] + 31 * t[i + 2] + t[i + 3]);
                for (; i < n; i++) h = unchecked(31 * h + t[i]);
                return h;
            }
            public static bool equals(string s, object? o) => Nn(s) is not null && o is string t && string.Equals(s, t, StringComparison.Ordinal);
            public static bool equalsIgnoreCase(string s, string? o) => Nn(s) is not null && o is not null && s.Length == o.Length && compareToIgnoreCase(s, o) == 0;
            public static bool contentEquals(string s, object? cs) => Nn(s) is not null && Str(Nn(cs)) == s;
            public static int compareTo(string s, string o) { Nn(s); Nn(o); int n = Math.Min(s.Length, o.Length); for (int i = 0; i < n; i++) if (s[i] != o[i]) return s[i] - o[i]; return s.Length - o.Length; }
            public static int compareTo(string s, object o) => compareTo(s, (string)o);
            /// JDK: String.CASE_INSENSITIVE_ORDER: per char toUpperCase then toLowerCase
            public static int compareToIgnoreCase(string s, string o)
            {
                Nn(s); Nn(o); int n = Math.Min(s.Length, o.Length);
                for (int i = 0; i < n; i++)
                {
                    char a = s[i], b = o[i];
                    if (a != b) { a = CaseMap.Up1(a); b = CaseMap.Up1(b); if (a != b) { a = CaseMap.Low1(a); b = CaseMap.Low1(b); if (a != b) return a - b; } }
                }
                return s.Length - o.Length;
            }
            public static int length(string s) => s.Length;
            public static char charAt(string s, int i) { CheckIndex(i, s.Length, true); return s[i]; }
            public static int codePointCount(string s, int b, int e) { if (b < 0 || e > s.Length || b > e) throw new java.lang.IndexOutOfBoundsException("Range [" + b + ", " + e + ") out of bounds for length " + s.Length); int n = e - b; for (int i = b; i < e - 1; i++) if (char.IsHighSurrogate(s[i]) && char.IsLowSurrogate(s[i + 1])) { n--; i++; } return n; }   // JDK: String.codePointCount
            public static int codePointAt(string s, int i) { CheckIndex(i, s.Length, true); return char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]) ? char.ConvertToUtf32(s[i], s[i + 1]) : s[i]; }
            public static bool isEmpty(string s) => s.Length == 0;
            public static bool isBlank(string s) => s.All(c => char.IsWhiteSpace(c));
            public static string toLowerCase(string s) => CaseMap.Lower(s, java.util.Locale.getDefault());
            public static string toUpperCase(string s) => CaseMap.Upper(s, java.util.Locale.getDefault());
            public static string toLowerCase(string s, object locale) => CaseMap.Lower(s, locale);
            public static string toUpperCase(string s, object locale) => CaseMap.Upper(s, locale);
            /// JDK: String.trim: strips chars <= ' '
            public static string trim(string s) { int a = 0, b = s.Length; while (a < b && s[a] <= ' ') a++; while (b > a && s[b - 1] <= ' ') b--; return a == 0 && b == s.Length ? s : s[a..b]; }
            public static string strip(string s) => s.Trim();
            public static string stripLeading(string s) => s.TrimStart();
            public static string stripTrailing(string s) => s.TrimEnd();
            public static bool startsWith(string s, string p) => s.StartsWith(p, StringComparison.Ordinal);
            public static bool startsWith(string s, string p, int off) => off >= 0 && off <= s.Length && s.AsSpan(off).StartsWith(p, StringComparison.Ordinal);
            public static bool endsWith(string s, string p) => s.EndsWith(p, StringComparison.Ordinal);
            public static bool contains(string s, object p) => s.Contains(Str(Nn(p)), StringComparison.Ordinal);
            public static int indexOf(string s, string p) => s.IndexOf(Nn(p) as string, StringComparison.Ordinal);
            public static int indexOf(string s, string p, int from) { from = Math.Max(0, from); return from > s.Length ? (p.Length == 0 ? s.Length : -1) : s.IndexOf(p, from, StringComparison.Ordinal); }
            public static int indexOf(string s, int ch) => indexOf(s, ch, 0);
            public static int indexOf(string s, int ch, int from) { from = Math.Max(0, from); if (from >= s.Length) return -1; return ch < 0x10000 ? s.IndexOf((char)ch, from) : s.IndexOf(char.ConvertFromUtf32(ch), from, StringComparison.Ordinal); }
            public static int lastIndexOf(string s, string p) => s.LastIndexOf(p, StringComparison.Ordinal) is var r && p.Length == 0 ? s.Length : r;
            public static int lastIndexOf(string s, string p, int from) { if (from < 0) return -1; int start = Math.Min(from, s.Length - p.Length); for (int i = start; i >= 0; i--) if (string.CompareOrdinal(s, i, p, 0, p.Length) == 0) return i; return -1; }
            public static int lastIndexOf(string s, int ch) => ch < 0x10000 ? s.LastIndexOf((char)ch) : s.LastIndexOf(char.ConvertFromUtf32(ch), StringComparison.Ordinal);
            public static int lastIndexOf(string s, int ch, int from) { if (from < 0) return -1; from = Math.Min(from, s.Length - 1); return from < 0 ? -1 : s.LastIndexOf((char)ch, from); }
            public static string substring(string s, int a) => substring(s, a, s.Length);
            public static string substring(string s, int a, int b) { Bounds(a, b, s.Length); return s.Substring(a, b - a); }
            public static object subSequence(string s, int a, int b) => substring(s, a, b);
            public static string replace(string s, char a, char b) => s.Replace(a, b);
            public static string replace(string s, object a, object b) { var x = Str(Nn(a)); var y = Str(Nn(b)); return x.Length == 0 ? InsertEverywhere(s, y) : s.Replace(x, y, StringComparison.Ordinal); }
            static string InsertEverywhere(string s, string y) { var sb = new StringBuilder(y); foreach (var c in s) sb.Append(c).Append(y); return sb.ToString(); }
            public static string concat(string s, string o) => s + Nn(o);
            public static string repeat(string s, int n) { if (n < 0) throw new java.lang.IllegalArgumentException("count is negative: " + n); return string.Concat(Enumerable.Repeat(s, n)); }
            public static string intern(string s) => string.Intern(s);
            public static char[] toCharArray(string s) => s.ToCharArray();
            // constructors (Translator binds 'new java/lang/String' to these): always a new object
            public static string _new() => "";   // NOTE: .NET has one empty string object (new String() == "" by reference)
            public static string _new(string s) => new string((s ?? throw new java.lang.NullPointerException()).AsSpan());
            public static string _new(char[] v) => new string(v ?? throw new java.lang.NullPointerException());
            public static string _new(char[] v, int off, int count) { if (v is null) throw new java.lang.NullPointerException(); if (off < 0 || count < 0 || off > v.Length - count) throw new java.lang.StringIndexOutOfBoundsException("offset " + off + ", count " + count + ", length " + v.Length); return new string(v, off, count); }
            public static string _new(sbyte[] b) => Utf8.GetString((byte[])(Array)(b ?? throw new java.lang.NullPointerException()));
            public static string _new(java.lang.StringBuilder sb) => sb.toString();
            public static sbyte[] getBytes(string s, java.nio.charset.Charset cs) => Encode(s, ((java.nio.charset.Charset)Nn(cs)!).E);
            public static sbyte[] getBytes(string s, string cs) => Encode(s, java.io.Streams.Enc((string)Nn(cs)!));
            static sbyte[] Encode(string s, Encoding e) => e is UTF8Encoding ? getBytes(s) : SB(e.GetBytes(s))!;   // UTF-8: '?' for an unpaired surrogate
            public static string _new(sbyte[] b, java.nio.charset.Charset cs) => ((java.nio.charset.Charset)Nn(cs)!).E.GetString((byte[])(Array)(sbyte[])Nn(b)!);
            public static string _new(sbyte[] b, string cs) => java.io.Streams.Enc((string)Nn(cs)!).GetString((byte[])(Array)(sbyte[])Nn(b)!);
            public static sbyte[] getBytes(string s) { var b = new sbyte[Utf8.GetByteCount(s)]; Utf8.GetBytes(s, System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.AsSpan())); return b; }
            /// Java encodes an unpaired surrogate as '?'
            static readonly Encoding Utf8 = Encoding.GetEncoding(65001, new EncoderReplacementFallback("?"), new DecoderReplacementFallback("\uFFFD"));
            public static bool matches(string s, string regex) => JRegex.Matches(regex, s);
            public static string replaceAll(string s, string regex, string repl) => JRegex.ReplaceAll(regex, s, repl);
            public static string replaceFirst(string s, string regex, string repl) => JRegex.ReplaceFirst(regex, s, repl);
            public static string[] split(string s, string regex) => split(s, regex, 0);
            public static string[] split(string s, string regex, int limit) => JRegex.Split(regex, s, limit);
            public static bool regionMatches(string s, int to, string o, int oo, int len) => regionMatches(s, false, to, o, oo, len);
            public static bool regionMatches(string s, bool ic, int to, string o, int oo, int len)
            {
                if (oo < 0 || to < 0 || to > (long)s.Length - len || oo > (long)o.Length - len) return false;
                if (len <= 0) return true;
                return ic ? compareToIgnoreCase(s.Substring(to, len), o.Substring(oo, len)) == 0 : string.CompareOrdinal(s, to, o, oo, len) == 0;
            }
            public static string toString(string s) => Nn(s) as string ?? "";
            public static string valueOf(object? o) => Str(o);
            public static string valueOf(int i) => i.ToString(CultureInfo.InvariantCulture);
            public static string valueOf(long l) => l.ToString(CultureInfo.InvariantCulture);
            public static string valueOf(bool b) => b ? "true" : "false";
            public static string valueOf(char c) => c.ToString();
            public static string valueOf(double d) => JDouble.toString(d);
            public static string valueOf(float f) => JFloat.toString(f);
            public static string valueOf(char[] c) => new(c);
            public static string valueOf(char[] c, int off, int n) => new(c, off, n);
            public static string copyValueOf(char[] c) => new(c);
            public static string format(string fmt, object?[] args) => JFormat.Format(fmt, args);
            public static string format(object? locale, string fmt, object?[] args) => JFormat.Format((java.util.Locale?)locale, fmt, args);
            public static string formatted(string fmt, object?[] args) => JFormat.Format(fmt, args);
            public static string join(object? sep, object?[] parts) => string.Join(Str(Nn(sep)), parts.Select(Str));
            public static string join(object? sep, java.lang.Iterable parts) { var sb = new StringBuilder(); var it = parts.iterator(); bool first = true; while (it.hasNext()) { if (!first) sb.Append(Str(sep)); first = false; sb.Append(Str(it.next())); } return sb.ToString(); }
            public static java.util.stream.IntStream chars(string s) => new(s.Select(c => (int)c));
        }

        public static partial class JInteger
        {
            public static readonly Type TYPE = typeof(Refl.PInt);   // primitive class (int.class)
            public const int MAX_VALUE = int.MaxValue, MIN_VALUE = int.MinValue, SIZE = 32, BYTES = 4;
            /// JDK: Integer.valueOf: IntegerCache -128..127 (so == on small boxed values is true, as on the JVM)
            static readonly object[] Cache = Enumerable.Range(-128, 256).Select(i => (object)i).ToArray();
            public static object valueOf(int i) => (uint)(i + 128) < 256u ? Cache[i + 128] : i;
            public static object valueOf(string s) => parseInt(s);
            public static object valueOf(string s, int radix) => parseInt(s, radix);
            public static int intValue(object o) => o is int i ? i : JNumber.intValue(o);
            public static long longValue(object o) => o is int i ? i : JNumber.longValue(o);
            public static double doubleValue(object o) => o is int i ? i : JNumber.doubleValue(o);
            public static float floatValue(object o) => JNumber.floatValue(o);
            public static int sum(int a, int b) => unchecked(a + b);
            public static int max(int a, int b) => Math.Max(a, b);
            public static int min(int a, int b) => Math.Min(a, b);
            public static int signum(int a) => Math.Sign(a);
            public static int abs(int a) => a == int.MinValue ? a : Math.Abs(a);
            public static int bitCount(int a) => BitOperations.PopCount((uint)a);
            public static int numberOfLeadingZeros(int a) => BitOperations.LeadingZeroCount((uint)a);
            public static int numberOfTrailingZeros(int a) => a == 0 ? 32 : BitOperations.TrailingZeroCount(a);
            public static int highestOneBit(int a) => a == 0 ? 0 : (int)(0x80000000u >> BitOperations.LeadingZeroCount((uint)a));
            public static int lowestOneBit(int a) => a & -a;
            public static int rotateLeft(int a, int d) => (int)BitOperations.RotateLeft((uint)a, d & 31);
            public static int rotateRight(int a, int d) => (int)BitOperations.RotateRight((uint)a, d & 31);
            public static int reverse(int a) { uint v = (uint)a, r = 0; for (int i = 0; i < 32; i++) { r = (r << 1) | (v & 1); v >>= 1; } return (int)r; }
            public static int reverseBytes(int a) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(a);
            public static int compareUnsigned(int a, int b) => ((uint)a).CompareTo((uint)b);
            public static int divideUnsigned(int a, int b) => (int)((uint)a / (uint)b);
            public static int remainderUnsigned(int a, int b) => (int)((uint)a % (uint)b);
            public static long toUnsignedLong(int a) => (uint)a;
            public static string toUnsignedString(int a) => ((uint)a).ToString(CultureInfo.InvariantCulture);
            public static int parseInt(string s) => parseInt(s, 10);
            /// JDK: Integer.parseInt: optional sign, Character.digit digits, overflow -> NumberFormatException
            public static int parseInt(string? s, int radix)
            {
                if (s is null) throw new java.lang.NumberFormatException("Cannot parse null string: null");
                long v = JLong.ParseCore(s, radix, int.MinValue, int.MaxValue);
                return (int)v;
            }
            public static int parseUnsignedInt(string s) => parseUnsignedInt(s, 10);
            public static int parseUnsignedInt(string s, int radix) { long v = JLong.ParseCore(s, radix, 0, uint.MaxValue); return (int)(uint)v; }
            public static object decode(string s) => (int)JLong.DecodeCore(s, int.MinValue, int.MaxValue);
            public static string toString(int i) => i.ToString(CultureInfo.InvariantCulture);
            public static string toString(int i, int radix) => JLong.toString(i, radix);
            public static string toString(object o) => Str(Nn(o));
            public static string toHexString(int i) => ((uint)i).ToString("x");
            public static string toBinaryString(int i) => Convert.ToString(i, 2);
            public static string toOctalString(int i) => Convert.ToString(i, 8);
            public static int hashCode(int i) => i;
            public static int hashCode(object o) => intValue(o);
            public static bool equals(object o, object? p) => p is int q && q == (int)Nn(o)!;
            public static int compare(int a, int b) => a.CompareTo(b);
            public static int compareTo(object a, object b) => ((int)Nn(a)!).CompareTo((int)Nn(b)!);
            public static object getInteger(string s) => null!;
        }
        public static partial class JLong
        {
            public static readonly Type TYPE = typeof(Refl.PLong);   // primitive class (int.class)
            public const long MAX_VALUE = long.MaxValue, MIN_VALUE = long.MinValue;
            public const int SIZE = 64, BYTES = 8;
            static readonly object[] Cache = Enumerable.Range(-128, 256).Select(i => (object)(long)i).ToArray();
            public static object valueOf(long l) => (ulong)(l + 128) < 256ul ? Cache[l + 128] : l;
            public static object valueOf(string s) => parseLong(s);
            public static long longValue(object o) => o is long l ? l : JNumber.longValue(o);
            public static int intValue(object o) => JNumber.intValue(o);
            public static double doubleValue(object o) => JNumber.doubleValue(o);
            public static float floatValue(object o) => JNumber.floatValue(o);
            public static long sum(long a, long b) => unchecked(a + b);
            public static long max(long a, long b) => Math.Max(a, b);
            public static long min(long a, long b) => Math.Min(a, b);
            public static int signum(long a) => Math.Sign(a);
            public static long abs(long a) => a == long.MinValue ? a : Math.Abs(a);
            public static int compare(long a, long b) => a.CompareTo(b);
            public static int compareTo(object a, object b) => ((long)Nn(a)!).CompareTo((long)Nn(b)!);
            public static int compareUnsigned(long a, long b) => ((ulong)a).CompareTo((ulong)b);
            public static int bitCount(long a) => BitOperations.PopCount((ulong)a);
            public static int numberOfLeadingZeros(long a) => BitOperations.LeadingZeroCount((ulong)a);
            public static int numberOfTrailingZeros(long a) => a == 0 ? 64 : BitOperations.TrailingZeroCount(a);
            public static long highestOneBit(long a) => a == 0 ? 0 : (long)(0x8000000000000000ul >> BitOperations.LeadingZeroCount((ulong)a));
            public static long lowestOneBit(long a) => a & -a;
            public static long rotateLeft(long a, int d) => (long)BitOperations.RotateLeft((ulong)a, d & 63);
            public static long rotateRight(long a, int d) => (long)BitOperations.RotateRight((ulong)a, d & 63);
            public static long reverseBytes(long a) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(a);
            public static int hashCode(long l) => (int)(l ^ (long)((ulong)l >> 32));
            public static int hashCode(object o) => hashCode((long)Nn(o)!);
            public static bool equals(object o, object? p) => p is long q && q == (long)Nn(o)!;
            public static string toString(long l) => l.ToString(CultureInfo.InvariantCulture);
            public static string toString(object o) => Str(Nn(o));
            public static string toString(long l, int radix)
            {
                if (radix < 2 || radix > 36) radix = 10;
                if (radix == 10) return l.ToString(CultureInfo.InvariantCulture);
                if (l == 0) return "0";
                var sb = new StringBuilder(); bool neg = l < 0; var v = BigInteger.Abs(l);
                while (v > 0) { int d = (int)(v % radix); sb.Insert(0, (char)(d < 10 ? '0' + d : 'a' + d - 10)); v /= radix; }
                return (neg ? "-" : "") + sb;
            }
            public static string toHexString(long l) => ((ulong)l).ToString("x");
            public static string toBinaryString(long l) => Convert.ToString(l, 2);
            public static string toOctalString(long l) => Convert.ToString(l, 8);
            public static string toUnsignedString(long l) => ((ulong)l).ToString(CultureInfo.InvariantCulture);
            public static long parseLong(string s) => parseLong(s, 10);
            public static long parseLong(string? s, int radix)
            {
                if (s is null) throw new java.lang.NumberFormatException("Cannot parse null string: null");
                return (long)ParseCore(s, radix, long.MinValue, long.MaxValue);
            }
            public static object decode(string s) => (long)DecodeCore(s, long.MinValue, long.MaxValue);
            /// JDK: Integer/Long.parseInt core: sign, Character.digit(c, radix) >= 0 for every char, range check
            internal static long ParseCore(string s, int radix, long min, long max)
            {
                if (radix < 2) throw new java.lang.NumberFormatException("radix " + radix + " less than Character.MIN_RADIX");
                if (radix > 36) throw new java.lang.NumberFormatException("radix " + radix + " greater than Character.MAX_RADIX");
                int i = 0, n = s.Length; bool neg = false;
                if (n == 0) throw java.lang.NumberFormatException.forInputString(s, radix);
                if (s[0] is '-' or '+') { neg = s[0] == '-'; i = 1; if (n == 1) throw java.lang.NumberFormatException.forInputString(s, radix); }
                ulong limit = neg ? unchecked(0UL - (ulong)min) : (ulong)max, v = 0, r = (ulong)radix;
                for (; i < n; i++)
                {
                    int c = s[i] - '0', d = (uint)c < 10u && c < radix ? c : JCharacter.digit(s[i], radix);
                    if (d < 0) throw java.lang.NumberFormatException.forInputString(s, radix);
                    // v <= limit <= 2^63 here; only values beyond 2^58 can wrap around (radix up to 36)
                    if (v >= 1UL << 58 && v > (ulong.MaxValue - (ulong)d) / r) throw java.lang.NumberFormatException.forInputString(s, radix);
                    v = v * r + (ulong)d;
                    if (v > limit) throw java.lang.NumberFormatException.forInputString(s, radix);
                }
                return neg ? unchecked((long)(0UL - v)) : (long)v;
            }
            internal static long DecodeCore(string s, long min, long max)
            {
                if (s.Length == 0) throw new java.lang.NumberFormatException("Zero length string");
                int i = 0; bool neg = false;
                if (s[0] is '-' or '+') { neg = s[0] == '-'; i++; }
                int radix = 10;
                if (string.CompareOrdinal(s, i, "0x", 0, 2) == 0 || string.CompareOrdinal(s, i, "0X", 0, 2) == 0) { radix = 16; i += 2; }
                else if (string.CompareOrdinal(s, i, "#", 0, 1) == 0) { radix = 16; i++; }
                else if (string.CompareOrdinal(s, i, "0", 0, 1) == 0 && s.Length > 1 + i) { radix = 8; i++; }
                var body = s[i..];
                if (body.StartsWith('-') || body.StartsWith('+')) throw new java.lang.NumberFormatException("Sign character in wrong position");
                return ParseCore((neg ? "-" : "") + body, radix, min, max);
            }
        }
        public static partial class JShort
        {
            public static readonly Type TYPE = typeof(Refl.PShort);   // primitive class (int.class)
            public const short MAX_VALUE = short.MaxValue, MIN_VALUE = short.MinValue;
            static readonly object[] Cache = Enumerable.Range(-128, 256).Select(i => (object)(short)i).ToArray();
            public static object valueOf(short s) => (uint)(s + 128) < 256u ? Cache[s + 128] : s;
            public static short shortValue(object o) => JNumber.shortValue(o);
            public static int intValue(object o) => JNumber.intValue(o);
            public static short parseShort(string s) { int v = JInteger.parseInt(s); if (v < short.MinValue || v > short.MaxValue) throw new java.lang.NumberFormatException("Value out of range. Value:\"" + s + "\" Radix:10"); return (short)v; }
            public static int hashCode(short s) => s;
            public static string toString(short s) => s.ToString(CultureInfo.InvariantCulture);
            public static int compare(short a, short b) => a - b;
        }
        public static partial class JByte
        {
            public static readonly Type TYPE = typeof(Refl.PByte);   // primitive class (int.class)
            public const sbyte MAX_VALUE = sbyte.MaxValue, MIN_VALUE = sbyte.MinValue;
            static readonly object[] Cache = Enumerable.Range(-128, 256).Select(i => (object)(sbyte)i).ToArray();
            public static object valueOf(sbyte s) => Cache[s + 128];
            public static sbyte byteValue(object o) => JNumber.byteValue(o);
            public static int intValue(object o) => JNumber.intValue(o);
            public static sbyte parseByte(string s) { int v = JInteger.parseInt(s); if (v < sbyte.MinValue || v > sbyte.MaxValue) throw new java.lang.NumberFormatException("Value out of range. Value:\"" + s + "\" Radix:10"); return (sbyte)v; }
            public static int toUnsignedInt(sbyte b) => (byte)b;
            public static int hashCode(sbyte s) => s;
            public static string toString(sbyte s) => s.ToString(CultureInfo.InvariantCulture);
            public static int compare(sbyte a, sbyte b) => a - b;
        }
        public static partial class JBoolean
        {
            public static readonly Type TYPE = typeof(Refl.PBoolean);   // primitive class (int.class)
            public static readonly object TRUE = true, FALSE = false;
            public static object valueOf(bool b) => b ? TRUE : FALSE;
            public static object valueOf(string? s) => parseBoolean(s) ? TRUE : FALSE;
            public static bool booleanValue(object o) => (bool)Nn(o)!;
            public static bool parseBoolean(string? s) => s is not null && s.Equals("true", StringComparison.OrdinalIgnoreCase);
            public static string toString(bool b) => b ? "true" : "false";
            public static string toString(object o) => Str(Nn(o));
            public static int hashCode(bool b) => b ? 1231 : 1237;
            public static int hashCode(object o) => Hash(Nn(o));
            public static bool equals(object o, object? p) => p is bool q && q == (bool)Nn(o)!;
            public static int compare(bool a, bool b) => a == b ? 0 : a ? 1 : -1;
            public static bool logicalAnd(bool a, bool b) => a && b;
            public static bool logicalOr(bool a, bool b) => a || b;
            public static bool logicalXor(bool a, bool b) => a ^ b;
        }
        public static partial class JCharacter
        {
            public static readonly Type TYPE = typeof(Refl.PChar);   // primitive class (int.class)
            public const char MIN_VALUE = '\0', MAX_VALUE = '\uffff';
            static readonly object[] Cache = Enumerable.Range(0, 128).Select(i => (object)(char)i).ToArray();
            public static object valueOf(char c) => c < 128 ? Cache[c] : c;
            public static char charValue(object o) => (char)Nn(o)!;
            public static bool isDigit(char c) => char.IsDigit(c);
            public static bool isDigit(int c) => c < 0x10000 ? char.IsDigit((char)c) : CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber;
            public static bool isLetter(char c) => char.IsLetter(c);
            public static bool isLetterOrDigit(char c) => char.IsLetterOrDigit(c);
            public static bool isAlphabetic(int c) => c < 0x10000 ? char.IsLetter((char)c) || CharUnicodeInfo.GetUnicodeCategory((char)c) == UnicodeCategory.LetterNumber : true;
            public static bool isUpperCase(char c) => CaseMap.IsUp(c);
            public static bool isLowerCase(char c) => CaseMap.IsLow(c);
            /// JDK: Character.isWhitespace: space separators except no-break spaces, plus \t \n \u000B \f \r \u001C-\u001F
            public static bool isWhitespace(char c) => c < 128 ? c is ' ' or >= '\t' and <= '\r' or >= '\u001C' and <= '\u001F' : WideSpace(c);
            static bool WideSpace(char c) => c is '\t' or '\n' or '\u000B' or '\f' or '\r' or '\u001C' or '\u001D' or '\u001E' or '\u001F'
                || (CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator && c is not '\u00A0' and not '\u2007' and not '\u202F');
            public static bool isWhitespace(int c) => c < 0x10000 && isWhitespace((char)c);
            public static bool isSpaceChar(char c) => CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
            public static char toUpperCase(char c) => CaseMap.Up1(c);
            public static char toLowerCase(char c) => CaseMap.Low1(c);
            public static int toUpperCase(int c) => (uint)c < 0x10000 ? CaseMap.Up1((char)c) : Rune.IsValid(c) ? Rune.ToUpperInvariant(new Rune(c)).Value : c;
            public static int toLowerCase(int c) => (uint)c < 0x10000 ? CaseMap.Low1((char)c) : Rune.IsValid(c) ? Rune.ToLowerInvariant(new Rune(c)).Value : c;
            public static string toString(char c) => c.ToString();
            public static string toString(int cp) => char.ConvertFromUtf32(cp);
            public static string toString(object o) => Str(Nn(o));
            public static int hashCode(char c) => c;
            public static int hashCode(object o) => Hash(Nn(o));
            public static bool equals(object o, object? p) => p is char q && q == (char)Nn(o)!;
            public static int compare(char a, char b) => a - b;
            public static int getNumericValue(char c) => digit(c, 36);
            public static bool isSurrogate(char c) => char.IsSurrogate(c);
            public static bool isHighSurrogate(char c) => char.IsHighSurrogate(c);
            public static bool isLowSurrogate(char c) => char.IsLowSurrogate(c);
            public static int charCount(int cp) => cp >= 0x10000 ? 2 : 1;
            public static char forDigit(int d, int radix) => d < 0 || d >= radix || radix < 2 || radix > 36 ? '\0' : (char)(d < 10 ? '0' + d : 'a' - 10 + d);
            /// JDK: Character.digit: Unicode decimal digits, ASCII/fullwidth Latin letters
            public static int digit(char c, int radix)
            {
                if (radix < 2 || radix > 36) return -1;
                int v = -1;
                if (c >= '0' && c <= '9') v = c - '0';
                else if (c >= 'a' && c <= 'z') v = c - 'a' + 10;
                else if (c >= 'A' && c <= 'Z') v = c - 'A' + 10;
                else if (c >= '\uFF21' && c <= '\uFF3A') v = c - '\uFF21' + 10;
                else if (c >= '\uFF41' && c <= '\uFF5A') v = c - '\uFF41' + 10;
                else if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber) v = CharUnicodeInfo.GetDecimalDigitValue(c);
                return v < radix ? v : -1;
            }
            public static int digit(int c, int radix) => c < 0x10000 ? digit((char)c, radix) : -1;
        }
        public static class JMath
        {
            public const double PI = Math.PI, E = Math.E;
            public static int abs(int a) => a == int.MinValue ? a : Math.Abs(a);
            public static long abs(long a) => a == long.MinValue ? a : Math.Abs(a);
            public static double abs(double a) => Math.Abs(a);
            public static float abs(float a) => Math.Abs(a);
            public static int max(int a, int b) => Math.Max(a, b);
            public static long max(long a, long b) => Math.Max(a, b);
            public static double max(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? double.NaN : Math.Max(a, b);
            public static float max(float a, float b) => float.IsNaN(a) || float.IsNaN(b) ? float.NaN : Math.Max(a, b);
            public static int min(int a, int b) => Math.Min(a, b);
            public static long min(long a, long b) => Math.Min(a, b);
            public static double min(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? double.NaN : Math.Min(a, b);
            public static float min(float a, float b) => float.IsNaN(a) || float.IsNaN(b) ? float.NaN : Math.Min(a, b);
            public static double sqrt(double a) => Math.Sqrt(a);
            /// NOTE: .NET Cbrt plus a neighbour correction (Java's StrictMath.cbrt is fdlibm, < 0.667 ulp; perfect cubes are exact)
            public static double cbrt(double a)
            {
                double r = Math.Cbrt(a);
                if (!double.IsFinite(r) || r == 0) return r;
                double best = r, err = double.MaxValue;
                foreach (var c in new[] { Math.BitDecrement(r), r, Math.BitIncrement(r) })
                {
                    double e = Math.Abs(Math.FusedMultiplyAdd(c * c, c, -a));
                    if (e < err) { err = e; best = c; }
                }
                return best;
            }
            public static double floor(double a) => Math.Floor(a);
            public static double ceil(double a) => Math.Ceiling(a);
            public static double rint(double a) => Math.Round(a, MidpointRounding.ToEven);
            /// JDK: Math.round: floor(a + 0.5) with exact handling (ties toward positive infinity), saturating
            public static long round(double a) => double.IsNaN(a) ? 0 : Ops.d2l(Math.Floor(a) + (a - Math.Floor(a) >= 0.5 ? 1 : 0));
            public static int round(float a) => float.IsNaN(a) ? 0 : Ops.f2i((float)(Math.Floor(a) + (a - Math.Floor(a) >= 0.5 ? 1 : 0)));
            public static double pow(double a, double b) => Math.Pow(a, b);
            public static double exp(double a) => Math.Exp(a);
            public static double log(double a) => Math.Log(a);
            public static double log10(double a) => Math.Log10(a);
            public static double sin(double a) => Math.Sin(a);
            public static double cos(double a) => Math.Cos(a);
            public static double tan(double a) => Math.Tan(a);
            public static double asin(double a) => Math.Asin(a);
            public static double acos(double a) => Math.Acos(a);
            public static double atan(double a) => Math.Atan(a);
            public static double atan2(double a, double b) => Math.Atan2(a, b);
            public static double hypot(double a, double b) => Math.Sqrt(a * a + b * b);
            public static double signum(double a) => double.IsNaN(a) || a == 0 ? a : Math.Sign(a);
            public static float signum(float a) => float.IsNaN(a) || a == 0 ? a : Math.Sign(a);
            public static double toRadians(double a) => a * 0.017453292519943295;
            public static double toDegrees(double a) => a * 57.29577951308232;
            public static double random() => Random.Shared.NextDouble();
            public static int floorDiv(int a, int b) { int q = Ops.idiv(a, b); if ((a ^ b) < 0 && q * b != a) q--; return q; }
            public static long floorDiv(long a, long b) { long q = Ops.ldiv(a, b); if ((a ^ b) < 0 && q * b != a) q--; return q; }
            public static int floorMod(int a, int b) { int m = Ops.irem(a, b); if ((m ^ b) < 0 && m != 0) m += b; return m; }
            public static long floorMod(long a, long b) { long m = Ops.lrem(a, b); if ((m ^ b) < 0 && m != 0) m += b; return m; }
            public static int floorMod(long a, int b) => (int)floorMod(a, (long)b);
            public static int addExact(int a, int b) { int r = unchecked(a + b); if (((a ^ r) & (b ^ r)) < 0) throw new java.lang.ArithmeticException("integer overflow"); return r; }
            public static long addExact(long a, long b) { long r = unchecked(a + b); if (((a ^ r) & (b ^ r)) < 0) throw new java.lang.ArithmeticException("long overflow"); return r; }
            public static int subtractExact(int a, int b) { int r = unchecked(a - b); if (((a ^ b) & (a ^ r)) < 0) throw new java.lang.ArithmeticException("integer overflow"); return r; }
            public static long subtractExact(long a, long b) { long r = unchecked(a - b); if (((a ^ b) & (a ^ r)) < 0) throw new java.lang.ArithmeticException("long overflow"); return r; }
            public static int multiplyExact(int a, int b) { long r = (long)a * b; if ((int)r != r) throw new java.lang.ArithmeticException("integer overflow"); return (int)r; }
            public static long multiplyExact(long a, long b) { try { return checked(a * b); } catch (OverflowException) { throw new java.lang.ArithmeticException("long overflow"); } }
            public static int toIntExact(long a) => (int)a == a ? (int)a : throw new java.lang.ArithmeticException("integer overflow");
            public static int negateExact(int a) => a == int.MinValue ? throw new java.lang.ArithmeticException("integer overflow") : -a;
            public static int clamp(long v, int lo, int hi) { if (lo > hi) throw new java.lang.IllegalArgumentException(lo + " > " + hi); return (int)Math.Min(hi, Math.Max(v, lo)); }
            public static long clamp(long v, long lo, long hi) { if (lo > hi) throw new java.lang.IllegalArgumentException(lo + " > " + hi); return Math.Min(hi, Math.Max(v, lo)); }
            public static double clamp(double v, double lo, double hi) => Math.Min(hi, Math.Max(v, lo));
            public static float clamp(float v, float lo, float hi) => Math.Min(hi, Math.Max(v, lo));
        }
        public static class JSystem
        {
            public static readonly java.io.PrintStream @out = new(Console.Out), err = new(Console.Error);
            /// System.exit: flushes System.out/err and ends the process (shutdown hooks are not modelled)
            public static void exit(int status) { Console.Out.Flush(); Console.Error.Flush(); Environment.Exit(status); }
            public static long currentTimeMillis() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            public static long nanoTime() => (long)(System.Diagnostics.Stopwatch.GetTimestamp() * (1_000_000_000.0 / System.Diagnostics.Stopwatch.Frequency));
            public static void arraycopy(object src, int sp, object dst, int dp, int n)
            {
                var a = (Array)Nn(src)!; var b = (Array)Nn(dst)!;
                if (sp < 0 || dp < 0 || n < 0 || sp + n > a.Length || dp + n > b.Length)
                    throw new java.lang.ArrayIndexOutOfBoundsException("arraycopy: last " + (sp < 0 || sp + n > a.Length ? "source index " + (sp + n) + " out of bounds for length " + a.Length : "destination index " + (dp + n) + " out of bounds for length " + b.Length));
                Array.Copy(a, sp, b, dp, n);
            }
            public static int identityHashCode(object? o) => o is null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
            /// "\r\n" on Windows, else "\n", as on the JVM; J2NET_LINE_SEPARATOR=lf or crlf overrides it (like -Dline.separator)
            public static string lineSeparator() => NL;
            internal static readonly string NL = Environment.GetEnvironmentVariable("J2NET_LINE_SEPARATOR")?.ToLowerInvariant() switch { "lf" => "\n", "crlf" => "\r\n", _ => Environment.NewLine };
            public static string? getProperty(string k) => k switch { "line.separator" => NL, "java.version" => "25", "file.separator" => "/", _ => null };
            public static string? getProperty(string k, string d) => getProperty(k) ?? d;
            public static string? getenv(string k) => null;
            public static java.util.Map getenv() => java.util.Map.of();   // no environment (consistent with getenv(String) == null)
            public static void gc() { }   // 
        }
        public static class JObjects
        {
            public static object requireNonNull(object? o) => o ?? throw new java.lang.NullPointerException();
            public static object requireNonNull(object? o, string? msg) => o ?? throw new java.lang.NullPointerException(msg);
            public static object requireNonNull(object? o, java.util.function.Supplier s) => o ?? throw new java.lang.NullPointerException(s is null ? null : (string?)s.get());
            public static object? requireNonNullElse(object? o, object? d) => o ?? Nn(d, "defaultObj");
            public static object? requireNonNullElseGet(object? o, java.util.function.Supplier s) => o ?? Nn(Nn(s, "supplier") is java.util.function.Supplier x ? x.get() : null, "supplier.get()");
            public static bool equals(object? a, object? b) => Eq(a, b);
            public static int hashCode(object? o) => Hash(o);
            public static int hash(object?[] v) { if (v is null) return 0; int h = 1; foreach (var x in v) h = unchecked(31 * h + Hash(x)); return h; }
            public static string toString(object? o) => Str(o);
            public static string toString(object? o, string d) => o is null ? d : Str(o);
            public static bool isNull(object? o) => o is null;
            public static bool nonNull(object? o) => o is not null;
            public static int compare(object? a, object? b, java.util.Comparator c) => ReferenceEquals(a, b) ? 0 : c.compare(a, b);
            public static int checkIndex(int i, int len) { CheckIndex(i, len); return i; }
        }

        /// JVM arithmetic semantics that differ from IL
        public static class Ops
        {
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int idiv(int a, int b) => b == 0 ? DivZero() : b == -1 ? unchecked(-a) : a / b;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int irem(int a, int b) => b == 0 ? DivZero() : b == -1 ? 0 : a % b;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static long ldiv(long a, long b) => b == 0 ? DivZero() : b == -1 ? unchecked(-a) : a / b;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static long lrem(long a, long b) => b == 0 ? DivZero() : b == -1 ? 0 : a % b;
            static int DivZero() => throw new java.lang.ArithmeticException("/ by zero");
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int lcmp(long a, long b) => a < b ? -1 : a > b ? 1 : 0;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int fcmpl(float a, float b) => float.IsNaN(a) || float.IsNaN(b) ? -1 : a < b ? -1 : a > b ? 1 : 0;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int fcmpg(float a, float b) => float.IsNaN(a) || float.IsNaN(b) ? 1 : a < b ? -1 : a > b ? 1 : 0;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int dcmpl(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? -1 : a < b ? -1 : a > b ? 1 : 0;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int dcmpg(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? 1 : a < b ? -1 : a > b ? 1 : 0;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int d2i(double d) => Math.Abs(d) < 2147483648.0 ? (int)d : double.IsNaN(d) ? 0 : d > 0 ? int.MaxValue : int.MinValue;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static long d2l(double d) => Math.Abs(d) < 9223372036854775808.0 ? (long)d : double.IsNaN(d) ? 0 : d > 0 ? long.MaxValue : long.MinValue;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int f2i(float f) => d2i(f);
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static long f2l(float f) => d2l(f);
            public static java.lang.Throwable npe() => new java.lang.NullPointerException();
            public static void monitorEnter(object o) => System.Threading.Monitor.Enter(Nn(o)!);
            public static void monitorExit(object o)
            {
                try { System.Threading.Monitor.Exit(Nn(o)!); }
                catch (System.Threading.SynchronizationLockException) { throw new java.lang.IllegalMonitorStateException(); }
            }
            /// Java array index check (message of jdk.internal.util.Preconditions.outOfBounds for xaload/xastore)
[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            public static int chkIdx(int len, int i) { if ((uint)i >= (uint)len) ThrowIdx(len, i); return i; }
            static void ThrowIdx(int len, int i) => throw new java.lang.ArrayIndexOutOfBoundsException("Index " + i + " out of bounds for length " + len);
            // Stack probe of methods that may recurse. .NET's own check costs a call into the runtime each time; its answer is kept: when it
            // says yes at some depth, 32 KB more (32-bit: 16) are certainly free, so deeper frames down to there compare an address only.
            // Mono's interpreter keeps locals elsewhere, so only CoreCLR and native AOT take the short way.
            [ThreadStatic] static nuint _deepest;   // ~(lowest address known to be good); 0 = not asked yet on this thread
#if NET8_0_OR_GREATER
            static readonly bool _coreClr = Type.GetType("Mono.RuntimeStructs") is null && !System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription.Contains("Mono") && !OperatingSystem.IsBrowser() && !OperatingSystem.IsWasi() && !OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS() && !OperatingSystem.IsTvOS();
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining), System.Runtime.CompilerServices.SkipLocalsInit]
            public static unsafe void probe() { byte b; if (~(nuint)(&b) > _deepest) AskStack((nuint)(&b)); }
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            static void AskStack(nuint at)
            {
                System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();   // at least 128 KB left (32-bit: 64)
                if (_coreClr) _deepest = ~(at - (nuint)(IntPtr.Size == 8 ? 32768 : 16384));
            }
#else
            public static void probe() => System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
#endif
            /// aastore: bounds check + Java ArrayStoreException message (class of the stored value)
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static void aastore(object?[] a, int i, object? v)
            {
                chkIdx(a.Length, i);
                if (a.GetType() == typeof(object[])) a[i] = v; else aastoreTyped(a, i, v);
            }
            static void aastoreTyped(object?[] a, int i, object? v)
            {
                try { a[i] = v; }
                catch (ArrayTypeMismatchException) { throw new java.lang.ArrayStoreException(JClass.getName(v!.GetType())); }
            }
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static int chkSize(int n) => n >= 0 ? n : NegSize(n);
            static int NegSize(int n) => throw new java.lang.NegativeArraySizeException(n.ToString(CultureInfo.InvariantCulture));
            /// multianewarray: Java arrays of arrays are .NET jagged arrays; dims beyond the given counts stay null
            public static object multiNew(Type arrayType, int[] dims)
            {
                foreach (var d in dims) chkSize(d);
                return Make(arrayType, dims, 0);
                static object Make(Type t, int[] dims, int k)
                {
                    var et = t.GetElementType()!; var a = Array.CreateInstance(et, dims[k]);
                    if (k + 1 < dims.Length) for (int i = 0; i < dims[k]; i++) a.SetValue(Make(et, dims, k + 1), i);
                    return a;
                }
            }
            /// array.clone() (shallow, like Java)
            public static object arrClone(object a) => ((Array)Nn(a)!).Clone();
        }

        /// JDK: java.lang.invoke.StringConcatFactory recipe: \u0001 = next argument, \u0002 = next constant
        public static string Concat(string recipe, object?[] args, object?[] consts)
        {
            var sb = new StringBuilder(recipe.Length + 16 * args.Length);
            int ai = 0, ci = 0;
            foreach (var ch in recipe)
            {
                if (ch == '\u0001') sb.Append(Str(args[ai++]));
                else if (ch == '\u0002') sb.Append(Str(consts[ci++]));
                else sb.Append(ch);
            }
            return sb.ToString();
        }
        /// StringConcatFactory.makeConcat (no recipe): all arguments
        public static string ConcatAll(object?[] args) => string.Concat(args.Select(Str));

        /// JDK: java.lang.runtime.ObjectMethods: Name[a=1, b=x]; hashCode = 31 * h + hash(c) over the components
        public static string RecordToString(string simpleName, string names, object?[] vals)
        {
            var n = names.Length == 0 ? Array.Empty<string>() : names.Split(';');
            var sb = new StringBuilder(simpleName).Append('[');
            for (int i = 0; i < n.Length; i++) { if (i > 0) sb.Append(", "); sb.Append(n[i]).Append('=').Append(Str(vals[i])); }
            return sb.Append(']').ToString();
        }
        public static int RecordHashCode(object?[] vals) { int h = 0; foreach (var v in vals) h = unchecked(h * 31 + Hash(v)); return h; }
    }
}
