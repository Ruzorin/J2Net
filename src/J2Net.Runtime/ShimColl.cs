// JDK shim: java.util collection interfaces, Abstract* bases (Java toString/equals/hashCode rules), ArrayList,
// LinkedList, ArrayDeque, PriorityQueue (Java's binary heap, so iteration/toString order matches), immutable List/Set/Map.of,
// Collections, Arrays, Comparator, Optional, StringJoiner, Random (Java LCG), UUID. Erased Java signatures (Object) everywhere.
using System.Globalization;
using System.Text;
using J2Net;
using java.util.function;
using JIt = java.util.Iterator;

namespace java.util
{
    public class NoSuchElementException : java.lang.RuntimeException { public NoSuchElementException() { } public NoSuchElementException(string? m) : base(m) { } }
    public class ConcurrentModificationException : java.lang.RuntimeException { public ConcurrentModificationException() { } public ConcurrentModificationException(string? m) : base(m) { } }
    public interface RandomAccess { }

    public interface Iterator
    {
        bool hasNext(); object? next();
        void remove() => throw new java.lang.UnsupportedOperationException("remove");
        void forEachRemaining(Consumer action) { Rt.Nn(action); while (hasNext()) action.accept(next()); }
    }
    /// java.util.PrimitiveIterator (fastutil's IntIterator/LongIterator/... extend OfInt/OfLong/OfDouble)
    public interface PrimitiveIterator : Iterator
    {
        void forEachRemaining(object? action) => throw new java.lang.UnsupportedOperationException("forEachRemaining");
        public interface OfInt : PrimitiveIterator { int nextInt(); }
        public interface OfLong : PrimitiveIterator { long nextLong(); }
        public interface OfDouble : PrimitiveIterator { double nextDouble(); }
    }
    public interface ListIterator : Iterator
    {
        bool hasPrevious(); object? previous(); int nextIndex(); int previousIndex(); void set(object? e); void add(object? e);
    }

    public interface Collection : java.lang.Iterable
    {
        int size(); bool isEmpty(); bool contains(object? o); object?[] toArray(); object?[] toArray(object?[] a);
        bool add(object? o); bool remove(object? o); bool containsAll(Collection c); bool addAll(Collection c);
        bool removeAll(Collection c); bool retainAll(Collection c); void clear();
        bool removeIf(Predicate filter)
        {
            Rt.Nn(filter); bool removed = false; var it = iterator();
            while (it.hasNext()) if (filter.test(it.next())) { it.remove(); removed = true; }
            return removed;
        }
        java.util.stream.Stream stream() => java.util.stream.Stream.Over(this);
        java.util.stream.Stream parallelStream() => stream();
        object?[] toArray(IntFunction generator) => toArray((object?[])generator.apply(0)!);
    }
    public interface SequencedCollection : Collection
    {
        object? getFirst() { var it = iterator(); return it.hasNext() ? it.next() : throw new NoSuchElementException(); }
        object? getLast() { object? last = null; var it = iterator(); if (!it.hasNext()) throw new NoSuchElementException(); while (it.hasNext()) last = it.next(); return last; }
    }
    public interface List : SequencedCollection
    {
        object? get(int i); object? set(int i, object? v); void add(int i, object? v); object? remove(int i);
        int indexOf(object? o); int lastIndexOf(object? o); ListIterator listIterator(); ListIterator listIterator(int i);
        List subList(int from, int to); bool addAll(int i, Collection c);
        void sort(Comparator? c) { var a = toArray(); Arrays.sort(a, c); var it = listIterator(); foreach (var e in a) { it.next(); it.set(e); } }
        void replaceAll(UnaryOperator op) { Rt.Nn(op); var li = listIterator(); while (li.hasNext()) li.set(op.apply(li.next())); }
        void addFirst(object? e) => add(0, e);
        void addLast(object? e) => add(e);
        object? removeFirst() => isEmpty() ? throw new NoSuchElementException() : remove(0);
        object? removeLast() => isEmpty() ? throw new NoSuchElementException() : remove(size() - 1);
        List reversed() { var l = new ArrayList(this); Collections.reverse(l); return l; }
        static List of() => ImmutableList.Of();
        static List of(object? a) => ImmutableList.Of(a);
        static List of(object? a, object? b) => ImmutableList.Of(a, b);
        static List of(object? a, object? b, object? c) => ImmutableList.Of(a, b, c);
        static List of(object? a, object? b, object? c, object? d) => ImmutableList.Of(a, b, c, d);
        static List of(object? a, object? b, object? c, object? d, object? e) => ImmutableList.Of(a, b, c, d, e);
        static List of(object? a, object? b, object? c, object? d, object? e, object? f) => ImmutableList.Of(a, b, c, d, e, f);
        static List of(object? a, object? b, object? c, object? d, object? e, object? f, object? g) => ImmutableList.Of(a, b, c, d, e, f, g);
        static List of(object? a, object? b, object? c, object? d, object? e, object? f, object? g, object? h) => ImmutableList.Of(a, b, c, d, e, f, g, h);
        static List of(object? a, object? b, object? c, object? d, object? e, object? f, object? g, object? h, object? i) => ImmutableList.Of(a, b, c, d, e, f, g, h, i);
        static List of(object? a, object? b, object? c, object? d, object? e, object? f, object? g, object? h, object? i, object? j) => ImmutableList.Of(a, b, c, d, e, f, g, h, i, j);
        static List of(object?[] a) => ImmutableList.Of((object?[])a.Clone());
        static List copyOf(Collection c) => c is ImmutableList il ? il : ImmutableList.Of(c.toArray());
    }
    public interface Set : Collection
    {
        static Set of() => ImmutableSet.Of();
        static Set of(object? a) => ImmutableSet.Of(a);
        static Set of(object? a, object? b) => ImmutableSet.Of(a, b);
        static Set of(object? a, object? b, object? c) => ImmutableSet.Of(a, b, c);
        static Set of(object? a, object? b, object? c, object? d) => ImmutableSet.Of(a, b, c, d);
        static Set of(object? a, object? b, object? c, object? d, object? e) => ImmutableSet.Of(a, b, c, d, e);
        static Set of(object? a, object? b, object? c, object? d, object? e, object? f) => ImmutableSet.Of(a, b, c, d, e, f);
        static Set of(object? a, object? b, object? c, object? d, object? e, object? f, object? g) => ImmutableSet.Of(a, b, c, d, e, f, g);
        static Set of(object? a, object? b, object? c, object? d, object? e, object? f, object? g, object? h) => ImmutableSet.Of(a, b, c, d, e, f, g, h);
        static Set of(object? a, object? b, object? c, object? d, object? e, object? f, object? g, object? h, object? i) => ImmutableSet.Of(a, b, c, d, e, f, g, h, i);   // 
        static Set of(object? a, object? b, object? c, object? d, object? e, object? f, object? g, object? h, object? i, object? j) => ImmutableSet.Of(a, b, c, d, e, f, g, h, i, j);   // 
        static Set of(object?[] a) => ImmutableSet.Of(a);
        static Set copyOf(Collection c) => c is ImmutableSet s ? s : ImmutableSet.Dedup(c.toArray());
    }
    public interface SortedSet : Set, SequencedCollection { object? first(); object? last(); Comparator? comparator(); SortedSet headSet(object? to); SortedSet tailSet(object? from); SortedSet subSet(object? from, object? to); }
    public interface NavigableSet : SortedSet
    {
        object? lower(object? e); object? floor(object? e); object? ceiling(object? e); object? higher(object? e);
        object? pollFirst(); object? pollLast(); NavigableSet descendingSet(); Iterator descendingIterator();
        NavigableSet headSet(object? to, bool incl); NavigableSet tailSet(object? from, bool incl); NavigableSet subSet(object? from, bool fromIncl, object? to, bool toIncl);
        NavigableSet reversed() => descendingSet();
    }
    public interface Queue : Collection { bool offer(object? e); object? poll(); object? peek(); object? element(); object? remove(); }
    public interface Deque : Queue, SequencedCollection
    {
        void addFirst(object? e); void addLast(object? e); bool offerFirst(object? e); bool offerLast(object? e);
        object? removeFirst(); object? removeLast(); object? pollFirst(); object? pollLast(); object? getFirst(); object? getLast();
        object? peekFirst(); object? peekLast(); void push(object? e); object? pop(); Iterator descendingIterator();
        bool removeFirstOccurrence(object? o); bool removeLastOccurrence(object? o);
    }

