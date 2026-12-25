// JDK shim: Comparator, Collections, Arrays (stable object sort like TimSort; Double/Float total order),
// Optional*, StringJoiner, Random (java.util.Random 48-bit LCG, exact sequences for a given seed), UUID (Java hashCode /
// compareTo), and java.util.stream (sequential, eager; Collectors with Java's default HashMap/HashSet/ArrayList containers).
using System.Globalization;
using System.Text;
using J2Net;
using java.util.function;

namespace java.util
{
    public interface Comparator
    {
        int compare(object? a, object? b);
        Comparator reversed() => new Cmp.Reversed(this);
        Comparator thenComparing(Comparator other) => new Cmp.Then(this, Rt.Nn(other) as Comparator ?? other);
        Comparator thenComparing(Function key) => thenComparing(comparing(key));
        Comparator thenComparing(Function key, Comparator c) => thenComparing(comparing(key, c));
        Comparator thenComparingInt(ToIntFunction key) => thenComparing(comparingInt(key));
        Comparator thenComparingLong(ToLongFunction key) => thenComparing(comparingLong(key));
        Comparator thenComparingDouble(ToDoubleFunction key) => thenComparing(comparingDouble(key));
        static Comparator comparing(Function key) => new Cmp.Key(Rt.Nn(key) as Function ?? key, null);
        static Comparator comparing(Function key, Comparator c) => new Cmp.Key(key, c);
        static Comparator comparingInt(ToIntFunction key) => new Cmp.KeyInt(key);
        static Comparator comparingLong(ToLongFunction key) => new Cmp.KeyLong(key);
        static Comparator comparingDouble(ToDoubleFunction key) => new Cmp.KeyDouble(key);
        static Comparator naturalOrder() => Cmp.Natural.I;
        static Comparator reverseOrder() => Cmp.Rev.I;
        static Comparator nullsFirst(Comparator? c) => new Cmp.Nulls(true, c);
        static Comparator nullsLast(Comparator? c) => new Cmp.Nulls(false, c);
    }
    public static class Cmp
    {
        public sealed class Natural : Comparator { public static readonly Natural I = new(); public int compare(object? a, object? b) => Rt.Cmp(a, b); public Comparator reversed() => Rev.I; }
        public sealed class Rev : Comparator { public static readonly Rev I = new(); public int compare(object? a, object? b) => Rt.Cmp(b, a); public Comparator reversed() => Natural.I; }
        public sealed class Reversed(Comparator c) : Comparator { public int compare(object? a, object? b) => c.compare(b, a); public Comparator reversed() => c; }
        public sealed class Then(Comparator a, Comparator b) : Comparator { public int compare(object? x, object? y) { int r = a.compare(x, y); return r != 0 ? r : b.compare(x, y); } }
        public sealed class Key(Function f, Comparator? c) : Comparator { public int compare(object? x, object? y) => c is null ? Rt.Cmp(f.apply(x), f.apply(y)) : c.compare(f.apply(x), f.apply(y)); }
        public sealed class KeyInt(ToIntFunction f) : Comparator { public int compare(object? x, object? y) => f.applyAsInt(x).CompareTo(f.applyAsInt(y)); }
        public sealed class KeyLong(ToLongFunction f) : Comparator { public int compare(object? x, object? y) => f.applyAsLong(x).CompareTo(f.applyAsLong(y)); }
        public sealed class KeyDouble(ToDoubleFunction f) : Comparator { public int compare(object? x, object? y) => Rt.JDouble.compare(f.applyAsDouble(x), f.applyAsDouble(y)); }
        public sealed class Nulls(bool first, Comparator? c) : Comparator
        {
            public int compare(object? a, object? b)
            {
                if (a is null) return b is null ? 0 : first ? -1 : 1;
                if (b is null) return first ? 1 : -1;
                return c is null ? 0 : c.compare(a, b);
            }
        }
        public sealed class ByKey(Comparator? c) : Comparator { public int compare(object? a, object? b) { var x = ((Map.Entry)a!).getKey(); var y = ((Map.Entry)b!).getKey(); return c is null ? Rt.Cmp(x, y) : c.compare(x, y); } }
        public sealed class ByValue(Comparator? c) : Comparator { public int compare(object? a, object? b) { var x = ((Map.Entry)a!).getValue(); var y = ((Map.Entry)b!).getValue(); return c is null ? Rt.Cmp(x, y) : c.compare(x, y); } }
        public sealed class Fn(Func<object?, object?, int> f) : Comparator { public int compare(object? a, object? b) => f(a, b); }
    }

    public static class Collections
    {
        /// JDK: Collections.newSetFromMap: set view over the keys of an empty map (Boolean.TRUE values)
        public static Set newSetFromMap(Map m) { if (!m.isEmpty()) throw new java.lang.IllegalArgumentException("Map is non-empty"); return new SetFromMap(m); }
        sealed class SetFromMap(Map m) : AbstractSet
        {
            public override Iterator iterator() => m.keySet().iterator();
            public override int size() => m.size();
            public override bool contains(object? o) => m.containsKey(o);
            public override bool remove(object? o) => m.remove(o) != null;
            public override void clear() => m.clear();
            public override bool add(object? e) => m.put(e, true) == null;
            public override string toString() => Rt.Str(m.keySet());
        }
        public static readonly List EMPTY_LIST = ImmutableList.Of();
        public static readonly Set EMPTY_SET = ImmutableSet.Of();
        public static readonly Map EMPTY_MAP = ImmutableMap.Of();
        public static List emptyList() => EMPTY_LIST;
        public static Set emptySet() => EMPTY_SET;
        public static Map emptyMap() => EMPTY_MAP;
        public static Iterator emptyIterator() => EMPTY_LIST.iterator();
        public static List singletonList(object? o) => new Unmod.L(new ArrayList(new[] { o }));
        public static Set singleton(object? o) { var s = new LinkedHashSet(); s.add(o); return new Unmod.S(s); }
        public static Map singletonMap(object? k, object? v) { var m = new LinkedHashMap(); m.put(k, v); return new Unmod.M(m); }
        public static List nCopies(int n, object? o) { if (n < 0) throw new java.lang.IllegalArgumentException("List length = " + n); return new Unmod.L(new ArrayList(Enumerable.Repeat(o, n))); }
        public static List unmodifiableList(List l) => l is Unmod.L ? l : new Unmod.L(l);
        public static Set unmodifiableSet(Set s) => s is Unmod.S ? s : new Unmod.S(s);
        public static Map unmodifiableMap(Map m) => m is Unmod.M ? m : new Unmod.M(m);
        public static Collection unmodifiableCollection(Collection c) => new Unmod.C(c);
        public static List synchronizedList(List l) => l;
        public static Map synchronizedMap(Map m) => m;
        public static Set synchronizedSet(Set s) => s;
        public static void sort(List l) => l.sort(null);
        public static void sort(List l, Comparator? c) => l.sort(c);
        public static void reverse(List l)
        {
            for (int i = 0, j = l.size() - 1; i < j; i++, j--) { var t = l.get(i); l.set(i, l.get(j)); l.set(j, t); }
        }
        public static void swap(List l, int i, int j) => l.set(i, l.set(j, l.get(i)));
        /// JDK: Collections.shuffle(list, rnd): for i = size..2: swap(i-1, rnd.nextInt(i))
        public static void shuffle(List l, Random rnd) { for (int i = l.size(); i > 1; i--) swap(l, i - 1, rnd.nextInt(i)); }
        public static void shuffle(List l) => shuffle(l, new Random());
        public static object? max(Collection c) => max(c, null);
        public static object? max(Collection c, Comparator? cmp)
        {
            var it = c.iterator(); var best = it.next();
            while (it.hasNext()) { var x = it.next(); if ((cmp is null ? Rt.Cmp(x, best) : cmp.compare(x, best)) > 0) best = x; }
            return best;
        }
        public static object? min(Collection c) => min(c, null);
        public static object? min(Collection c, Comparator? cmp)
        {
            var it = c.iterator(); var best = it.next();
            while (it.hasNext()) { var x = it.next(); if ((cmp is null ? Rt.Cmp(x, best) : cmp.compare(x, best)) < 0) best = x; }
            return best;
        }
        public static int frequency(Collection c, object? o) { int n = 0; var it = c.iterator(); while (it.hasNext()) if (Rt.Eq(o, it.next())) n++; return n; }
        public static bool addAll(Collection c, object?[] es) { bool r = false; foreach (var e in es) r |= c.add(e); return r; }
        public static Comparator reverseOrder() => Cmp.Rev.I;
        public static Comparator reverseOrder(Comparator? c) => c is null ? Cmp.Rev.I : c is Cmp.Reversed r ? r.reversed() : new Cmp.Reversed(c);
        public static bool disjoint(Collection a, Collection b) { var it = a.iterator(); while (it.hasNext()) if (b.contains(it.next())) return false; return true; }
        public static void fill(List l, object? o) { for (int i = 0; i < l.size(); i++) l.set(i, o); }
        public static int binarySearch(List l, object? key) => binarySearch(l, key, null);
        public static int binarySearch(List l, object? key, Comparator? c)
        {
            int lo = 0, hi = l.size() - 1;
            while (lo <= hi) { int mid = (lo + hi) >>> 1; int r = c is null ? Rt.Cmp(l.get(mid), key) : c.compare(l.get(mid), key); if (r < 0) lo = mid + 1; else if (r > 0) hi = mid - 1; else return mid; }
            return -(lo + 1);
        }
        public static class Unmod
        {
            static java.lang.UnsupportedOperationException U() => new();
            public class C(Collection c) : AbstractCollection
            {
                public override Iterator iterator() { var it = c.iterator(); return new RO(it); }
                public override int size() => c.size();
                public override bool contains(object? o) => c.contains(o);
                public override bool add(object? o) => throw U();
                public override bool remove(object? o) => throw U();
                public override void clear() => throw U();
                public override bool removeIf(Predicate p) => throw U();
                public override string toString() => Rt.Str(c);
            }
            public sealed class L(List l) : AbstractList
            {
                public override object? get(int i) => l.get(i);
                public override int size() => l.size();
                public override bool contains(object? o) => l.contains(o);
                public override int indexOf(object? o) => l.indexOf(o);
                public override bool add(object? o) => throw U();
                public override void add(int i, object? o) => throw U();
                public override object? set(int i, object? o) => throw U();
                public override object? remove(int i) => throw U();
                public override bool remove(object? o) => throw U();
                public override void clear() => throw U();
                public override bool removeIf(Predicate p) => throw U();
                public override void sort(Comparator? c) => throw U();
                public override void replaceAll(UnaryOperator op) => throw U();
                public override Iterator iterator() => new RO(l.iterator());
            }
            public sealed class S(Set s) : AbstractSet
            {
                public override Iterator iterator() => new RO(s.iterator());
                public override int size() => s.size();
                public override bool contains(object? o) => s.contains(o);
                public override bool add(object? o) => throw U();
                public override bool remove(object? o) => throw U();
                public override void clear() => throw U();
                public override bool removeIf(Predicate p) => throw U();
            }
            public sealed class M(Map m) : AbstractMap
            {
                public override int size() => m.size();
                public override bool containsKey(object? k) => m.containsKey(k);
                public override bool containsValue(object? v) => m.containsValue(v);
                public override object? get(object? k) => m.get(k);
                public override object? put(object? k, object? v) => throw U();
                public override object? remove(object? k) => throw U();
                public override void clear() => throw U();
                public override object? computeIfAbsent(object? k, Function f) => throw U();
                public override object? merge(object? k, object? v, BiFunction f) => throw U();
                public override object? putIfAbsent(object? k, object? v) => throw U();
                public override Set entrySet() => new S(m.entrySet());
                public override Set keySet() => new S(m.keySet());
                public override Collection values() => new C(m.values());
                public override string toString() => Rt.Str(m);
            }
            sealed class RO(Iterator it) : Iterator
            {
                public bool hasNext() => it.hasNext();
                public object? next() { var v = it.next(); return v is Map.Entry e and not KeyValueHolder ? new KeyValueHolder(e.getKey(), e.getValue()) : v; }
                public void remove() => throw U();
                public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
            }
        }
    }