    public interface Map
    {
        int size(); bool isEmpty(); bool containsKey(object? k); bool containsValue(object? v); object? get(object? k);
        object? put(object? k, object? v); object? remove(object? k); void putAll(Map m); void clear();
        Set keySet(); Collection values(); Set entrySet();
        object? getOrDefault(object? k, object? d) { object? v; return (v = get(k)) != null || containsKey(k) ? v : d; }
        void forEach(BiConsumer action)
        {
            Rt.Nn(action); var it = entrySet().iterator();
            while (it.hasNext()) { var e = (Entry)it.next()!; action.accept(e.getKey(), e.getValue()); }
        }
        void replaceAll(BiFunction f)
        {
            Rt.Nn(f); var it = entrySet().iterator();
            while (it.hasNext()) { var e = (Entry)it.next()!; e.setValue(f.apply(e.getKey(), e.getValue())); }
        }
        object? putIfAbsent(object? k, object? v) { var cur = get(k); if (cur == null) cur = put(k, v); return cur; }
        bool remove(object? k, object? v) { var cur = get(k); if (!Rt.Eq(cur, v) || (cur == null && !containsKey(k))) return false; remove(k); return true; }
        bool replace(object? k, object? ov, object? nv) { var cur = get(k); if (!Rt.Eq(cur, ov) || (cur == null && !containsKey(k))) return false; put(k, nv); return true; }
        object? replace(object? k, object? v) { object? cur; if ((cur = get(k)) != null || containsKey(k)) cur = put(k, v); return cur; }
        object? computeIfAbsent(object? k, Function f)
        {
            Rt.Nn(f); object? v;
            if ((v = get(k)) == null) { var nv = f.apply(k); if (nv != null) { put(k, nv); return nv; } }
            return v;
        }
        object? computeIfPresent(object? k, BiFunction f)
        {
            Rt.Nn(f); object? ov;
            if ((ov = get(k)) != null) { var nv = f.apply(k, ov); if (nv != null) { put(k, nv); return nv; } remove(k); }
            return null;
        }
        object? compute(object? k, BiFunction f)
        {
            Rt.Nn(f); var ov = get(k); var nv = f.apply(k, ov);
            if (nv == null) { if (ov != null || containsKey(k)) { remove(k); } return null; }
            put(k, nv); return nv;
        }
        object? merge(object? k, object? v, BiFunction f)
        {
            Rt.Nn(f); Rt.Nn(v); var ov = get(k);
            var nv = ov == null ? v : f.apply(ov, v);
            if (nv == null) remove(k); else put(k, nv);
            return nv;
        }

        public interface Entry
        {
            object? getKey(); object? getValue(); object? setValue(object? v);
            static Comparator comparingByKey() => new Cmp.ByKey(null);
            static Comparator comparingByValue() => new Cmp.ByValue(null);
            static Comparator comparingByKey(Comparator c) => new Cmp.ByKey(c);
            static Comparator comparingByValue(Comparator c) => new Cmp.ByValue(c);
            static Entry copyOf(Entry e) => new KeyValueHolder(e.getKey(), e.getValue());
        }

        static Map of() => ImmutableMap.Of();
        static Map of(object? k1, object? v1) => ImmutableMap.Of(k1, v1);
        static Map of(object? k1, object? v1, object? k2, object? v2) => ImmutableMap.Of(k1, v1, k2, v2);
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3);
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4);
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4, object? k5, object? v5) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4, k5, v5);
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4, object? k5, object? v5, object? k6, object? v6) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4, k5, v5, k6, v6);
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4, object? k5, object? v5, object? k6, object? v6, object? k7, object? v7) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4, k5, v5, k6, v6, k7, v7);   // 
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4, object? k5, object? v5, object? k6, object? v6, object? k7, object? v7, object? k8, object? v8) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4, k5, v5, k6, v6, k7, v7, k8, v8);   // 
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4, object? k5, object? v5, object? k6, object? v6, object? k7, object? v7, object? k8, object? v8, object? k9, object? v9) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4, k5, v5, k6, v6, k7, v7, k8, v8, k9, v9);   // 
        static Map of(object? k1, object? v1, object? k2, object? v2, object? k3, object? v3, object? k4, object? v4, object? k5, object? v5, object? k6, object? v6, object? k7, object? v7, object? k8, object? v8, object? k9, object? v9, object? k10, object? v10) => ImmutableMap.Of(k1, v1, k2, v2, k3, v3, k4, v4, k5, v5, k6, v6, k7, v7, k8, v8, k9, v9, k10, v10);   // 
        static Map ofEntries(Entry[] es) { var a = new object?[es.Length * 2]; for (int i = 0; i < es.Length; i++) { a[2 * i] = es[i].getKey(); a[2 * i + 1] = es[i].getValue(); } return ImmutableMap.Of(a); }
        static Entry entry(object? k, object? v) => new KeyValueHolder(Rt.Nn(k), Rt.Nn(v));
        static Map copyOf(Map m) { if (m is ImmutableMap im) return im; var a = new List<object?>(); var it = m.entrySet().iterator(); while (it.hasNext()) { var e = (Entry)it.next()!; a.Add(e.getKey()); a.Add(e.getValue()); } return ImmutableMap.Of(a.ToArray()); }
    }
    public interface SortedMap : Map
    {
        Comparator? comparator(); object? firstKey(); object? lastKey(); SortedMap headMap(object? to); SortedMap tailMap(object? from); SortedMap subMap(object? from, object? to);
    }
    public interface NavigableMap : SortedMap
    {
        Map.Entry? firstEntry(); Map.Entry? lastEntry(); Map.Entry? pollFirstEntry(); Map.Entry? pollLastEntry();
        Map.Entry? lowerEntry(object? k); Map.Entry? floorEntry(object? k); Map.Entry? ceilingEntry(object? k); Map.Entry? higherEntry(object? k);
        object? lowerKey(object? k); object? floorKey(object? k); object? ceilingKey(object? k); object? higherKey(object? k);
        NavigableMap descendingMap(); NavigableSet navigableKeySet(); NavigableSet descendingKeySet();
        NavigableMap headMap(object? to, bool incl); NavigableMap tailMap(object? from, bool incl); NavigableMap subMap(object? from, bool fromIncl, object? to, bool toIncl);
        NavigableMap reversed() => descendingMap();
    }

    /// JDK: java.util.KeyValueHolder (Map.entry): immutable; toString k=v
    public sealed class KeyValueHolder(object? k, object? v) : Map.Entry
    {
        public object? getKey() => k; public object? getValue() => v;
        public object? setValue(object? x) => throw new java.lang.UnsupportedOperationException("not supported");
        public override bool Equals(object? o) => o is Map.Entry e && Rt.Eq(k, e.getKey()) && Rt.Eq(v, e.getValue());
        public override int GetHashCode() => Rt.Hash(k) ^ Rt.Hash(v);
        public override string ToString() => Rt.Str(k) + "=" + Rt.Str(v);
    }
    /// JDK: AbstractMap.SimpleEntry
    public class AbstractMap_SimpleEntry(object? k, object? v) : Map.Entry
    {
        object? _v = v;
        public virtual object? getKey() => k; public virtual object? getValue() => _v;
        public virtual object? setValue(object? x) { var o = _v; _v = x; return o; }
        public override bool Equals(object? o) => o is Map.Entry e && Rt.Eq(k, e.getKey()) && Rt.Eq(_v, e.getValue());
        public override int GetHashCode() => Rt.Hash(k) ^ Rt.Hash(_v);
        public override string ToString() => Rt.Str(k) + "=" + Rt.Str(_v);
    }

    // ================================================================== abstract bases

    public abstract class AbstractCollection : Collection
    {
        protected AbstractCollection() { }
        public abstract Iterator iterator();
        public abstract int size();
        public virtual bool isEmpty() => size() == 0;
        public virtual bool contains(object? o) { var it = iterator(); while (it.hasNext()) if (Rt.Eq(o, it.next())) return true; return false; }
        public virtual object?[] toArray() { var l = new List<object?>(size()); var it = iterator(); while (it.hasNext()) l.Add(it.next()); return l.ToArray(); }
        public virtual object?[] toArray(object?[] a)
        {
            var src = toArray();
            var r = a.Length >= src.Length ? a : (object?[])Array.CreateInstance(a.GetType().GetElementType()!, src.Length);
            Array.Copy(src, r, src.Length);
            if (r.Length > src.Length) r[src.Length] = null;
            return r;
        }
        public virtual bool add(object? o) => throw new java.lang.UnsupportedOperationException();
        public virtual bool remove(object? o)
        {
            var it = iterator();
            while (it.hasNext()) if (Rt.Eq(o, it.next())) { it.remove(); return true; }
            return false;
        }
        public virtual bool containsAll(Collection c) { var it = c.iterator(); while (it.hasNext()) if (!contains(it.next())) return false; return true; }
        public virtual bool addAll(Collection c) { bool m = false; var it = c.iterator(); while (it.hasNext()) if (add(it.next())) m = true; return m; }
        public virtual bool removeAll(Collection c) { Rt.Nn(c); bool m = false; var it = iterator(); while (it.hasNext()) if (c.contains(it.next())) { it.remove(); m = true; } return m; }
        public virtual bool retainAll(Collection c) { Rt.Nn(c); bool m = false; var it = iterator(); while (it.hasNext()) if (!c.contains(it.next())) { it.remove(); m = true; } return m; }
        public virtual void clear() { var it = iterator(); while (it.hasNext()) { it.next(); it.remove(); } }
        public virtual java.util.stream.Stream stream() => java.util.stream.Stream.Over(this);
        public virtual bool removeIf(Predicate filter) { Rt.Nn(filter); bool removed = false; var it = iterator(); while (it.hasNext()) if (filter.test(it.next())) { it.remove(); removed = true; } return removed; }
        public virtual void forEach(Consumer action) { Rt.Nn(action); var it = iterator(); while (it.hasNext()) action.accept(it.next()); }
        /// JDK: AbstractCollection.toString: [a, b] with "(this Collection)" for self references
        public virtual string toString()
        {
            var it = iterator(); if (!it.hasNext()) return "[]";
            var sb = new StringBuilder("[");
            for (;;) { var e = it.next(); sb.Append(ReferenceEquals(e, this) ? "(this Collection)" : Rt.Str(e)); if (!it.hasNext()) return sb.Append(']').ToString(); sb.Append(", "); }
        }
        public override string ToString() => toString();
        internal IEnumerable<object?> Enum() { var it = iterator(); while (it.hasNext()) yield return it.next(); }
    }

    public abstract class AbstractList : AbstractCollection, List
    {
        protected int modCount;
        protected AbstractList() { }
        public abstract object? get(int i);
        public virtual object? set(int i, object? v) => throw new java.lang.UnsupportedOperationException();
        public virtual void add(int i, object? v) => throw new java.lang.UnsupportedOperationException();
        public virtual object? remove(int i) => throw new java.lang.UnsupportedOperationException();
        public override bool add(object? o) { add(size(), o); return true; }
        public virtual int indexOf(object? o) { for (int i = 0, n = size(); i < n; i++) if (Rt.Eq(o, get(i))) return i; return -1; }
        public virtual int lastIndexOf(object? o) { for (int i = size() - 1; i >= 0; i--) if (Rt.Eq(o, get(i))) return i; return -1; }
        public override void clear() { removeRange(0, size()); }
        protected virtual void removeRange(int from, int to) { for (int i = to - 1; i >= from; i--) remove(i); }
        public virtual bool addAll(int i, Collection c) { var a = c.toArray(); foreach (var e in a) add(i++, e); return a.Length > 0; }
        public override Iterator iterator() => new Itr(this, 0);
        public virtual ListIterator listIterator() => new Itr(this, 0);
        public virtual ListIterator listIterator(int i) { if (i < 0 || i > size()) throw new java.lang.IndexOutOfBoundsException("Index: " + i); return new Itr(this, i); }
        public virtual List subList(int from, int to) { Rt.FromToIndex(from, to, size()); return new SubList(this, from, to); }
        public virtual void sort(Comparator? c) { var a = toArray(); Arrays.sort(a, c); for (int i = 0; i < a.Length; i++) set(i, a[i]); modCount++; }
        public virtual void replaceAll(UnaryOperator op) { Rt.Nn(op); for (int i = 0, n = size(); i < n; i++) set(i, op.apply(get(i))); }
        public virtual object? getFirst() => size() == 0 ? throw new NoSuchElementException() : get(0);
        public virtual object? getLast() => size() == 0 ? throw new NoSuchElementException() : get(size() - 1);
        public virtual object? removeFirst() => size() == 0 ? throw new NoSuchElementException() : remove(0);
        public virtual object? removeLast() => size() == 0 ? throw new NoSuchElementException() : remove(size() - 1);
        public virtual void addFirst(object? e) => add(0, e);
        public virtual void addLast(object? e) => add(size(), e);
        public virtual List reversed() { var l = new ArrayList(this); Collections.reverse(l); return l; }
        public virtual bool equals(object? o)
        {
            if (ReferenceEquals(o, this)) return true;
            if (o is not List l) return false;
            var a = iterator(); var b = l.iterator();
            while (a.hasNext() && b.hasNext()) if (!Rt.Eq(a.next(), b.next())) return false;
            return !(a.hasNext() || b.hasNext());
        }
        public virtual int hashCode() { int h = 1; var it = iterator(); while (it.hasNext()) h = unchecked(31 * h + Rt.Hash(it.next())); return h; }
        public override bool Equals(object? o) => equals(o);
        public override int GetHashCode() => hashCode();
        internal int ModCount => modCount;

        sealed class Itr(AbstractList l, int start) : ListIterator
        {
            int cursor = start, lastRet = -1, expected = l.modCount;
            void Chk() { if (l.modCount != expected) throw new ConcurrentModificationException(); }
            public bool hasNext() => cursor != l.size();
            public object? next()
            {
                Chk(); int i = cursor;
                if (i >= l.size()) throw new NoSuchElementException();
                var v = l.get(i); lastRet = i; cursor = i + 1; return v;
            }
            public bool hasPrevious() => cursor != 0;
            public object? previous() { Chk(); int i = cursor - 1; if (i < 0) throw new NoSuchElementException(); var v = l.get(i); lastRet = cursor = i; return v; }
            public int nextIndex() => cursor;
            public int previousIndex() => cursor - 1;
            public void remove()
            {
                if (lastRet < 0) throw new java.lang.IllegalStateException(); Chk();
                l.remove(lastRet); if (lastRet < cursor) cursor--; lastRet = -1; expected = l.modCount;
            }
            public void set(object? e) { if (lastRet < 0) throw new java.lang.IllegalStateException(); Chk(); l.set(lastRet, e); expected = l.modCount; }
            public void add(object? e) { Chk(); l.add(cursor++, e); lastRet = -1; expected = l.modCount; }
            public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
        }
        sealed class SubList(AbstractList root, int offset, int to) : AbstractList
        {
            int _size = to - offset;
            public override object? get(int i) { Rt.CheckIndex(i, _size); return root.get(offset + i); }
            public override object? set(int i, object? v) { Rt.CheckIndex(i, _size); return root.set(offset + i, v); }
            public override int size() => _size;
            public override void add(int i, object? v) { if (i < 0 || i > _size) throw new java.lang.IndexOutOfBoundsException("Index: " + i + ", Size: " + _size); root.add(offset + i, v); _size++; modCount++; }
            public override object? remove(int i) { Rt.CheckIndex(i, _size); var r = root.remove(offset + i); _size--; modCount++; return r; }
        }
    }

    public abstract class AbstractSet : AbstractCollection, Set
    {
        protected AbstractSet() { }
        public virtual bool equals(object? o)
        {
            if (ReferenceEquals(o, this)) return true;
            if (o is not Set s || s.size() != size()) return false;
            try { return containsAll(s); } catch (java.lang.ClassCastException) { return false; } catch (java.lang.NullPointerException) { return false; }
        }
        public virtual int hashCode() { int h = 0; var it = iterator(); while (it.hasNext()) h = unchecked(h + Rt.Hash(it.next())); return h; }
        public override bool Equals(object? o) => equals(o);
        public override int GetHashCode() => hashCode();
        /// JDK: AbstractSet.removeAll: iterates the smaller side
        public override bool removeAll(Collection c)
        {
            Rt.Nn(c); bool m = false;
            if (size() > c.size()) { var it = c.iterator(); while (it.hasNext()) m |= remove(it.next()); }
            else { var it = iterator(); while (it.hasNext()) if (c.contains(it.next())) { it.remove(); m = true; } }
            return m;
        }
    }

    public abstract class AbstractMap : Map
    {
        protected AbstractMap() { }
        public abstract Set entrySet();
        public virtual int size() => entrySet().size();
        public virtual bool isEmpty() => size() == 0;
        public virtual bool containsValue(object? v) { var it = entrySet().iterator(); while (it.hasNext()) if (Rt.Eq(v, ((Map.Entry)it.next()!).getValue())) return true; return false; }
        public virtual bool containsKey(object? k) { var it = entrySet().iterator(); while (it.hasNext()) if (Rt.Eq(k, ((Map.Entry)it.next()!).getKey())) return true; return false; }
        public virtual object? get(object? k) { var it = entrySet().iterator(); while (it.hasNext()) { var e = (Map.Entry)it.next()!; if (Rt.Eq(k, e.getKey())) return e.getValue(); } return null; }
        public virtual object? put(object? k, object? v) => throw new java.lang.UnsupportedOperationException();
        public virtual object? remove(object? k)
        {
            var it = entrySet().iterator();
            while (it.hasNext()) { var e = (Map.Entry)it.next()!; if (Rt.Eq(k, e.getKey())) { var v = e.getValue(); it.remove(); return v; } }
            return null;
        }
        public virtual void putAll(Map m) { var it = m.entrySet().iterator(); while (it.hasNext()) { var e = (Map.Entry)it.next()!; put(e.getKey(), e.getValue()); } }
        public virtual void clear() => entrySet().clear();
        public virtual Set keySet() => new KeyView(this);
        public virtual Collection values() => new ValueView(this);
        public virtual bool equals(object? o)
        {
            if (ReferenceEquals(o, this)) return true;
            if (o is not Map m || m.size() != size()) return false;
            var it = entrySet().iterator();
            while (it.hasNext())
            {
                var e = (Map.Entry)it.next()!; var k = e.getKey(); var v = e.getValue();
                if (v is null) { if (!(m.get(k) is null && m.containsKey(k))) return false; }
                else if (!Rt.Eq(v, m.get(k))) return false;
            }
            return true;
        }
        public virtual int hashCode() { int h = 0; var it = entrySet().iterator(); while (it.hasNext()) h = unchecked(h + Rt.Hash(it.next())); return h; }
        public override bool Equals(object? o) => equals(o);
        public override int GetHashCode() => hashCode();
        /// JDK: AbstractMap.toString: {k=v, ...} with "(this Map)" for self references
        public virtual string toString()
        {
            var it = entrySet().iterator(); if (!it.hasNext()) return "{}";
            var sb = new StringBuilder("{");
            for (;;)
            {
                var e = (Map.Entry)it.next()!; var k = e.getKey(); var v = e.getValue();
                sb.Append(ReferenceEquals(k, this) ? "(this Map)" : Rt.Str(k)).Append('=').Append(ReferenceEquals(v, this) ? "(this Map)" : Rt.Str(v));
                if (!it.hasNext()) return sb.Append('}').ToString();
                sb.Append(", ");
            }
        }
        public override string ToString() => toString();
        public class SimpleEntry(object? k, object? v) : AbstractMap_SimpleEntry(k, v) { public SimpleEntry(Map.Entry e) : this(e.getKey(), e.getValue()) { } }
        public class SimpleImmutableEntry(object? k, object? v) : AbstractMap_SimpleImmutableEntry(k, v) { }
        public virtual void forEach(BiConsumer action) { Rt.Nn(action); var it = entrySet().iterator(); while (it.hasNext()) { var e = (Map.Entry)it.next()!; action.accept(e.getKey(), e.getValue()); } }
        public virtual object? getOrDefault(object? k, object? d) { object? v; return (v = get(k)) != null || containsKey(k) ? v : d; }
        public virtual object? putIfAbsent(object? k, object? v) { var cur = get(k); if (cur == null) cur = put(k, v); return cur; }
        public virtual object? computeIfAbsent(object? k, Function f) { Rt.Nn(f); object? v; if ((v = get(k)) == null) { var nv = f.apply(k); if (nv != null) { put(k, nv); return nv; } } return v; }
        public virtual object? computeIfPresent(object? k, BiFunction f) { Rt.Nn(f); object? ov; if ((ov = get(k)) != null) { var nv = f.apply(k, ov); if (nv != null) { put(k, nv); return nv; } remove(k); } return null; }
        public virtual object? compute(object? k, BiFunction f) { Rt.Nn(f); var ov = get(k); var nv = f.apply(k, ov); if (nv == null) { if (ov != null || containsKey(k)) remove(k); return null; } put(k, nv); return nv; }
        public virtual object? merge(object? k, object? v, BiFunction f) { Rt.Nn(f); Rt.Nn(v); var ov = get(k); var nv = ov == null ? v : f.apply(ov, v); if (nv == null) remove(k); else put(k, nv); return nv; }
        public virtual void replaceAll(BiFunction f) { Rt.Nn(f); var it = entrySet().iterator(); while (it.hasNext()) { var e = (Map.Entry)it.next()!; e.setValue(f.apply(e.getKey(), e.getValue())); } }

        sealed class KeyView(AbstractMap m) : AbstractSet
        {
            public override Iterator iterator() { var it = m.entrySet().iterator(); return new MapIt(it, e => e.getKey()); }
            public override int size() => m.size();
            public override bool contains(object? o) => m.containsKey(o);
            public override void clear() => m.clear();
        }
        sealed class ValueView(AbstractMap m) : AbstractCollection
        {
            public override Iterator iterator() { var it = m.entrySet().iterator(); return new MapIt(it, e => e.getValue()); }
            public override int size() => m.size();
            public override bool contains(object? o) => m.containsValue(o);
            public override void clear() => m.clear();
        }
        internal sealed class MapIt(Iterator it, Func<Map.Entry, object?> f) : Iterator
        {
            public bool hasNext() => it.hasNext();
            public object? next() => f((Map.Entry)it.next()!);
            public void remove() => it.remove();
            public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
        }
    }

    // ================================================================== lists

    /// JDK: java.util.ArrayList (growth policy is not observable; modCount/CME and messages are)
    public class ArrayList : AbstractList, RandomAccess, java.lang.Cloneable, java.io.Serializable
    {
        internal System.Collections.Generic.List<object?> L;
        public ArrayList() { L = new(); }
        public ArrayList(int capacity) { if (capacity < 0) throw new java.lang.IllegalArgumentException("Illegal Capacity: " + capacity); L = new(capacity); }
        public ArrayList(Collection c) { L = new(c.toArray()); }
        internal ArrayList(IEnumerable<object?> items) { L = new(items); }
        public override int size() => L.Count;
        public override bool isEmpty() => L.Count == 0;
        public override object? get(int i) { Rt.CheckIndex(i, L.Count); return L[i]; }
        public override object? set(int i, object? v) { Rt.CheckIndex(i, L.Count); var o = L[i]; L[i] = v; return o; }
        public override bool add(object? o) { modCount++; L.Add(o); return true; }
        public override void add(int i, object? v) { if (i < 0 || i > L.Count) throw new java.lang.IndexOutOfBoundsException("Index: " + i + ", Size: " + L.Count); modCount++; L.Insert(i, v); }
        public override object? remove(int i) { Rt.CheckIndex(i, L.Count); modCount++; var o = L[i]; L.RemoveAt(i); return o; }
        public override bool remove(object? o) { int i = indexOf(o); if (i < 0) return false; modCount++; L.RemoveAt(i); return true; }
        public override int indexOf(object? o) { for (int i = 0; i < L.Count; i++) if (Rt.Eq(o, L[i])) return i; return -1; }
        public override int lastIndexOf(object? o) { for (int i = L.Count - 1; i >= 0; i--) if (Rt.Eq(o, L[i])) return i; return -1; }
        public override bool contains(object? o) => indexOf(o) >= 0;
        public override void clear() { modCount++; L.Clear(); }
        public override bool addAll(Collection c) { var a = c.toArray(); modCount++; L.AddRange(a); return a.Length != 0; }
        public override bool addAll(int i, Collection c) { if (i < 0 || i > L.Count) throw new java.lang.IndexOutOfBoundsException("Index: " + i + ", Size: " + L.Count); var a = c.toArray(); modCount++; L.InsertRange(i, a); return a.Length != 0; }
        protected override void removeRange(int from, int to) { modCount++; L.RemoveRange(from, to - from); }
        public override object?[] toArray() => L.ToArray();
        public override bool removeIf(Predicate filter)
        {
            Rt.Nn(filter); int mc = modCount;
            var keep = new System.Collections.Generic.List<object?>(L.Count); bool any = false;
            foreach (var e in L) { if (filter.test(e)) any = true; else keep.Add(e); }
            if (modCount != mc) throw new ConcurrentModificationException();
            if (any) { L = keep; modCount++; }
            return any;
        }
        public override bool removeAll(Collection c) { Rt.Nn(c); return removeIf(new Rt.Fn.IsIn(c, true)); }
        public override bool retainAll(Collection c) { Rt.Nn(c); return removeIf(new Rt.Fn.IsIn(c, false)); }
        public override void forEach(Consumer action)
        {
            Rt.Nn(action); int mc = modCount;
            for (int i = 0, n = L.Count; i < n && modCount == mc; i++) action.accept(L[i]);
            if (modCount != mc) throw new ConcurrentModificationException();
        }
        public override void sort(Comparator? c) { int mc = modCount; var a = L.ToArray(); Arrays.sort(a, c); if (modCount != mc) throw new ConcurrentModificationException(); L = new(a); modCount++; }
        public override void replaceAll(UnaryOperator op) { Rt.Nn(op); int mc = modCount; for (int i = 0; i < L.Count && modCount == mc; i++) L[i] = op.apply(L[i]); if (modCount != mc) throw new ConcurrentModificationException(); modCount++; }
        public void ensureCapacity(int n) { }
        public void trimToSize() { }
        public virtual object clone() => new ArrayList(L);
        public override int hashCode() { int h = 1; foreach (var e in L) h = unchecked(31 * h + Rt.Hash(e)); return h; }
    }

    /// JDK: java.util.LinkedList: List + Deque
    public class LinkedList : AbstractList, Deque, java.lang.Cloneable, java.io.Serializable
    {
        readonly System.Collections.Generic.List<object?> L = new();
        public LinkedList() { }
        public LinkedList(Collection c) { L.AddRange(c.toArray()); }
        public override int size() => L.Count;
        public override object? get(int i) { Rt.CheckIndex(i, L.Count); return L[i]; }
        public override object? set(int i, object? v) { Rt.CheckIndex(i, L.Count); var o = L[i]; L[i] = v; return o; }
        public override void add(int i, object? v) { if (i < 0 || i > L.Count) throw new java.lang.IndexOutOfBoundsException("Index: " + i + ", Size: " + L.Count); modCount++; L.Insert(i, v); }
        public override object? remove(int i) { Rt.CheckIndex(i, L.Count); modCount++; var o = L[i]; L.RemoveAt(i); return o; }
        public override bool add(object? o) { modCount++; L.Add(o); return true; }
        public override void clear() { modCount++; L.Clear(); }
        public override void addFirst(object? e) { modCount++; L.Insert(0, e); }
        public override void addLast(object? e) { modCount++; L.Add(e); }
        public bool offerFirst(object? e) { addFirst(e); return true; }
        public bool offerLast(object? e) { addLast(e); return true; }
        public override object? removeFirst() => L.Count == 0 ? throw new NoSuchElementException() : remove(0);
        public override object? removeLast() => L.Count == 0 ? throw new NoSuchElementException() : remove(L.Count - 1);
        public object? pollFirst() => L.Count == 0 ? null : remove(0);
        public object? pollLast() => L.Count == 0 ? null : remove(L.Count - 1);
        public override object? getFirst() => L.Count == 0 ? throw new NoSuchElementException() : L[0];
        public override object? getLast() => L.Count == 0 ? throw new NoSuchElementException() : L[^1];
        public object? peekFirst() => L.Count == 0 ? null : L[0];
        public object? peekLast() => L.Count == 0 ? null : L[^1];
        public bool offer(object? e) => add(e);
        public object? poll() => pollFirst();
        public object? peek() => peekFirst();
        public object? element() => getFirst();
        public object? remove() => removeFirst();
        public void push(object? e) => addFirst(e);
        public object? pop() => removeFirst();
        public Iterator descendingIterator() => new ArrayList(Enumerable.Reverse(L)).iterator();
        public bool removeFirstOccurrence(object? o) => remove(o);
        public bool removeLastOccurrence(object? o) { int i = lastIndexOf(o); if (i < 0) return false; remove(i); return true; }
        public virtual object clone() => new LinkedList(this);
    }

    /// JDK: java.util.ArrayDeque (circular array; iteration head -> tail; no nulls)
    public class ArrayDeque : AbstractCollection, Deque, java.lang.Cloneable, java.io.Serializable
    {
        readonly System.Collections.Generic.LinkedList<object> D = new();
        int _mod;
        public ArrayDeque() { }
        public ArrayDeque(int n) { }
        public ArrayDeque(Collection c) { var it = c.iterator(); while (it.hasNext()) addLast(it.next()); }
        public override int size() => D.Count;
        public void addFirst(object? e) { D.AddFirst(Rt.Nn(e)!); _mod++; }
        public void addLast(object? e) { D.AddLast(Rt.Nn(e)!); _mod++; }
        public bool offerFirst(object? e) { addFirst(e); return true; }
        public bool offerLast(object? e) { addLast(e); return true; }
        public object? removeFirst() => pollFirst() ?? throw new NoSuchElementException();
        public object? removeLast() => pollLast() ?? throw new NoSuchElementException();
        public object? pollFirst() { if (D.Count == 0) return null; var v = D.First!.Value; D.RemoveFirst(); _mod++; return v; }
        public object? pollLast() { if (D.Count == 0) return null; var v = D.Last!.Value; D.RemoveLast(); _mod++; return v; }
        public object? getFirst() => D.Count == 0 ? throw new NoSuchElementException() : D.First!.Value;
        public object? getLast() => D.Count == 0 ? throw new NoSuchElementException() : D.Last!.Value;
        public object? peekFirst() => D.First?.Value;
        public object? peekLast() => D.Last?.Value;
        public override bool add(object? e) { addLast(e); return true; }
        public bool offer(object? e) => offerLast(e);
        public object? poll() => pollFirst();
        public object? peek() => peekFirst();
        public object? element() => getFirst();
        public object? remove() => removeFirst();
        public void push(object? e) => addFirst(e);
        public object? pop() => removeFirst();
        public override bool contains(object? o) => o is not null && D.Any(x => Rt.Eq(o, x));
        public override void clear() { D.Clear(); _mod++; }
        public bool removeFirstOccurrence(object? o) { for (var n = D.First; n is not null; n = n.Next) if (Rt.Eq(o, n.Value)) { D.Remove(n); _mod++; return true; } return false; }
        public bool removeLastOccurrence(object? o) { for (var n = D.Last; n is not null; n = n.Previous) if (Rt.Eq(o, n.Value)) { D.Remove(n); _mod++; return true; } return false; }
        public override bool remove(object? o) => removeFirstOccurrence(o);
        public override Iterator iterator() => new It(this, false);
        public Iterator descendingIterator() => new It(this, true);
        public virtual object clone() => new ArrayDeque(this);
        sealed class It(ArrayDeque d, bool desc) : Iterator
        {
            LinkedListNode<object>? _next = desc ? d.D.Last : d.D.First, _last;
            int _exp = d._mod;
            public bool hasNext() => _next is not null;
            public object? next()
            {
                if (_exp != d._mod) throw new ConcurrentModificationException();
                if (_next is null) throw new NoSuchElementException();
                _last = _next; _next = desc ? _next.Previous : _next.Next; return _last.Value;
            }
            public void remove() { if (_last is null) throw new java.lang.IllegalStateException(); d.D.Remove(_last); _last = null; d._mod++; _exp = d._mod; }
            public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
        }
    }

    /// java.util.PriorityQueue (clean-room, SPEC.md section 4): an array laid out as a binary min-heap; iteration and
    /// toString follow the array. Growth of the backing store is not observable, so it is a List.
    public class PriorityQueue : AbstractCollection, Queue, java.io.Serializable
    {
        readonly System.Collections.Generic.List<object> _heap = new();
        readonly Comparator? _order;
        int _mods;

        public PriorityQueue() { }
        public PriorityQueue(int cap) : this(cap, null) { }
        public PriorityQueue(Comparator? c) { _order = c; }
        public PriorityQueue(int cap, Comparator? c) { if (cap < 1) throw new java.lang.IllegalArgumentException(); _order = c; }
        /// a SortedSet or PriorityQueue source passes on its comparator and its order; anything else is heapified
        public PriorityQueue(Collection c)
        {
            if (c is SortedSet ss) { _order = ss.comparator(); CopyFrom(c); }
            else if (c is PriorityQueue pq) { _order = pq.comparator(); CopyFrom(c); if (pq.GetType() != typeof(PriorityQueue)) Reheap(); }
            else { CopyFrom(c); Reheap(); }
        }
        void CopyFrom(Collection c) { var it = c.iterator(); while (it.hasNext()) _heap.Add(Rt.Nn(it.next())!); }

        int Rank(object a, object b) => _order != null ? _order.compare(a, b) : Rt.Cmp(a, b);

        /// move x up from slot i while it is smaller than its parent
        void Raise(int i, object x)
        {
            while (i > 0)
            {
                int up = (i - 1) >> 1;
                var parent = _heap[up];
                if (Rank(x, parent) >= 0) break;
                _heap[i] = parent; i = up;
            }
            _heap[i] = x;
        }
        /// move x down from slot i while a child is smaller; the right child is taken only when strictly smaller than the left
        void Lower(int i, object x)
        {
            int n = _heap.Count;
            while (2 * i + 1 < n)
            {
                int pick = 2 * i + 1;
                if (pick + 1 < n && Rank(_heap[pick], _heap[pick + 1]) > 0) pick++;
                if (Rank(x, _heap[pick]) <= 0) break;
                _heap[i] = _heap[pick]; i = pick;
            }
            _heap[i] = x;
        }
        void Reheap() { for (int i = (_heap.Count >> 1) - 1; i >= 0; i--) Lower(i, _heap[i]); }

        /// remove slot i: the last element fills the hole and is lowered, or raised if it could not go down.
        /// Returns that element when it ended up above slot i (an iterator must still visit it), else null.
        object? TakeAt(int i)
        {
            _mods++;
            int last = _heap.Count - 1;
            var filler = _heap[last];
            _heap.RemoveAt(last);
            if (i == last) return null;
            Lower(i, filler);
            if (!ReferenceEquals(_heap[i], filler)) return null;
            Raise(i, filler);
            return ReferenceEquals(_heap[i], filler) ? null : filler;
        }
        int IndexOf(object? o) { if (o != null) for (int i = 0; i < _heap.Count; i++) if (Rt.Eq(o, _heap[i])) return i; return -1; }

        public override int size() => _heap.Count;
        public override bool add(object? e) => offer(e);
        public bool offer(object? e)
        {
            Rt.Nn(e);
            if (_order == null && !Rt.IsComparable(e)) throw new java.lang.ClassCastException();
            _mods++;
            _heap.Add(e!);
            Raise(_heap.Count - 1, e!);
            return true;
        }
        public object? peek() => _heap.Count == 0 ? null : _heap[0];
        public object? element() => _heap.Count == 0 ? throw new NoSuchElementException() : _heap[0];
        public object? poll()
        {
            if (_heap.Count == 0) return null;
            _mods++;
            var top = _heap[0];
            int last = _heap.Count - 1;
            var filler = _heap[last];
            _heap.RemoveAt(last);
            if (last > 0) Lower(0, filler);
            return top;
        }
        public object? remove() => _heap.Count == 0 ? throw new NoSuchElementException() : poll();
        public override bool contains(object? o) => IndexOf(o) >= 0;
        public override bool remove(object? o) { int i = IndexOf(o); if (i < 0) return false; TakeAt(i); return true; }
        public override void clear() { _mods++; _heap.Clear(); }
        public override object?[] toArray() => _heap.ToArray();
        public Comparator? comparator() => _order;

        /// bulk removal: the test runs once per element in array order, survivors keep their order, then everything is re-heapified
        public override bool removeIf(Predicate filter) { Rt.Nn(filter); return Sweep(filter.test); }
        public override bool removeAll(Collection c) { Rt.Nn(c); return Sweep(c.contains); }
        public override bool retainAll(Collection c) { Rt.Nn(c); return Sweep(x => !c.contains(x)); }
        bool Sweep(Func<object?, bool> doomed)
        {
            int stamp = ++_mods;
            var flags = new bool[_heap.Count]; bool any = false;
            for (int i = 0; i < flags.Length; i++) if (flags[i] = doomed(_heap[i])) any = true;
            if (stamp != _mods) throw new ConcurrentModificationException();
            if (!any) return false;
            int w = 0;
            for (int i = 0; i < flags.Length; i++) if (!flags[i]) _heap[w++] = _heap[i];
            _heap.RemoveRange(w, _heap.Count - w);
            Reheap();
            return true;
        }
        public override void forEach(Consumer action)
        {
            Rt.Nn(action);
            int stamp = _mods;
            for (int i = 0; i < _heap.Count; i++) action.accept(_heap[i]);
            if (stamp != _mods) throw new ConcurrentModificationException();
        }

        public override Iterator iterator() => new Walker(this);
        /// array walk; elements that a removal lifts above the cursor are queued and returned after the walk
        sealed class Walker(PriorityQueue q) : Iterator
        {
            int _next, _lastSlot = -1, _expect = q._mods;
            System.Collections.Generic.Queue<object>? _lifted;
            object? _lastLifted;
            public bool hasNext() => _next < q._heap.Count || (_lifted != null && _lifted.Count > 0);
            public object? next()
            {
                if (_expect != q._mods) throw new ConcurrentModificationException();
                if (_next < q._heap.Count) { _lastSlot = _next; return q._heap[_next++]; }
                if (_lifted != null && _lifted.Count > 0) { _lastSlot = -1; return _lastLifted = _lifted.Dequeue(); }
                throw new NoSuchElementException();
            }
            public void remove()
            {
                if (_expect != q._mods) throw new ConcurrentModificationException();
                if (_lastSlot >= 0)
                {
                    var lifted = q.TakeAt(_lastSlot);
                    _lastSlot = -1;
                    if (lifted == null) _next--;
                    else (_lifted ??= new()).Enqueue(lifted);
                }
                else if (_lastLifted != null)
                {
                    for (int i = 0; i < q._heap.Count; i++) if (ReferenceEquals(q._heap[i], _lastLifted)) { q.TakeAt(i); break; }
                    _lastLifted = null;
                }
                else throw new java.lang.IllegalStateException();
                _expect = q._mods;
            }
            public void forEachRemaining(Consumer a) { Rt.Nn(a); while (hasNext()) a.accept(next()); }
        }
    }

    // ================================================================== immutable collections (List.of / Set.of / Map.of)

    public sealed class ImmutableList : AbstractList
    {
        readonly object?[] _a;
        ImmutableList(object?[] a) { _a = a; }
        internal static ImmutableList Of(params object?[] a) { foreach (var e in a) Rt.Nn(e); return new(a); }
        internal static ImmutableList Wrap(object?[] a) => new(a);
        public override object? get(int i) { Rt.CheckIndex(i, _a.Length); return _a[i]; }
        public override int size() => _a.Length;
        static java.lang.UnsupportedOperationException Uoe() => new();
        public override bool add(object? o) => throw Uoe();
        public override void add(int i, object? v) => throw Uoe();
        public override object? set(int i, object? v) => throw Uoe();
        public override object? remove(int i) => throw Uoe();
        public override bool remove(object? o) => throw Uoe();
        public override void clear() => throw Uoe();
        public override bool addAll(Collection c) => throw Uoe();
        public override bool removeAll(Collection c) => throw Uoe();
        public override bool retainAll(Collection c) => throw Uoe();
        public override bool removeIf(Predicate p) => throw Uoe();
        public override void sort(Comparator? c) => throw Uoe();
        public override void replaceAll(UnaryOperator op) => throw Uoe();
        public override bool contains(object? o) => indexOf(Rt.Nn(o)) >= 0;
        public override object?[] toArray() => (object?[])_a.Clone();
    }
    /// NOTE: Set.of / Map.of iterate in insertion order; the JVM uses a per-run random SALT (no stable order to match)
    public sealed class ImmutableSet : AbstractSet
    {
        readonly object?[] _a;
        ImmutableSet(object?[] a) { _a = a; }
        internal static ImmutableSet Of(params object?[] a)
        {
            var seen = new System.Collections.Generic.HashSet<object>(JEq.I);
            foreach (var e in a) if (!seen.Add(Rt.Nn(e)!)) throw new java.lang.IllegalArgumentException("duplicate element: " + Rt.Str(e));
            return new((object?[])a.Clone());
        }
        internal static ImmutableSet Dedup(object?[] a) { var seen = new System.Collections.Generic.HashSet<object>(JEq.I); var l = new List<object?>(); foreach (var e in a) if (seen.Add(Rt.Nn(e)!)) l.Add(e); return new(l.ToArray()); }
        public override int size() => _a.Length;
        public override bool contains(object? o) { Rt.Nn(o); foreach (var e in _a) if (Rt.Eq(o, e)) return true; return false; }
        public override Iterator iterator() => ImmutableList.Wrap(_a).iterator();
        public override bool add(object? o) => throw new java.lang.UnsupportedOperationException();
        public override bool remove(object? o) => throw new java.lang.UnsupportedOperationException();
        public override void clear() => throw new java.lang.UnsupportedOperationException();
        public override bool removeIf(Predicate p) => throw new java.lang.UnsupportedOperationException();
    }
    public sealed class ImmutableMap : AbstractMap
    {
        readonly object?[] _kv;
        ImmutableMap(object?[] kv) { _kv = kv; }
        internal static ImmutableMap Of(params object?[] kv)
        {
            var seen = new System.Collections.Generic.HashSet<object>(JEq.I);
            for (int i = 0; i < kv.Length; i += 2) { Rt.Nn(kv[i + 1]); if (!seen.Add(Rt.Nn(kv[i])!)) throw new java.lang.IllegalArgumentException("duplicate key: " + Rt.Str(kv[i])); }
            return new((object?[])kv.Clone());
        }
        public override int size() => _kv.Length / 2;
        public override object? get(object? k) { Rt.Nn(k); for (int i = 0; i < _kv.Length; i += 2) if (Rt.Eq(k, _kv[i])) return _kv[i + 1]; return null; }
        public override bool containsKey(object? k) { Rt.Nn(k); for (int i = 0; i < _kv.Length; i += 2) if (Rt.Eq(k, _kv[i])) return true; return false; }
        public override Set entrySet() { var l = new List<object?>(); for (int i = 0; i < _kv.Length; i += 2) l.Add(new KeyValueHolder(_kv[i], _kv[i + 1])); return ImmutableSet.Dedup(l.ToArray()); }
        public override object? put(object? k, object? v) => throw new java.lang.UnsupportedOperationException();
        public override object? remove(object? k) => throw new java.lang.UnsupportedOperationException();
        public override void clear() => throw new java.lang.UnsupportedOperationException();
    }

    /// Java equality for .NET hash containers used internally (never for Java-visible order)
    sealed class JEq : IEqualityComparer<object>
    {
        public static readonly JEq I = new();
        public new bool Equals(object? a, object? b) => Rt.Eq(a, b);
        public int GetHashCode(object o) => Rt.Hash(o);
    }
}

namespace J2Net
{
    public static partial class Rt
    {
        public static partial class Fn
        {
            public sealed class IsIn(java.util.Collection c, bool inside) : java.util.function.Predicate { public bool test(object? t) => c.contains(t) == inside; }
        }
    }
}