    public static class Arrays
    {
        public static List asList(object?[] a) => new ArrList(a);
        /// JDK: Arrays.ArrayList: fixed-size list view over the array (set writes through)
        sealed class ArrList(object?[] a) : AbstractList, RandomAccess
        {
            public override object? get(int i) { Rt.CheckIndex(i, a.Length); return a[i]; }
            public override object? set(int i, object? v) { Rt.CheckIndex(i, a.Length); var o = a[i]; a[i] = v; return o; }
            public override int size() => a.Length;
            public override object?[] toArray() => (object?[])a.Clone();
            public override void sort(Comparator? c) { Arrays.sort(a, c); }
        }
        static string Join<T>(T[]? a, Func<T, string> f) => a is null ? "null" : "[" + string.Join(", ", a.Select(f)) + "]";
        public static string toString(int[]? a) => Join(a, x => Rt.Str(x));
        public static string toString(long[]? a) => Join(a, x => Rt.Str(x));
        public static string toString(double[]? a) => Join(a, Rt.JDouble.toString);
        public static string toString(float[]? a) => Join(a, Rt.JFloat.toString);
        public static string toString(bool[]? a) => Join(a, x => x ? "true" : "false");
        public static string toString(char[]? a) => Join(a, x => x.ToString());
        public static string toString(sbyte[]? a) => Join(a, x => Rt.Str(x));
        public static string toString(short[]? a) => Join(a, x => Rt.Str(x));
        public static string toString(object?[]? a) => Join(a, Rt.Str);
        public static string deepToString(object?[]? a) => Join(a, x => x switch { object?[] o => deepToString(o), int[] i => toString(i), long[] l => toString(l), double[] d => toString(d), char[] c => toString(c), bool[] b => toString(b), _ => Rt.Str(x) });
        public static int hashCode(sbyte[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + x); return h; }
        public static int hashCode(short[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + x); return h; }
        public static int hashCode(char[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + x); return h; }
        public static int hashCode(bool[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + Rt.H(x)); return h; }
        public static int hashCode(double[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + Rt.H(x)); return h; }
        public static int hashCode(float[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + Rt.H(x)); return h; }
        public static int deepHashCode(object?[]? a)
        {
            if (a is null) return 0; int h = 1;
            foreach (var x in a) h = unchecked(31 * h + (x is Array ? DeepOne(x) : Rt.Hash(x)));
            return h;
        }
        static int DeepOne(object x) => x switch
        {
            object?[] o => deepHashCode(o), int[] v => hashCode(v), long[] v => hashCode(v), sbyte[] v => hashCode(v), short[] v => hashCode(v), char[] v => hashCode(v),
            bool[] v => hashCode(v), double[] v => hashCode(v), float[] v => hashCode(v), _ => Rt.Hash(x),
        };
        public static bool deepEquals(object?[]? a, object?[]? b)
        {
            if (ReferenceEquals(a, b)) return true; if (a is null || b is null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                object? x = a[i], y = b[i]; if (ReferenceEquals(x, y)) continue; if (x is null || y is null) return false;
                if (x is object?[] p && y is object?[] q) { if (!deepEquals(p, q)) return false; }
                else if (x is Array u && y is Array w && u.GetType() == w.GetType()) { if (u.Length != w.Length) return false; for (int k = 0; k < u.Length; k++) if (!Rt.Eq(u.GetValue(k), w.GetValue(k))) return false; }
                else if (!Rt.Eq(x, y)) return false;
            }
            return true;
        }
        public static int hashCode(int[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + x); return h; }
        public static int hashCode(long[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + Rt.Hash(x)); return h; }
        public static int hashCode(object?[]? a) { if (a is null) return 0; int h = 1; foreach (var x in a) h = unchecked(31 * h + Rt.Hash(x)); return h; }
        public static bool equals(int[]? a, int[]? b) => ReferenceEquals(a, b) || (a is not null && b is not null && a.AsSpan().SequenceEqual(b));
        public static bool equals(long[]? a, long[]? b) => ReferenceEquals(a, b) || (a is not null && b is not null && a.AsSpan().SequenceEqual(b));
        public static bool equals(char[]? a, char[]? b) => ReferenceEquals(a, b) || (a is not null && b is not null && a.AsSpan().SequenceEqual(b));
        public static bool equals(object?[]? a, object?[]? b) { if (ReferenceEquals(a, b)) return true; if (a is null || b is null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (!Rt.Eq(a[i], b[i])) return false; return true; }
        public static void fill(int[] a, int v) => Array.Fill(a, v);
        public static void fill(long[] a, long v) => Array.Fill(a, v);
        public static void fill(double[] a, double v) => Array.Fill(a, v);
        public static void fill(bool[] a, bool v) => Array.Fill(a, v);
        public static void fill(char[] a, char v) => Array.Fill(a, v);
        public static void fill(sbyte[] a, sbyte v) => Array.Fill(a, v);
        public static void fill(object?[] a, object? v) => Array.Fill(a, v);
        public static void fill(int[] a, int from, int to, int v) { Rt.FromToIndex(from, to, a.Length); Array.Fill(a, v, from, to - from); }
        static T[] CopyOf<T>(T[] a, int n) { if (n < 0) throw new java.lang.NegativeArraySizeException(n.ToString(CultureInfo.InvariantCulture)); var r = (T[])Array.CreateInstance(a.GetType().GetElementType()!, n); Array.Copy(a, r, Math.Min(n, a.Length)); return r; }
        public static int[] copyOf(int[] a, int n) => CopyOf(a, n);
        public static long[] copyOf(long[] a, int n) => CopyOf(a, n);
        public static double[] copyOf(double[] a, int n) => CopyOf(a, n);
        public static char[] copyOf(char[] a, int n) => CopyOf(a, n);
        public static bool[] copyOf(bool[] a, int n) => CopyOf(a, n);
        public static sbyte[] copyOf(sbyte[] a, int n) => CopyOf(a, n);
        public static object?[] copyOf(object?[] a, int n) => CopyOf(a, n);
        static T[] Range<T>(T[] a, int from, int to) { if (from > to) throw new java.lang.IllegalArgumentException(from + " > " + to); if (from < 0 || from > a.Length) throw new java.lang.ArrayIndexOutOfBoundsException("Array index out of range: " + from); var r = (T[])Array.CreateInstance(a.GetType().GetElementType()!, to - from); Array.Copy(a, from, r, 0, Math.Min(to, a.Length) - from); return r; }
        public static int[] copyOfRange(int[] a, int f, int t) => Range(a, f, t);
        public static long[] copyOfRange(long[] a, int f, int t) => Range(a, f, t);
        public static char[] copyOfRange(char[] a, int f, int t) => Range(a, f, t);
        public static object?[] copyOfRange(object?[] a, int f, int t) => Range(a, f, t);
        public static void sort(int[] a) => Array.Sort(a);
        public static void sort(int[] a, int from, int to) { Rt.FromToIndex(from, to, a.Length); Array.Sort(a, from, to - from); }
        public static void sort(long[] a) => Array.Sort(a);
        public static void sort(char[] a) => Array.Sort(a);
        public static void sort(short[] a) => Array.Sort(a);
        public static void sort(sbyte[] a) => Array.Sort(a);
        /// JDK: Arrays.sort(double[]): Double.compare total order (-0.0 < 0.0, NaN last)
        public static void sort(double[] a) => Array.Sort(a, Comparer<double>.Create(Rt.JDouble.compare));
        public static void sort(float[] a) => Array.Sort(a, Comparer<float>.Create(Rt.JFloat.compare));
        public static void sort(object?[] a) => sort(a, null);
        public static void sort(object?[] a, Comparator? c) => StableSort(a, 0, a.Length, c);
        public static void sort(object?[] a, int from, int to, Comparator? c) { Rt.FromToIndex(from, to, a.Length); StableSort(a, from, to, c); }

        interface Order { int Of(object? x, object? y); }
        readonly struct Natural : Order { public int Of(object? x, object? y) => Rt.Cmp(x, y); }
        readonly struct Given(Comparator c) : Order { public int Of(object? x, object? y) => c.compare(x, y); }
        /// stable, as Java promises (.NET's Array.Sort is not): insertion sort for short runs, then merging. Input that is already
        /// in order costs n - 1 comparisons.
        static void StableSort(object?[] a, int from, int to, Comparator? c) { if (to - from < 2) return; if (c is null) Merge(a, from, to - from, default(Natural)); else Merge(a, from, to - from, new Given(c)); }
        static void Merge<O>(object?[] a, int from, int n, O o) where O : struct, Order
        {
            const int Run = 6;
            int sorted = 1; while (sorted < n && o.Of(a[from + sorted - 1], a[from + sorted]) <= 0) sorted++;
            if (sorted == n) return;
            var src = new object?[n]; Array.Copy(a, from, src, 0, n);
            for (int b = 0; b < n; b += Run)
                for (int i = Math.Max(b + 1, sorted), e = Math.Min(b + Run, n); i < e; i++)
                {
                    var x = src[i]; int j = i;
                    while (j > b && o.Of(src[j - 1], x) > 0) { src[j] = src[j - 1]; j--; }
                    if (j != i) src[j] = x;
                }
            var dst = new object?[n];
            for (long w = Run; w < n; w *= 2)
            {
                for (long b = 0; b < n; b += 2 * w)
                {
                    int l = (int)b, m = (int)Math.Min(b + w, n), e = (int)Math.Min(b + 2 * w, n), r = m, k = l;
                    if (m == e || o.Of(src[m - 1], src[m]) <= 0) { Array.Copy(src, l, dst, l, e - l); continue; }
                    object? x = src[l], y = src[r];
                    while (true)
                    {
                        if (o.Of(x, y) <= 0) { dst[k++] = x; if (++l == m) { Array.Copy(src, r, dst, k, e - r); break; } x = src[l]; }
                        else { dst[k++] = y; if (++r == e) { Array.Copy(src, l, dst, k, m - l); break; } y = src[r]; }
                    }
                }
                (src, dst) = (dst, src);
            }
            Array.Copy(src, 0, a, from, n);
        }
        public static int binarySearch(int[] a, int key) { int lo = 0, hi = a.Length - 1; while (lo <= hi) { int mid = (lo + hi) >>> 1; if (a[mid] < key) lo = mid + 1; else if (a[mid] > key) hi = mid - 1; else return mid; } return -(lo + 1); }
        public static int binarySearch(object?[] a, object? key) { int lo = 0, hi = a.Length - 1; while (lo <= hi) { int mid = (lo + hi) >>> 1; int r = Rt.Cmp(a[mid], key); if (r < 0) lo = mid + 1; else if (r > 0) hi = mid - 1; else return mid; } return -(lo + 1); }
        public static java.util.stream.Stream stream(object?[] a) => new(a);
        public static java.util.stream.IntStream stream(int[] a) => new(a);
        public static java.util.stream.LongStream stream(long[] a) => new(a);
        public static java.util.stream.DoubleStream stream(double[] a) => new(a);
        public static void setAll(int[] a, IntUnaryOperator f) { for (int i = 0; i < a.Length; i++) a[i] = f.applyAsInt(i); }
        public static void setAll(object?[] a, IntFunction f) { for (int i = 0; i < a.Length; i++) a[i] = f.apply(i); }
    }

    public sealed class Optional
    {
        static readonly Optional EMPTY = new(null);
        readonly object? _v;
        Optional(object? v) { _v = v; }
        public static Optional empty() => EMPTY;
        public static Optional of(object? v) => new(Rt.Nn(v));
        public static Optional ofNullable(object? v) => v is null ? EMPTY : new(v);
        public object? get() => _v ?? throw new NoSuchElementException("No value present");
        public object? orElseThrow() => get();
        public object? orElseThrow(Supplier s) => _v ?? throw (java.lang.Throwable)s.get()!;
        public bool isPresent() => _v is not null;
        public bool isEmpty() => _v is null;
        public void ifPresent(Consumer c) { if (_v is not null) c.accept(_v); }
        public void ifPresentOrElse(Consumer c, java.lang.Runnable r) { if (_v is not null) c.accept(_v); else r.run(); }
        public Optional filter(Predicate p) { Rt.Nn(p); return _v is null ? this : p.test(_v) ? this : EMPTY; }
        public Optional map(Function f) { Rt.Nn(f); return _v is null ? EMPTY : ofNullable(f.apply(_v)); }
        public Optional flatMap(Function f) { Rt.Nn(f); return _v is null ? EMPTY : (Optional)Rt.Nn(f.apply(_v))!; }
        public Optional or(Supplier s) => _v is null ? (Optional)Rt.Nn(s.get())! : this;
        public object? orElse(object? o) => _v ?? o;
        public object? orElseGet(Supplier s) => _v ?? s.get();
        public java.util.stream.Stream stream() => _v is null ? new(Array.Empty<object?>()) : new(new[] { _v });
        public override bool Equals(object? o) => ReferenceEquals(this, o) || (o is Optional x && Rt.Eq(_v, x._v));
        public override int GetHashCode() => Rt.Hash(_v);
        public override string ToString() => _v is null ? "Optional.empty" : "Optional[" + Rt.Str(_v) + "]";
    }
    public sealed class OptionalInt
    {
        static readonly OptionalInt EMPTY = new(false, 0);
        readonly bool _p; readonly int _v;
        OptionalInt(bool p, int v) { _p = p; _v = v; }
        public static OptionalInt empty() => EMPTY;
        public static OptionalInt of(int v) => new(true, v);
        public bool isPresent() => _p; public bool isEmpty() => !_p;
        public int getAsInt() => _p ? _v : throw new NoSuchElementException("No value present");
        public int orElseThrow() => getAsInt();
        public int orElse(int o) => _p ? _v : o;
        public int orElseGet(IntSupplier s) => _p ? _v : s.getAsInt();
        public void ifPresent(IntConsumer c) { if (_p) c.accept(_v); }
        public override bool Equals(object? o) => o is OptionalInt x && x._p == _p && x._v == _v;
        public override int GetHashCode() => _p ? _v : 0;
        public override string ToString() => _p ? "OptionalInt[" + _v + "]" : "OptionalInt.empty";
    }
    public sealed class OptionalLong
    {
        readonly bool _p; readonly long _v;
        OptionalLong(bool p, long v) { _p = p; _v = v; }
        public static OptionalLong empty() => new(false, 0);
        public static OptionalLong of(long v) => new(true, v);
        public bool isPresent() => _p; public bool isEmpty() => !_p;
        public long getAsLong() => _p ? _v : throw new NoSuchElementException("No value present");
        public long orElse(long o) => _p ? _v : o;
        public override string ToString() => _p ? "OptionalLong[" + _v + "]" : "OptionalLong.empty";
    }
    public sealed class OptionalDouble
    {
        readonly bool _p; readonly double _v;
        OptionalDouble(bool p, double v) { _p = p; _v = v; }
        public static OptionalDouble empty() => new(false, 0);
        public static OptionalDouble of(double v) => new(true, v);
        public bool isPresent() => _p; public bool isEmpty() => !_p;
        public double getAsDouble() => _p ? _v : throw new NoSuchElementException("No value present");
        public double orElse(double o) => _p ? _v : o;
        public override string ToString() => _p ? "OptionalDouble[" + Rt.JDouble.toString(_v) + "]" : "OptionalDouble.empty";
    }

    public sealed class StringJoiner
    {
        readonly string _sep, _pre, _suf; System.Text.StringBuilder? _sb; string _empty;
        public StringJoiner(object sep) : this(sep, "", "") { }
        public StringJoiner(object sep, object pre, object suf) { _sep = Rt.Str(Rt.Nn(sep)); _pre = Rt.Str(Rt.Nn(pre)); _suf = Rt.Str(Rt.Nn(suf)); _empty = _pre + _suf; }
        public StringJoiner setEmptyValue(object e) { _empty = Rt.Str(Rt.Nn(e)); return this; }
        public StringJoiner add(object? s) { if (_sb is null) _sb = new System.Text.StringBuilder(); else _sb.Append(_sep); _sb.Append(Rt.Str(s)); return this; }
        public int length() => _sb is null ? _empty.Length : _pre.Length + _sb.Length + _suf.Length;
        public override string ToString() => _sb is null ? _empty : _pre + _sb + _suf;
    }

    /// java.util.StringTokenizer, written from its API documentation
    public class StringTokenizer : Enumeration
    {
        readonly string _s; string? _delim; readonly bool _ret; int _p;
        public StringTokenizer(string str) : this(str, " \t\n\r\f", false) { }
        public StringTokenizer(string str, string delim) : this(str, delim, false) { }
        public StringTokenizer(string str, string delim, bool returnDelims) { _s = (string)Rt.Nn(str)!; _delim = delim; _ret = returnDelims; }
        /// length of the delimiter character at p (2 for a pair of surrogates), 0 = none
        int DelimAt(int p)
        {
            var d = (string)Rt.Nn(_delim)!; char c = _s[p];
            if (!char.IsSurrogate(c)) return d.Contains(c) ? 1 : 0;
            if (char.IsHighSurrogate(c) && p + 1 < _s.Length && char.IsLowSurrogate(_s[p + 1])) return d.Contains(_s.Substring(p, 2), StringComparison.Ordinal) ? 2 : 0;
            for (int i = 0; i < d.Length; i++) if (d[i] == c && !(char.IsHighSurrogate(c) && i + 1 < d.Length && char.IsLowSurrogate(d[i + 1])) && !(char.IsLowSurrogate(c) && i > 0 && char.IsHighSurrogate(d[i - 1]))) return 1;
            return 0;
        }
        int Skip(int p) { if (!_ret) while (p < _s.Length && DelimAt(p) is > 0 and var n) p += n; return p; }
        int TokenEnd(int p)
        {
            int b = p; while (p < _s.Length && DelimAt(p) == 0) p += char.IsHighSurrogate(_s[p]) && p + 1 < _s.Length && char.IsLowSurrogate(_s[p + 1]) ? 2 : 1;
            return _ret && p == b && p < _s.Length ? p + DelimAt(p) : p;
        }
        public virtual bool hasMoreTokens() { Rt.Nn(_delim); return Skip(_p) < _s.Length; }
        public virtual string nextToken()
        {
            Rt.Nn(_delim); int b = _p = Skip(_p); if (b >= _s.Length) throw new NoSuchElementException();
            _p = TokenEnd(b); return _s.Substring(b, _p - b);
        }
        public virtual string nextToken(string delim) { _delim = delim; return nextToken(); }
        public virtual bool hasMoreElements() => hasMoreTokens();
        public virtual object? nextElement() => nextToken();
        public virtual int countTokens() { Rt.Nn(_delim); int n = 0; for (int p = Skip(_p); p < _s.Length; p = Skip(TokenEnd(p))) n++; return n; }
    }

    /// java.util.Random (clean-room, SPEC.md section 5). The 48-bit linear congruential generator and the derived
    /// methods are those defined by the java.util.Random API specification; the bounded-range methods were matched
    /// against the JVM's outputs (RandomFuzz).
    public class Random
    {
        const long Mul = 0x5DEECE66DL, Add = 0xBL, Mask = (1L << 48) - 1;
        long _state;
        double? _spareGaussian;

        static long _instances;
        /// the JVM's default seed is time-based and not reproducible; any scheme that differs per instance conforms
        static long FreshSeed()
        {
            long n = System.Threading.Interlocked.Increment(ref _instances);
            ulong z = (ulong)(n * 0x2545F4914F6CDD1DL) ^ (ulong)System.Diagnostics.Stopwatch.GetTimestamp() ^ (ulong)Environment.TickCount64 << 21;
            z = (z ^ (z >> 31)) * 0xBF58476D1CE4E5B9UL;
            return (long)(z ^ (z >> 29));
        }

        public Random() : this(FreshSeed()) { }
        /// a subclass sees its own setSeed called, as on the JVM
        public Random(long seed) { if (GetType() == typeof(Random)) _state = (seed ^ Mul) & Mask; else setSeed(seed); }

        public virtual void setSeed(long seed) { lock (this) { _state = (seed ^ Mul) & Mask; _spareGaussian = null; } }

        protected virtual int next(int bits)
        {
            long now, after;
            do { now = System.Threading.Interlocked.Read(ref _state); after = (now * Mul + Add) & Mask; }
            while (System.Threading.Interlocked.CompareExchange(ref _state, after, now) != now);
            return (int)((ulong)after >> (48 - bits));
        }

        public virtual int nextInt() => next(32);
        public virtual long nextLong() => ((long)next(32) << 32) + next(32);
        public virtual bool nextBoolean() => next(1) != 0;
        public virtual float nextFloat() => next(24) / (float)(1 << 24);
        public virtual double nextDouble() => (((long)next(26) << 27) + next(27)) * (1.0 / (1L << 53));

        public virtual int nextInt(int bound)
        {
            if (bound <= 0) throw new java.lang.IllegalArgumentException("bound must be positive");
            int draw = next(31);
            if ((bound & -bound) == bound) return (int)((bound * (long)draw) >> 31);
            // reject the draws that fall into the incomplete last block of `bound` values
            while (true)
            {
                int rem = draw % bound;
                if (draw - rem + (bound - 1) >= 0) return rem;
                draw = next(31);
            }
        }

        public virtual int nextInt(int origin, int bound)
        {
            if (origin >= bound) throw new java.lang.IllegalArgumentException("bound must be greater than origin");
            int draw = nextInt();
            int span = bound - origin;
            if ((span & (span - 1)) == 0) return (draw & (span - 1)) + origin;   // includes a span of exactly 2^31 (overflowed)
            if (span > 0)
            {
                for (int half = (int)((uint)draw >> 1); ; half = (int)((uint)nextInt() >> 1))
                {
                    int rem = half % span;
                    if (half + (span - 1) - rem >= 0) return rem + origin;
                }
            }
            while (draw < origin || draw >= bound) draw = nextInt();   // the range is wider than half the ints
            return draw;
        }

        public virtual long nextLong(long bound)
        {
            if (bound <= 0) throw new java.lang.IllegalArgumentException("bound must be positive");
            return LongBelow(nextLong(), bound, 0);
        }
        public virtual long nextLong(long origin, long bound)
        {
            if (origin >= bound) throw new java.lang.IllegalArgumentException("bound must be greater than origin");
            long draw = nextLong();
            long span = bound - origin;
            if (span > 0 || (span & (span - 1)) == 0) return LongBelow(draw, span, origin);
            while (draw < origin || draw >= bound) draw = nextLong();
            return draw;
        }
        long LongBelow(long draw, long span, long origin)
        {
            if ((span & (span - 1)) == 0) return (draw & (span - 1)) + origin;
            for (long half = (long)((ulong)draw >> 1); ; half = (long)((ulong)nextLong() >> 1))
            {
                long rem = half % span;
                if (half + (span - 1) - rem >= 0) return rem + origin;
            }
        }

        public virtual double nextDouble(double bound)
        {
            if (!(bound > 0.0 && bound < double.PositiveInfinity)) throw new java.lang.IllegalArgumentException("bound must be finite and positive");
            double x = nextDouble() * bound;
            return x < bound ? x : Math.BitDecrement(bound);
        }
        public virtual double nextDouble(double origin, double bound)
        {
            if (!(origin < bound && bound - origin < double.PositiveInfinity)) throw new java.lang.IllegalArgumentException("bound must be greater than origin");
            double x = nextDouble() * (bound - origin) + origin;
            return x < bound ? x : Math.BitDecrement(bound);
        }
        public virtual float nextFloat(float bound)
        {
            if (!(bound > 0f && bound < float.PositiveInfinity)) throw new java.lang.IllegalArgumentException("bound must be finite and positive");
            float x = nextFloat() * bound;
            return x < bound ? x : MathF.BitDecrement(bound);
        }
        public virtual float nextFloat(float origin, float bound)
        {
            if (!(origin < bound && bound - origin < float.PositiveInfinity)) throw new java.lang.IllegalArgumentException("bound must be greater than origin");
            float x = nextFloat() * (bound - origin) + origin;
            return x < bound ? x : MathF.BitDecrement(bound);
        }

        /// the polar method of the java.util.Random specification, with the second value kept for the next call
        public virtual double nextGaussian()
        {
            lock (this)
            {
                if (_spareGaussian is double kept) { _spareGaussian = null; return kept; }
                double a, b, r2;
                do { a = 2 * nextDouble() - 1; b = 2 * nextDouble() - 1; r2 = a * a + b * b; } while (r2 >= 1 || r2 == 0);
                double scale = Math.Sqrt(-2 * FdLog.Log(r2) / r2);   // StrictMath.log semantics (fdlibm), sqrt is exact in both
                _spareGaussian = b * scale;
                return a * scale;
            }
        }

        public virtual void nextBytes(sbyte[] bytes)
        {
            int i = 0;
            while (i < bytes.Length)
            {
                int word = nextInt();
                for (int n = Math.Min(4, bytes.Length - i); n > 0; n--, word >>= 8) bytes[i++] = (sbyte)word;
            }
        }
    }

    /// java.util.UUID: most/least significant bits; Java toString/hashCode/compareTo (signed)
    public sealed class UUID : java.lang.Comparable, java.io.Serializable
    {
        readonly long _msb, _lsb;
        public readonly Guid G;
        public UUID(long msb, long lsb) { _msb = msb; _lsb = lsb; G = Guid.Parse(Fmt(msb, lsb)); }
        public UUID(Guid g)
        {
            G = g; var h = g.ToString("N");
            _msb = (long)ulong.Parse(h[..16], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            _lsb = (long)ulong.Parse(h[16..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
        static string Fmt(long m, long l) { var a = ((ulong)m).ToString("x16"); var b = ((ulong)l).ToString("x16"); return a[..8] + "-" + a[8..12] + "-" + a[12..] + "-" + b[..4] + "-" + b[4..]; }
        public long getMostSignificantBits() => _msb;
        public long getLeastSignificantBits() => _lsb;
        public int version() => (int)((_msb >> 12) & 0x0f);
        public static UUID randomUUID() => new(Guid.NewGuid());
        public static UUID fromString(string s) { try { return new(Guid.Parse(s)); } catch (FormatException) { throw new java.lang.IllegalArgumentException("Invalid UUID string: " + s); } }
        public override string ToString() => Fmt(_msb, _lsb);
        public override bool Equals(object? o) => o is UUID u && u._msb == _msb && u._lsb == _lsb;
        public override int GetHashCode() { long h = _msb ^ _lsb; return (int)(h >> 32) ^ (int)h; }
        public int compareTo(object? o) { var u = (UUID)Rt.Nn(o)!; return _msb < u._msb ? -1 : _msb > u._msb ? 1 : _lsb < u._lsb ? -1 : _lsb > u._lsb ? 1 : 0; }
    }
}

namespace java.util.stream
{
    /// java.util.stream.Collector: supplier / accumulator / combiner / finisher
    public interface Collector
    {
        Supplier supplier(); BiConsumer accumulator(); BinaryOperator combiner(); Function finisher();
        static Collector of(Supplier s, BiConsumer a, BinaryOperator c, Characteristics[] ch) => new Collectors.Impl(s, a, c, null);
        static Collector of(Supplier s, BiConsumer a, BinaryOperator c, Function f, Characteristics[] ch) => new Collectors.Impl(s, a, c, f);
        public sealed class Characteristics : java.lang.Enum
        {
            Characteristics(string n, int o) : base(n, o) { }
            public static readonly Characteristics CONCURRENT = new("CONCURRENT", 0), UNORDERED = new("UNORDERED", 1), IDENTITY_FINISH = new("IDENTITY_FINISH", 2);
            public static Characteristics[] values() => new[] { CONCURRENT, UNORDERED, IDENTITY_FINISH };
        }
    }

    public static class Collectors
    {
        internal sealed class Impl(Supplier s, BiConsumer a, BinaryOperator? c, Function? f) : Collector
        {
            public Supplier supplier() => s; public BiConsumer accumulator() => a; public BinaryOperator combiner() => c!; public Function finisher() => f ?? Rt.Fn.Identity.I;
            internal object? Run(IEnumerable<object?> src) { var acc = s.get(); foreach (var x in src) a.accept(acc, x); return f is null ? acc : f.apply(acc); }
        }
        sealed class S(Func<object?> f) : Supplier { public object? get() => f(); }
        sealed class A(Action<object?, object?> f) : BiConsumer { public void accept(object? t, object? u) => f(t, u); }
        sealed class F(Func<object?, object?> f) : Function { public object? apply(object? t) => f(t); }
        static Impl Mk(Func<object?> s, Action<object?, object?> a, Func<object?, object?>? f = null) => new(new S(s), new A(a), null, f is null ? null : new F(f));
        internal static object? Run(Collector c, IEnumerable<object?> src)
        {
            if (c is Impl i) return i.Run(src);
            var acc = c.supplier().get(); var a = c.accumulator(); foreach (var x in src) a.accept(acc, x); return c.finisher().apply(acc);
        }

        public static Collector toList() => Mk(() => new ArrayList(), (l, x) => ((ArrayList)l!).add(x));
        public static Collector toUnmodifiableList() => Mk(() => new ArrayList(), (l, x) => ((ArrayList)l!).add(Rt.Nn(x)), l => java.util.List.copyOf((ArrayList)l!));
        public static Collector toSet() => Mk(() => new HashSet(), (s, x) => ((HashSet)s!).add(x));
        public static Collector toUnmodifiableSet() => Mk(() => new HashSet(), (s, x) => ((HashSet)s!).add(Rt.Nn(x)), s => java.util.Set.copyOf((HashSet)s!));
        public static Collector toCollection(Supplier f) => Mk(() => f.get(), (c, x) => ((Collection)c!).add(x));
        public static Collector joining() => joining("", "", "");
        public static Collector joining(object sep) => joining(sep, "", "");
        public static Collector joining(object sep, object pre, object suf) => Mk(() => new StringJoiner(sep, pre, suf), (j, x) => ((StringJoiner)j!).add(x), j => j!.ToString());
        /// JDK: Collectors.toMap: HashMap, duplicate key -> IllegalStateException
        public static Collector toMap(Function k, Function v) => Mk(() => new HashMap(), (m, x) =>
        {
            var key = k.apply(x); var val = Rt.Nn(v.apply(x));
            var old = ((HashMap)m!).putIfAbsent(key, val);
            if (old != null) throw new java.lang.IllegalStateException("Duplicate key " + Rt.Str(key) + " (attempted merging values " + Rt.Str(old) + " and " + Rt.Str(val) + ")");
        });
        public static Collector toMap(Function k, Function v, BinaryOperator merge) => toMap(k, v, merge, new S(() => new HashMap()));
        public static Collector toMap(Function k, Function v, BinaryOperator merge, Supplier mf) => Mk(() => mf.get(), (m, x) => ((Map)m!).merge(k.apply(x), v.apply(x), merge));
        public static Collector groupingBy(Function k) => groupingBy(k, new S(() => new HashMap()), toList());
        public static Collector groupingBy(Function k, Collector down) => groupingBy(k, new S(() => new HashMap()), down);
        public static Collector groupingBy(Function k, Supplier mf, Collector down) => Mk(() => mf.get(), (m, x) =>
        {
            var key = k.apply(x) ?? throw new java.lang.NullPointerException("element cannot be mapped to a null key");
            var map = (Map)m!;
            var cont = map.computeIfAbsent(key, new F(_ => down.supplier().get()));
            down.accumulator().accept(cont, x);
        }, m =>
        {
            var map = (Map)m!; var it = map.entrySet().iterator(); var fin = down.finisher();
            if (down is Impl im && im.finisher() is Rt.Fn.Identity) return map;
            while (it.hasNext()) { var e = (Map.Entry)it.next()!; e.setValue(fin.apply(e.getValue())); }
            return map;
        });
        /// JDK: Collectors.partitioningBy: Partition map prints {false=..., true=...}
        public static Collector partitioningBy(Predicate p) => partitioningBy(p, toList());
        public static Collector partitioningBy(Predicate p, Collector down) => Mk(() => new object?[] { down.supplier().get(), down.supplier().get() },
            (a, x) => down.accumulator().accept(((object?[])a!)[p.test(x) ? 1 : 0], x),
            a => { var m = new LinkedHashMap(); m.put(false, down.finisher().apply(((object?[])a!)[0])); m.put(true, down.finisher().apply(((object?[])a!)[1])); return m; });
        public static Collector counting() => Mk(() => new long[1], (a, x) => ((long[])a!)[0]++, a => ((long[])a!)[0]);
        public static Collector summingInt(ToIntFunction f) => Mk(() => new int[1], (a, x) => ((int[])a!)[0] += f.applyAsInt(x), a => ((int[])a!)[0]);
        public static Collector summingLong(ToLongFunction f) => Mk(() => new long[1], (a, x) => ((long[])a!)[0] += f.applyAsLong(x), a => ((long[])a!)[0]);
        public static Collector summingDouble(ToDoubleFunction f) => Mk(() => new double[1], (a, x) => ((double[])a!)[0] += f.applyAsDouble(x), a => ((double[])a!)[0]);
        public static Collector averagingInt(ToIntFunction f) => Mk(() => new long[2], (a, x) => { var t = (long[])a!; t[0] += f.applyAsInt(x); t[1]++; }, a => { var t = (long[])a!; return t[1] == 0 ? 0.0 : (double)t[0] / t[1]; });
        public static Collector averagingDouble(ToDoubleFunction f) => Mk(() => new double[2], (a, x) => { var t = (double[])a!; t[0] += f.applyAsDouble(x); t[1]++; }, a => { var t = (double[])a!; return t[1] == 0 ? 0.0 : t[0] / t[1]; });
        public static Collector mapping(Function f, Collector down) => Mk(() => down.supplier().get(), (a, x) => down.accumulator().accept(a, f.apply(x)), a => down.finisher().apply(a));
        public static Collector filtering(Predicate p, Collector down) => Mk(() => down.supplier().get(), (a, x) => { if (p.test(x)) down.accumulator().accept(a, x); }, a => down.finisher().apply(a));
        public static Collector reducing(object? id, BinaryOperator op) => Mk(() => new object?[] { id }, (a, x) => ((object?[])a!)[0] = op.apply(((object?[])a!)[0], x), a => ((object?[])a!)[0]);
        public static Collector minBy(Comparator c) => Mk(() => new object?[2], (a, x) => { var t = (object?[])a!; if (t[1] is null || c.compare(x, t[0]) < 0) { t[0] = x; t[1] = true; } }, a => ((object?[])a!)[1] is null ? Optional.empty() : Optional.of(((object?[])a!)[0]));
        public static Collector maxBy(Comparator c) => Mk(() => new object?[2], (a, x) => { var t = (object?[])a!; if (t[1] is null || c.compare(x, t[0]) > 0) { t[0] = x; t[1] = true; } }, a => ((object?[])a!)[1] is null ? Optional.empty() : Optional.of(((object?[])a!)[0]));
        public static Collector collectingAndThen(Collector down, Function f) => Mk(() => down.supplier().get(), (a, x) => down.accumulator().accept(a, x), a => f.apply(down.finisher().apply(a)));
    }

    /// NOTE: sequential eager stream over a snapshot (laziness/short-circuit side effects of peek are not reproduced)
    public class Stream
    {
        readonly IEnumerable<object?> _src;
        public Stream(IEnumerable<object?> src) { _src = src; }
        internal static Stream Over(Collection c) => new(Enumerate(c));
        static IEnumerable<object?> Enumerate(Collection c) { var it = c.iterator(); while (it.hasNext()) yield return it.next(); }
        public static Stream of(object? o) => new(new[] { o });
        public static Stream of(object?[] a) => new(a);
        public static Stream ofNullable(object? o) => new(o is null ? Array.Empty<object?>() : new[] { o });
        public static Stream empty() => new(Array.Empty<object?>());
        public static Stream concat(Stream a, Stream b) => new(a._src.Concat(b._src));
        public static Stream iterate(object? seed, UnaryOperator f) => new(Iter(seed, null, f));
        public static Stream iterate(object? seed, Predicate has, UnaryOperator f) => new(Iter(seed, has, f));
        static IEnumerable<object?> Iter(object? s, Predicate? has, UnaryOperator f) { for (var x = s; has is null || has.test(x); x = f.apply(x)) yield return x; }
        public static Stream generate(Supplier s) => new(Gen(s));
        static IEnumerable<object?> Gen(Supplier s) { for (;;) yield return s.get(); }
        public Stream map(Function f) => new(_src.Select(x => f.apply(x)));
        public Stream filter(Predicate p) => new(_src.Where(x => p.test(x)));
        public Stream flatMap(Function f) => new(_src.SelectMany(x => f.apply(x) is Stream s ? s._src : Array.Empty<object?>()));
        public Stream peek(Consumer c) => new(_src.Select(x => { c.accept(x); return x; }));
        public Stream distinct() { var seen = new LinkedHashSet(); return new(_src.Where(x => seen.add(x))); }
        public Stream sorted() { var a = _src.ToArray(); java.util.Arrays.sort(a, null); return new(a); }
        public Stream sorted(Comparator c) { var a = _src.ToArray(); java.util.Arrays.sort(a, c); return new(a); }
        public Stream limit(long n) { if (n < 0) throw new java.lang.IllegalArgumentException(Rt.Str(n)); return new(_src.Take((int)Math.Min(n, int.MaxValue))); }
        public Stream skip(long n) { if (n < 0) throw new java.lang.IllegalArgumentException(Rt.Str(n)); return new(_src.Skip((int)Math.Min(n, int.MaxValue))); }
        public Stream takeWhile(Predicate p) => new(_src.TakeWhile(x => p.test(x)));
        public Stream dropWhile(Predicate p) => new(_src.SkipWhile(x => p.test(x)));
        public IntStream mapToInt(ToIntFunction f) => new(_src.Select(x => f.applyAsInt(x)));
        public LongStream mapToLong(ToLongFunction f) => new(_src.Select(x => f.applyAsLong(x)));
        public DoubleStream mapToDouble(ToDoubleFunction f) => new(_src.Select(x => f.applyAsDouble(x)));
        public void forEach(Consumer c) { foreach (var x in _src) c.accept(x); }
        public void forEachOrdered(Consumer c) => forEach(c);
        public long count() => _src.LongCount();
        public java.util.List toList() => java.util.ImmutableList.Wrap(_src.ToArray());
        public object?[] toArray() => _src.ToArray();
        public object?[] toArray(IntFunction gen) { var a = _src.ToArray(); var r = (object?[])gen.apply(a.Length)!; Array.Copy(a, r, a.Length); return r; }
        public object? collect(Collector c) => Collectors.Run(c, _src);
        public object? collect(Supplier s, BiConsumer acc, BiConsumer comb) { var r = s.get(); foreach (var x in _src) acc.accept(r, x); return r; }
        public bool anyMatch(Predicate p) => _src.Any(x => p.test(x));
        public bool allMatch(Predicate p) => _src.All(x => p.test(x));
        public bool noneMatch(Predicate p) => !_src.Any(x => p.test(x));
        public java.util.Optional findFirst() { foreach (var x in _src) return java.util.Optional.of(x); return java.util.Optional.empty(); }
        public java.util.Optional findAny() => findFirst();
        public java.util.Optional min(Comparator c) { bool any = false; object? best = null; foreach (var x in _src) { if (!any || c.compare(x, best) < 0) best = x; any = true; } return any ? java.util.Optional.of(best) : java.util.Optional.empty(); }
        public java.util.Optional max(Comparator c) { bool any = false; object? best = null; foreach (var x in _src) { if (!any || c.compare(x, best) > 0) best = x; any = true; } return any ? java.util.Optional.of(best) : java.util.Optional.empty(); }
        public object? reduce(object? id, BinaryOperator op) { var acc = id; foreach (var x in _src) acc = op.apply(acc, x); return acc; }
        public java.util.Optional reduce(BinaryOperator op) { bool any = false; object? acc = null; foreach (var x in _src) { acc = any ? op.apply(acc, x) : x; any = true; } return any ? java.util.Optional.of(acc) : java.util.Optional.empty(); }
        public object? reduce(object? id, BiFunction acc, BinaryOperator comb) { var r = id; foreach (var x in _src) r = acc.apply(r, x); return r; }
        public Stream parallel() => this;
        public Stream sequential() => this;
        public Stream unordered() => this;
        public java.util.Iterator iterator() => new java.util.ArrayList(_src.ToList()).iterator();
        public void close() { }
    }

    public class IntStream
    {
        readonly IEnumerable<int> _src;
        public IntStream(IEnumerable<int> src) { _src = src; }
        public static IntStream range(int a, int b) => new(a >= b ? Array.Empty<int>() : Enumerable.Range(a, b - a));
        public static IntStream rangeClosed(int a, int b) => new(a > b ? Array.Empty<int>() : Enumerable.Range(a, b - a + 1));
        public static IntStream of(int[] a) => new(a);
        public static IntStream of(int a) => new(new[] { a });
        public static IntStream empty() => new(Array.Empty<int>());
        public int sum() { int s = 0; foreach (var x in _src) s = unchecked(s + x); return s; }
        public long count() => _src.LongCount();
        public int[] toArray() => _src.ToArray();
        public IntStream map(IntUnaryOperator f) => new(_src.Select(f.applyAsInt));
        public IntStream filter(IntPredicate p) => new(_src.Where(p.test));
        public Stream mapToObj(IntFunction f) => new(_src.Select(x => f.apply(x)));
        public LongStream mapToLong(IntToLongFunction f) => new(_src.Select(f.applyAsLong));
        public DoubleStream mapToDouble(IntToDoubleFunction f) => new(_src.Select(f.applyAsDouble));
        public LongStream asLongStream() => new(_src.Select(x => (long)x));
        public DoubleStream asDoubleStream() => new(_src.Select(x => (double)x));
        public Stream boxed() => new(_src.Select(x => (object?)x));
        public IntStream sorted() { var a = _src.ToArray(); Array.Sort(a); return new(a); }
        public IntStream distinct() => new(_src.Distinct());
        public IntStream limit(long n) => new(_src.Take((int)n));
        public IntStream skip(long n) => new(_src.Skip((int)n));
        public void forEach(IntConsumer c) { foreach (var x in _src) c.accept(x); }
        public bool anyMatch(IntPredicate p) => _src.Any(p.test);
        public bool allMatch(IntPredicate p) => _src.All(p.test);
        public bool noneMatch(IntPredicate p) => !_src.Any(p.test);
        public java.util.OptionalInt max() { bool any = false; int m = 0; foreach (var x in _src) { if (!any || x > m) m = x; any = true; } return any ? java.util.OptionalInt.of(m) : java.util.OptionalInt.empty(); }
        public java.util.OptionalInt min() { bool any = false; int m = 0; foreach (var x in _src) { if (!any || x < m) m = x; any = true; } return any ? java.util.OptionalInt.of(m) : java.util.OptionalInt.empty(); }
        public java.util.OptionalDouble average() { long s = 0, n = 0; foreach (var x in _src) { s += x; n++; } return n == 0 ? java.util.OptionalDouble.empty() : java.util.OptionalDouble.of((double)s / n); }
        public java.util.OptionalInt findFirst() { foreach (var x in _src) return java.util.OptionalInt.of(x); return java.util.OptionalInt.empty(); }
        public int reduce(int id, IntBinaryOperator op) { var acc = id; foreach (var x in _src) acc = op.applyAsInt(acc, x); return acc; }
    }
    public class LongStream
    {
        readonly IEnumerable<long> _src;
        public LongStream(IEnumerable<long> src) { _src = src; }
        public static LongStream range(long a, long b) => new(RangeL(a, b));
        static IEnumerable<long> RangeL(long a, long b) { for (long i = a; i < b; i++) yield return i; }
        public long sum() { long s = 0; foreach (var x in _src) s = unchecked(s + x); return s; }
        public long count() => _src.LongCount();
        public long[] toArray() => _src.ToArray();
        public Stream boxed() => new(_src.Select(x => (object?)x));
        public java.util.OptionalLong max() => _src.Any() ? java.util.OptionalLong.of(_src.Max()) : java.util.OptionalLong.empty();
        public java.util.OptionalLong min() => _src.Any() ? java.util.OptionalLong.of(_src.Min()) : java.util.OptionalLong.empty();
    }
    public class DoubleStream
    {
        readonly IEnumerable<double> _src;
        public DoubleStream(IEnumerable<double> src) { _src = src; }
        /// JDK: DoubleStream.sum uses Kahan (compensated) summation
        public double sum()
        {
            double sum = 0, c = 0, simple = 0;
            foreach (var x in _src) { simple += x; double y = x - c; double t = sum + y; c = (t - sum) - y; sum = t; }
            return double.IsNaN(sum) && double.IsInfinity(simple) ? simple : sum;
        }
        public long count() => _src.LongCount();
        public double[] toArray() => _src.ToArray();
        public Stream boxed() => new(_src.Select(x => (object?)x));
        public java.util.OptionalDouble average() { var a = _src.ToArray(); return a.Length == 0 ? java.util.OptionalDouble.empty() : java.util.OptionalDouble.of(new DoubleStream(a).sum() / a.Length); }
        public java.util.OptionalDouble max() { bool any = false; double m = 0; foreach (var x in _src) { if (!any || Rt.JDouble.compare(x, m) > 0) m = x; any = true; } return any ? java.util.OptionalDouble.of(m) : java.util.OptionalDouble.empty(); }
        public java.util.OptionalDouble min() { bool any = false; double m = 0; foreach (var x in _src) { if (!any || Rt.JDouble.compare(x, m) < 0) m = x; any = true; } return any ? java.util.OptionalDouble.of(m) : java.util.OptionalDouble.empty(); }
    }
}

namespace java.util
{
    /// java.util.Locale: identity only. NOTE: formatting is always Locale.ROOT style ('.' decimal, ',' grouping, invariant case
    /// mapping) whatever locale is passed; the JVM formats e.g. Locale.GERMANY with ',' decimals.
    public sealed class Locale : java.io.Serializable
    {
        readonly string _lang, _country, _script, _variant; internal Rt.NumSymbols? Symbols;
        public Locale(string lang) : this(lang, "") { }
        public Locale(string lang, string country) : this(lang, country, "") { }
        public Locale(string lang, string country, string variant) : this(lang, "", country, variant) { }
        Locale(string lang, string script, string country, string variant)
        {
            Rt.Nn(lang); Rt.Nn(country); Rt.Nn(variant); lang = lang.ToLowerInvariant();
            _lang = lang switch { "iw" => "he", "ji" => "yi", "in" => "id", _ => lang }; _country = country.ToUpperInvariant(); _variant = variant;
            _script = script.Length == 4 ? char.ToUpperInvariant(script[0]) + script[1..].ToLowerInvariant() : "";
        }
        public static readonly Locale ROOT = new(""), ENGLISH = new("en"), US = new("en", "US"), UK = new("en", "GB"), GERMAN = new("de"), GERMANY = new("de", "DE"), FRENCH = new("fr"), FRANCE = new("fr", "FR"),
            ITALIAN = new("it"), ITALY = new("it", "IT"), JAPANESE = new("ja"), JAPAN = new("ja", "JP"), KOREAN = new("ko"), KOREA = new("ko", "KR"), CHINESE = new("zh"), CHINA = new("zh", "CN"), TAIWAN = new("zh", "TW"),
            CANADA = new("en", "CA"), CANADA_FRENCH = new("fr", "CA"), SIMPLIFIED_CHINESE = CHINA, TRADITIONAL_CHINESE = TAIWAN, PRC = CHINA;

        public sealed class Category : java.lang.Enum
        {
            Category(string n, int o) : base(n, o) { }
            public static readonly Category DISPLAY = new("DISPLAY", 0), FORMAT = new("FORMAT", 1);
            public static Category[] values() => new[] { DISPLAY, FORMAT };
        }
        /// The JVM takes the default from the computer (or -Duser.language); here it is the application's current culture, or
        /// J2NET_LOCALE (a language tag). Read once; Locale.setDefault changes it.
        static Locale _base = null!, _display = null!, _format = null!;   // setDefault(category, x) leaves getDefault() alone
        static Locale()
        {
            if (Environment.GetEnvironmentVariable("J2NET_LOCALE") is { Length: > 0 } tag) { _base = _display = _format = forLanguageTag(tag); return; }
            _format = From(System.Globalization.CultureInfo.CurrentCulture); _base = _display = From(System.Globalization.CultureInfo.CurrentUICulture);
        }
        static Locale From(System.Globalization.CultureInfo c) => c.Name.Length == 0 ? US : forLanguageTag(c.Name);
        internal static Locale Format => _format;
        public static Locale getDefault() => _base;
        public static Locale getDefault(Category c) => Rt.Nn(c) == (object)Category.FORMAT ? _format : _display;
        public static void setDefault(Locale l) { Rt.Nn(l); _base = _display = _format = l; }
        public static void setDefault(Category c, Locale l) { Rt.Nn(c); Rt.Nn(l); if (c == Category.FORMAT) _format = l; else _display = l; }
        public static Locale of(string lang) => new(lang);
        public static Locale of(string lang, string country) => new(lang, country);
        public static Locale of(string lang, string country, string variant) => new(lang, country, variant);
        public static Locale forLanguageTag(string tag)
        {
            var p = tag.Split('-', '_'); string script = "", country = ""; int i = 1;
            if (i < p.Length && p[i].Length == 4 && char.IsLetter(p[i][0])) script = p[i++];
            if (i < p.Length && (p[i].Length == 2 || p[i].Length == 3 && char.IsDigit(p[i][0]))) country = p[i];
            return new(p[0] == "und" ? "" : p[0], script, country, "");
        }
        public string getLanguage() => _lang;
        public string getCountry() => _country;
        public string getScript() => _script;
        public string getVariant() => _variant;
        public string toLanguageTag() => (_lang.Length == 0 ? "und" : _lang) + (_script.Length == 0 ? "" : "-" + _script) + (_country.Length == 0 ? "" : "-" + _country) + (_variant.Length == 0 ? "" : "-" + _variant);
        public override string ToString()
        {
            if (_lang.Length == 0 && _country.Length == 0) return "";
            var s = _lang; bool more = _variant.Length > 0 || _script.Length > 0;
            if (_country.Length > 0 || more) s += "_" + _country;
            if (_variant.Length > 0) s += "_" + _variant;
            if (_script.Length > 0) s += (_variant.Length > 0 ? "_#" : "_#") + _script;
            return s;
        }
        public override bool Equals(object? o) => o is Locale l && l._lang == _lang && l._country == _country && l._script == _script && l._variant == _variant;
        public override int GetHashCode() => Rt.Hash(ToString());
    }
}

namespace java.util
{
    /// java.util.IdentityHashMap: keys and values compared by reference (==), System.identityHashCode hashing.
    /// NOTE: iteration = insertion order (the JDK's order follows identity hash codes, which differ on every JVM run, so no
    /// target order exists); hashCode/equals follow the JDK (identity sums / reference comparison).
    public class IdentityHashMap : AbstractMap, java.lang.Cloneable, java.io.Serializable
    {
        static readonly object NullKey = new();
        readonly System.Collections.Generic.Dictionary<object, System.Collections.Generic.LinkedListNode<AbstractMap.SimpleEntry>> _idx = new(System.Collections.Generic.ReferenceEqualityComparer.Instance);
        readonly System.Collections.Generic.LinkedList<AbstractMap.SimpleEntry> _order = new();
        int _mod;
        public IdentityHashMap() { }
        public IdentityHashMap(int expectedMaxSize) { if (expectedMaxSize < 0) throw new java.lang.IllegalArgumentException("expectedMaxSize is negative: " + expectedMaxSize); }
        public IdentityHashMap(Map m) { putAll(m); }
        static object K(object? k) => k ?? NullKey;
        public override int size() => _idx.Count;
        public override bool containsKey(object? k) => _idx.ContainsKey(K(k));
        public override bool containsValue(object? v) { foreach (var e in _order) if (ReferenceEquals(e.getValue(), v)) return true; return false; }
        public override object? get(object? k) => _idx.TryGetValue(K(k), out var n) ? n.Value.getValue() : null;
        public override object? put(object? k, object? v)
        {
            if (_idx.TryGetValue(K(k), out var n)) return n.Value.setValue(v);
            _idx[K(k)] = _order.AddLast(new AbstractMap.SimpleEntry(k, v)); _mod++;
            return null;
        }
        public override object? remove(object? k)
        {
            if (!_idx.Remove(K(k), out var n)) return null;
            _order.Remove(n); _mod++;
            return n.Value.getValue();
        }
        public override void clear() { _idx.Clear(); _order.Clear(); _mod++; }
        public override Set entrySet() => new ES(this);
        public override bool equals(object? o)
        {
            if (ReferenceEquals(o, this)) return true;
            if (o is IdentityHashMap m) { if (m.size() != size()) return false; foreach (var e in _order) if (!m._idx.TryGetValue(K(e.getKey()), out var n) || !ReferenceEquals(n.Value.getValue(), e.getValue())) return false; return true; }
            return base.equals(o);
        }
        public override int hashCode() { int h = 0; foreach (var e in _order) h = unchecked(h + (Rt.JSystem.identityHashCode(e.getKey()) ^ Rt.JSystem.identityHashCode(e.getValue()))); return h; }
        public virtual object clone() { var c = new IdentityHashMap(); foreach (var e in _order) c.put(e.getKey(), e.getValue()); return c; }
        sealed class ES(IdentityHashMap m) : AbstractSet
        {
            public override int size() => m.size();
            public override Iterator iterator() => new It(m);
            public override void clear() => m.clear();
        }
        sealed class It(IdentityHashMap m) : Iterator
        {
            System.Collections.Generic.LinkedListNode<AbstractMap.SimpleEntry>? _next = m._order.First, _last;
            int _exp = m._mod;
            public bool hasNext() => _next is not null;
            public object? next()
            {
                if (_exp != m._mod) throw new ConcurrentModificationException();
                if (_next is null) throw new NoSuchElementException();
                _last = _next; _next = _next.Next; return _last.Value;
            }
            public void remove()
            {
                if (_last is null) throw new java.lang.IllegalStateException();
                if (_exp != m._mod) throw new ConcurrentModificationException();
                m.remove(_last.Value.getKey()); _exp = m._mod; _last = null;
            }
        }
    }
}

namespace java.util
{
    /// java.util.WeakHashMap (clean-room, SPEC.md section 6): bucket placement, growth and iteration order as observed
    /// on the JVM (new entries at the bucket front, growth re-pushes entries bucket by bucket, iteration from the last
    /// bucket down). NOTE: keys are held strongly, so entries are never expunged; while the keys are still referenced
    /// elsewhere this is the same map. A null key's position differs (the JVM's is per-run random).
    public class WeakHashMap : AbstractMap
    {
        sealed class Slot(object? k, object? v, int code, Slot? next) : AbstractMap.SimpleEntry(k, v)
        {
            internal readonly int Code = code;
            internal Slot? Next = next;
        }

        Slot?[] _buckets;
        int _count, _limit, _mods;
        readonly float _load;
        Set? _entries;

        public WeakHashMap(int initialCapacity, float loadFactor)
        {
            if (initialCapacity < 0) throw new java.lang.IllegalArgumentException("Illegal Initial Capacity: " + initialCapacity);
            if (!(loadFactor > 0)) throw new java.lang.IllegalArgumentException("Illegal Load factor: " + Rt.Str(loadFactor));
            int cap = Pow2.AtLeast(Math.Min(initialCapacity, Pow2.Max));
            _buckets = new Slot?[cap];
            _load = loadFactor;
            _limit = (int)(cap * loadFactor);
        }
        public WeakHashMap(int initialCapacity) : this(initialCapacity, 0.75f) { }
        public WeakHashMap() : this(16, 0.75f) { }
        public WeakHashMap(Map m) : this(Math.Max(HashMap.CalcCapacity(m.size()), 16), 0.75f) { putAll(m); }

        /// bit mixing applied to hashCode before bucket selection (observed: 1000 -> 977, 1185 -> 1250)
        static int Mix(object? k)
        {
            uint h = (uint)(k is null ? 0 : Rt.Hash(k));
            h ^= (h >> 20) ^ (h >> 12);
            return (int)(h ^ (h >> 7) ^ (h >> 4));
        }
        static bool Same(object? a, object? b) => ReferenceEquals(a, b) || (a is not null && Rt.Eq(a, b));

        Slot? Locate(object? k)
        {
            int code = Mix(k);
            for (var s = _buckets[code & (_buckets.Length - 1)]; s is not null; s = s.Next) if (s.Code == code && Same(k, s.getKey())) return s;
            return null;
        }

        /// re-push every entry, bucket 0 upward and each chain front to back, onto the front of its bucket in `to`
        static void Spill(Slot?[] from, Slot?[] to)
        {
            for (int b = 0; b < from.Length; b++)
            {
                var s = from[b]; from[b] = null;
                while (s is not null)
                {
                    var rest = s.Next;
                    int i = s.Code & (to.Length - 1);
                    s.Next = to[i]; to[i] = s;
                    s = rest;
                }
            }
        }
        /// grow to `capacity`; if the map is small relative to its threshold the entries go back into the old array
        void Regrow(int capacity)
        {
            var old = _buckets;
            if (old.Length == Pow2.Max) { _limit = int.MaxValue; return; }
            var bigger = new Slot?[capacity];
            Spill(old, bigger);
            _buckets = bigger;
            if (_count >= _limit / 2) _limit = (int)(capacity * _load);
            else { Spill(bigger, old); _buckets = old; }
        }

        public override int size() => _count;
        public override bool isEmpty() => _count == 0;
        public override object? get(object? k) => Locate(k)?.getValue();
        public override bool containsKey(object? k) => Locate(k) is not null;
        public override object? put(object? k, object? v)
        {
            var hit = Locate(k);
            if (hit is not null) { var was = hit.getValue(); if (!ReferenceEquals(v, was)) hit.setValue(v); return was; }
            _mods++;
            int code = Mix(k), i = code & (_buckets.Length - 1);
            _buckets[i] = new Slot(k, v, code, _buckets[i]);
            if (++_count > _limit) Regrow(_buckets.Length * 2);
            return null;
        }
        /// a batch larger than the threshold first grows the table to fit it (subject to the small-map rule above)
        public override void putAll(Map m)
        {
            int n = m.size();
            if (n == 0) return;
            if (n > _limit)
            {
                int want = (int)(n / _load);
                if (want > Pow2.Max) want = Pow2.Max;
                int cap = _buckets.Length;
                while (cap < want) cap <<= 1;
                if (cap > _buckets.Length) Regrow(cap);
            }
            var it = m.entrySet().iterator();
            while (it.hasNext()) { var e = (Map.Entry)it.next()!; put(e.getKey(), e.getValue()); }
        }
        public override object? remove(object? k)
        {
            int code = Mix(k), i = code & (_buckets.Length - 1);
            Slot? before = null;
            for (var s = _buckets[i]; s is not null; before = s, s = s.Next)
            {
                if (s.Code != code || !Same(k, s.getKey())) continue;
                if (before is null) _buckets[i] = s.Next; else before.Next = s.Next;
                _mods++; _count--;
                return s.getValue();
            }
            return null;
        }
        public override void clear() { Array.Clear(_buckets); _mods++; _count = 0; }
        public override bool containsValue(object? v)
        {
            for (int b = _buckets.Length - 1; b >= 0; b--)
                for (var s = _buckets[b]; s is not null; s = s.Next) if (v is null ? s.getValue() is null : Rt.Eq(v, s.getValue())) return true;
            return false;
        }
        public override Set entrySet() => _entries ??= new Entries(this);

        sealed class Entries(WeakHashMap m) : AbstractSet
        {
            public override int size() => m._count;
            public override Iterator iterator() => new Walker(m);
            public override void clear() => m.clear();
            public override bool contains(object? o) => o is Map.Entry e && m.Locate(e.getKey()) is { } s && s.Equals(e);
            public override bool remove(object? o)
            {
                if (o is not Map.Entry e || m.Locate(e.getKey()) is not { } s || !s.Equals(e)) return false;
                m.remove(e.getKey()); return true;
            }
        }
        /// highest bucket first; the next entry is found on demand (hasNext) and handed out by next
        sealed class Walker(WeakHashMap m) : Iterator
        {
            int _bucket = m._count == 0 ? 0 : m._buckets.Length, _expect = m._mods;
            Slot? _pending, _last;
            bool _primed;
            public bool hasNext()
            {
                if (_primed) return _pending is not null;
                var b = m._buckets;
                var s = _pending;
                while (s is null && _bucket > 0) s = b[--_bucket];
                _pending = s; _primed = s is not null;
                return s is not null;
            }
            public object? next()
            {
                if (m._mods != _expect) throw new ConcurrentModificationException();
                if (!hasNext()) throw new NoSuchElementException();
                _last = _pending!;
                _pending = _last.Next; _primed = _pending is not null;
                return _last;
            }
            public void remove()
            {
                if (_last is null) throw new java.lang.IllegalStateException();
                if (m._mods != _expect) throw new ConcurrentModificationException();
                m.remove(_last.getKey());
                _expect = m._mods; _last = null;
            }
            public void forEachRemaining(Consumer a) { Rt.Nn(a); while (hasNext()) a.accept(next()); }
        }
    }
}

