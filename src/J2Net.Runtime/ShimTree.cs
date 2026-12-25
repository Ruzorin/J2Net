// java.util.TreeMap / TreeSet: a red-black tree (insertion and deletion as in Cormen, Leiserson, Rivest: Introduction to
// Algorithms) with live sub-map, descending and key-set views. Clean-room: written from the API documentation and from output
// observed on the JVM; see PROVENANCE.md.
using java.util.function;
using J2Net;

namespace java.util
{
    /// iteration over a navigable map's keys (0), values (1) or entries (2), in either direction
    internal interface NavIter { Iterator Iter(int kind, bool backwards); }

    public class TreeMap : AbstractMap, NavigableMap, NavIter, java.lang.Cloneable, java.io.Serializable
    {
        internal sealed class Node(object? k, object? v, Node? up) : Map.Entry
        {
            internal object? K = k, V = v; internal Node? Left, Right, Up = up; internal bool Red;
            public object? getKey() => K; public object? getValue() => V;
            public object? setValue(object? x) { var o = V; V = x; return o; }
            public override string ToString() => Rt.Str(K) + "=" + Rt.Str(V);
            public override int GetHashCode() => Rt.Hash(K) ^ Rt.Hash(V);
            public override bool Equals(object? o) => o is Map.Entry e && Rt.Eq(K, e.getKey()) && Rt.Eq(V, e.getValue());
        }

        Node? _root; int _size; internal int _mods; readonly Comparator? _cmp;

        public TreeMap() { }
        public TreeMap(Comparator? c) { _cmp = c; }
        public TreeMap(SortedMap m) { _cmp = m.comparator(); Fill(m.size(), m.entrySet().iterator()); }
        public TreeMap(Map m) { putAll(m); }
        TreeMap(TreeMap m) { _cmp = m._cmp; Fill(m._size, m.Iter(2, false)); }

        internal int Compare(object? a, object? b) => _cmp is null ? Rt.Cmp(a, b) : _cmp.compare(a, b);

        // ============================================================ search

        internal Node? Find(object? k)
        {
            var n = _root;
            if (_cmp is null)
            {
                if (k is int i)
                {
                    for (; n is not null && n.K is int x; n = i < x ? n.Left : n.Right) if (i == x) return n;
                    if (n is null) return null;
                }
                else if (k is string s)
                {
                    while (n is not null && n.K is string x) { int c = Rt.JString.compareTo(s, x); if (c == 0) return n; n = c < 0 ? n.Left : n.Right; }
                    if (n is null) return null;
                }
                else if (k is null) throw new java.lang.NullPointerException();
            }
            while (n is not null) { int c = Compare(k, n.K); if (c == 0) return n; n = c < 0 ? n.Left : n.Right; }
            return null;
        }
        /// the nearest node at or beyond k: above ? the least one greater than k : the greatest one less than k; equal keys count if orEqual
        internal Node? Near(object? k, bool above, bool orEqual)
        {
            Node? best = null; var n = _root;
            if (_cmp is null && k is int i)
                while (n is not null && n.K is int x)
                {
                    if (i == x && orEqual) return n;
                    if (above ? i < x : i > x) { best = n; n = above ? n.Left : n.Right; } else n = above ? n.Right : n.Left;
                }
            while (n is not null)
            {
                int c = Compare(k, n.K);
                if (c == 0 && orEqual) return n;
                if (above ? c < 0 : c > 0) { best = n; n = above ? n.Left : n.Right; } else n = above ? n.Right : n.Left;
            }
            return best;
        }
        internal Node? First() { var n = _root; while (n?.Left is not null) n = n.Left; return n; }
        internal Node? Last() { var n = _root; while (n?.Right is not null) n = n.Right; return n; }
        internal static Node? After(Node n)
        {
            if (n.Right is { } r) { while (r.Left is not null) r = r.Left; return r; }
            var up = n.Up; while (up is not null && ReferenceEquals(n, up.Right)) { n = up; up = up.Up; }
            return up;
        }
        internal static Node? Before(Node n)
        {
            if (n.Left is { } l) { while (l.Right is not null) l = l.Right; return l; }
            var up = n.Up; while (up is not null && ReferenceEquals(n, up.Left)) { n = up; up = up.Up; }
            return up;
        }

        // ============================================================ insertion

        object? Store(object? k, object? v, bool replace)
        {
            if (Search(k, out var at) is not { } n) { Add(k, v, at); return null; }
            var was = n.V; if (replace || was is null) n.V = v; return was;
        }

        /// where a new node for an absent key goes
        struct Spot { internal Node? Up; internal bool Left; }
        void Add(object? k, object? v, Spot at)
        {
            if (at.Up is null) { Compare(k, k); _root = new Node(k, v, null); _size = 1; _mods++; return; }   // type and null check of the first key
            var n = new Node(k, v, at.Up); if (at.Left) at.Up.Left = n; else at.Up.Right = n;
            AfterInsert(n); _size++; _mods++;
        }
        /// the node of a key, or the place for it
        Node? Search(object? k, out Spot at)
        {
            at = default; var n = _root;
            if (n is null) return null;
            if (_cmp is null && k is null) throw new java.lang.NullPointerException();
            bool ints = _cmp is null && k is int; int ki = ints ? (int)k! : 0;
            do
            {
                int c = ints && n.K is int x ? (ki < x ? -1 : ki > x ? 1 : 0) : Compare(k, n.K);
                if (c == 0) return n;
                at.Up = n; at.Left = c < 0; n = c < 0 ? n.Left : n.Right;
            } while (n is not null);
            return null;
        }
        object? Checked(Func<object?> f) { int mc = _mods; var v = f(); return mc == _mods ? v : throw new ConcurrentModificationException(); }
        object? Settle(Node n, object? v) { if (v is null) Delete(n); else n.V = v; return v; }
        public override object? computeIfAbsent(object? k, Function f)
        {
            Rt.Nn(f); var n = Search(k, out var at);
            if (n is { V: { } old }) return old;
            var v = Checked(() => f.apply(k));
            if (n is not null) n.V = v; else if (v is not null) Add(k, v, at);
            return v;
        }
        public override object? computeIfPresent(object? k, BiFunction f)
        {
            Rt.Nn(f); var n = Find(k);
            return n is { V: { } old } ? Settle(n, Checked(() => f.apply(k, old))) : null;
        }
        public override object? compute(object? k, BiFunction f)
        {
            Rt.Nn(f); var n = Search(k, out var at);
            var v = Checked(() => f.apply(k, n?.V));
            if (n is not null) return Settle(n, v);
            if (v is not null) Add(k, v, at);
            return v;
        }
        public override object? merge(object? k, object? v, BiFunction f)
        {
            Rt.Nn(f); Rt.Nn(v); var n = Search(k, out var at);
            if (n is null) { Add(k, v, at); return v; }
            return Settle(n, n.V is null ? v : Checked(() => f.apply(n.V, v)));
        }

        void RotateLeft(Node x)
        {
            var y = x.Right!; x.Right = y.Left; if (y.Left is not null) y.Left.Up = x;
            Hang(y, x); y.Left = x; x.Up = y;
        }
        void RotateRight(Node x)
        {
            var y = x.Left!; x.Left = y.Right; if (y.Right is not null) y.Right.Up = x;
            Hang(y, x); y.Right = x; x.Up = y;
        }
        /// n takes the place of old under old's parent
        void Hang(Node? n, Node old)
        {
            var up = old.Up; if (n is not null) n.Up = up;
            if (up is null) _root = n; else if (ReferenceEquals(up.Left, old)) up.Left = n; else up.Right = n;
        }

        void AfterInsert(Node z)
        {
            z.Red = true;
            while (z.Up is { Red: true } p)
            {
                var g = p.Up!;
                if (ReferenceEquals(p, g.Left))
                {
                    if (g.Right is { Red: true } uncle) { p.Red = uncle.Red = false; g.Red = true; z = g; continue; }
                    if (ReferenceEquals(z, p.Right)) { z = p; RotateLeft(z); p = z.Up!; }
                    p.Red = false; g.Red = true; RotateRight(g);
                }
                else
                {
                    if (g.Left is { Red: true } uncle) { p.Red = uncle.Red = false; g.Red = true; z = g; continue; }
                    if (ReferenceEquals(z, p.Left)) { z = p; RotateRight(z); p = z.Up!; }
                    p.Red = false; g.Red = true; RotateLeft(g);
                }
            }
            _root!.Red = false;
        }

        // ============================================================ deletion

        /// a node with two children takes over key and value of its successor, and the successor's node goes
        internal void Delete(Node z)
        {
            _mods++; _size--;
            if (z.Left is not null && z.Right is not null) { var s = After(z)!; z.K = s.K; z.V = s.V; z = s; }
            var child = z.Left ?? z.Right;
            if (child is not null)
            {
                Hang(child, z); z.Left = z.Right = z.Up = null;
                if (!z.Red) AfterDelete(child);
            }
            else if (z.Up is null) _root = null;
            else { if (!z.Red) AfterDelete(z); Hang(null, z); z.Up = null; }
        }
        static bool Black(Node? n) => n is not { Red: true };
        void AfterDelete(Node x)
        {
            while (!ReferenceEquals(x, _root) && !x.Red)
            {
                var p = x.Up!;
                if (ReferenceEquals(x, p.Left))
                {
                    var w = p.Right!;
                    if (w.Red) { w.Red = false; p.Red = true; RotateLeft(p); w = p.Right!; }
                    if (Black(w.Left) && Black(w.Right)) { w.Red = true; x = p; continue; }
                    if (Black(w.Right)) { w.Left!.Red = false; w.Red = true; RotateRight(w); w = p.Right!; }
                    w.Red = p.Red; p.Red = false; w.Right!.Red = false; RotateLeft(p);
                }
                else
                {
                    var w = p.Left!;
                    if (w.Red) { w.Red = false; p.Red = true; RotateRight(p); w = p.Left!; }
                    if (Black(w.Right) && Black(w.Left)) { w.Red = true; x = p; continue; }
                    if (Black(w.Left)) { w.Right!.Red = false; w.Red = true; RotateLeft(w); w = p.Left!; }
                    w.Red = p.Red; p.Red = false; w.Left!.Red = false; RotateRight(p);
                }
                x = _root!;
            }
            x.Red = false;
        }

        /// an empty tree gets n entries that arrive in order: middle first, the deepest incomplete level red
        void Fill(int n, Iterator it)
        {
            int fullLevels = System.Numerics.BitOperations.Log2((uint)n + 1);
            Node? Part(int level, int lo, int hi, Node? up)
            {
                if (hi < lo) return null;
                int mid = (int)((uint)(lo + hi) >> 1);
                var left = lo < mid ? Part(level + 1, lo, mid - 1, null) : null;
                var e = (Map.Entry)it.next()!;
                var node = new Node(e.getKey(), e.getValue(), up) { Left = left, Red = level == fullLevels };
                if (left is not null) left.Up = node;
                if (mid < hi) node.Right = Part(level + 1, mid + 1, hi, node);
                return node;
            }
            _root = Part(0, 0, n - 1, null); _size = n; _mods++;
        }

        // ============================================================ Map

        public override int size() => _size;
        public override bool isEmpty() => _size == 0;
        public override bool containsKey(object? k) => Find(k) is not null;
        public override bool containsValue(object? v) { for (var n = First(); n is not null; n = After(n)) if (Rt.Eq(v, n.V)) return true; return false; }
        public override object? get(object? k) => Find(k)?.V;
        public override object? put(object? k, object? v) => Store(k, v, true);
        public override object? putIfAbsent(object? k, object? v) => Store(k, v, false);
        public override object? remove(object? k) { var n = Find(k); if (n is null) return null; var was = n.V; Delete(n); return was; }
        public override void putAll(Map m)
        {
            if (_size == 0 && m is SortedMap s && m.size() > 0 && (ReferenceEquals(s.comparator(), _cmp) || s.comparator() is { } c && _cmp is not null && Rt.Eq(c, _cmp))) Fill(m.size(), m.entrySet().iterator());
            else base.putAll(m);
        }
        public override void clear() { _mods++; _size = 0; _root = null; }
        public Comparator? comparator() => _cmp;
        internal static object? KeyOrFail(Node? n) => n is null ? throw new NoSuchElementException() : n.K;
        internal static Map.Entry? Snap(Node? n) => n is null ? null : new AbstractMap_SimpleImmutableEntry(n.K, n.V);
        public object? firstKey() => KeyOrFail(First());
        public object? lastKey() => KeyOrFail(Last());
        public Map.Entry? firstEntry() => Snap(First());
        public Map.Entry? lastEntry() => Snap(Last());
        public Map.Entry? pollFirstEntry() { var n = First(); var e = Snap(n); if (n is not null) Delete(n); return e; }
        public Map.Entry? pollLastEntry() { var n = Last(); var e = Snap(n); if (n is not null) Delete(n); return e; }
        public Map.Entry? lowerEntry(object? k) => Snap(Near(k, false, false));
        public Map.Entry? floorEntry(object? k) => Snap(Near(k, false, true));
        public Map.Entry? ceilingEntry(object? k) => Snap(Near(k, true, true));
        public Map.Entry? higherEntry(object? k) => Snap(Near(k, true, false));
        public object? lowerKey(object? k) => Near(k, false, false)?.K;
        public object? floorKey(object? k) => Near(k, false, true)?.K;
        public object? ceilingKey(object? k) => Near(k, true, true)?.K;
        public object? higherKey(object? k) => Near(k, true, false)?.K;

        public SortedMap headMap(object? to) => headMap(to, false);
        public NavigableMap headMap(object? to, bool incl) => TreeRange.Make(this, false, null, true, true, to, incl, false);
        public SortedMap tailMap(object? from) => tailMap(from, true);
        public NavigableMap tailMap(object? from, bool incl) => TreeRange.Make(this, true, from, incl, false, null, true, false);
        public SortedMap subMap(object? from, object? to) => subMap(from, true, to, false);
        public NavigableMap subMap(object? from, bool fromIncl, object? to, bool toIncl) => TreeRange.Make(this, true, from, fromIncl, true, to, toIncl, false);
        public NavigableMap descendingMap() => TreeRange.Make(this, false, null, true, false, null, true, true);
        public virtual NavigableMap reversed() => descendingMap();
        public NavigableSet navigableKeySet() => new NavKeySet(this);
        public NavigableSet descendingKeySet() => descendingMap().navigableKeySet();
        public override Set keySet() => navigableKeySet();
        public override Set entrySet() => new NavEntrySet(this, this);
        public override Collection values() => new NavValues(this, this);
        public virtual object clone() => new TreeMap(this);
        public override void forEach(BiConsumer action)
        {
            Rt.Nn(action); int mc = _mods;
            for (var n = First(); n is not null; n = After(n)) { action.accept(n.K, n.V); if (mc != _mods) throw new ConcurrentModificationException(); }
        }
        public override void replaceAll(BiFunction f)
        {
            Rt.Nn(f); int mc = _mods;
            for (var n = First(); n is not null; n = After(n)) { n.V = f.apply(n.K, n.V); if (mc != _mods) throw new ConcurrentModificationException(); }
        }
        internal Iterator Iter(int kind, bool backwards) => new TreeIter(this, kind, backwards, backwards ? Last() : First(), null);
        Iterator NavIter.Iter(int kind, bool backwards) => Iter(kind, backwards);

        internal sealed class TreeIter(TreeMap m, int kind, bool backwards, Node? first, TreeRange? within) : Iterator
        {
            Node? _next = first, _last; int _expect = m._mods;
            public bool hasNext() => _next is not null;
            public object? next()
            {
                var n = _next ?? throw new NoSuchElementException();
                if (m._mods != _expect) throw new ConcurrentModificationException();
                _last = n; n = backwards ? Before(n) : After(n);
                _next = n is not null && within is not null && !within.Holds(n, backwards) ? null : n;
                return kind == 0 ? _last.K : kind == 1 ? _last.V : _last;
            }
            public void remove()
            {
                var n = _last ?? throw new java.lang.IllegalStateException();
                if (m._mods != _expect) throw new ConcurrentModificationException();
                if (!backwards && _next is not null && n.Left is not null && n.Right is not null) _next = n;   // the successor moves into this node
                m.Delete(n); _expect = m._mods; _last = null;
            }
            public void forEachRemaining(Consumer a) { Rt.Nn(a); while (hasNext()) a.accept(next()); }
        }
    }

    /// a live part of a TreeMap, forwards or backwards
    internal sealed class TreeRange : AbstractMap, NavigableMap, NavIter, java.io.Serializable
    {
        readonly TreeMap _m; readonly bool _hasLo, _loIncl, _hasHi, _hiIncl, _desc; readonly object? _lo, _hi;
        TreeRange(TreeMap m, bool hasLo, object? lo, bool loIncl, bool hasHi, object? hi, bool hiIncl, bool desc)
        { _m = m; _hasLo = hasLo; _lo = lo; _loIncl = loIncl; _hasHi = hasHi; _hi = hi; _hiIncl = hiIncl; _desc = desc; }
        internal static TreeRange Make(TreeMap m, bool hasLo, object? lo, bool loIncl, bool hasHi, object? hi, bool hiIncl, bool desc)
        {
            if (hasLo && hasHi) { if (m.Compare(lo, hi) > 0) throw new java.lang.IllegalArgumentException("fromKey > toKey"); }
            else { if (hasLo) m.Compare(lo, lo); if (hasHi) m.Compare(hi, hi); }
            return new TreeRange(m, hasLo, lo, loIncl, hasHi, hi, hiIncl, desc);
        }

        bool TooLow(object? k) => _hasLo && _m.Compare(k, _lo) is var c && (c < 0 || c == 0 && !_loIncl);
        bool TooHigh(object? k) => _hasHi && _m.Compare(k, _hi) is var c && (c > 0 || c == 0 && !_hiIncl);
        bool Inside(object? k) => !TooLow(k) && !TooHigh(k);
        /// may k bound a part of this part? an exclusive bound may lie on an excluded end
        bool MayBound(object? k, bool incl) => incl ? Inside(k) : (!_hasLo || _m.Compare(k, _lo) >= 0) && (!_hasHi || _m.Compare(_hi, k) >= 0);
        internal bool Holds(TreeMap.Node n, bool backwards) => backwards ? !TooLow(n.K) : !TooHigh(n.K);

        TreeMap.Node? Lowest() => (_hasLo ? _m.Near(_lo, true, _loIncl) : _m.First()) is { } n && !TooHigh(n.K) ? n : null;
        TreeMap.Node? Highest() => (_hasHi ? _m.Near(_hi, false, _hiIncl) : _m.Last()) is { } n && !TooLow(n.K) ? n : null;
        TreeMap.Node? Begin() => _desc ? Highest() : Lowest();
        TreeMap.Node? End() => _desc ? Lowest() : Highest();
        /// nearest node in the direction of this view (ahead: later in its order)
        TreeMap.Node? Near(object? k, bool ahead, bool orEqual)
        {
            bool above = ahead != _desc;
            if (above) { if (TooLow(k)) return Lowest(); return _m.Near(k, true, orEqual) is { } n && !TooHigh(n.K) ? n : null; }
            if (TooHigh(k)) return Highest();
            return _m.Near(k, false, orEqual) is { } l && !TooLow(l.K) ? l : null;
        }

        public override int size()
        {
            if (!_hasLo && !_hasHi) return _m.size();
            int c = 0; for (var n = Lowest(); n is not null && !TooHigh(n.K); n = TreeMap.After(n)) c++; return c;
        }
        public override bool isEmpty() => !_hasLo && !_hasHi ? _m.isEmpty() : Lowest() is null;
        public override bool containsKey(object? k) => Inside(k) && _m.containsKey(k);
        public override object? get(object? k) => Inside(k) ? _m.get(k) : null;
        public override object? put(object? k, object? v) => Inside(k) ? _m.put(k, v) : throw new java.lang.IllegalArgumentException("key out of range");
        public override object? putIfAbsent(object? k, object? v) => Inside(k) ? _m.putIfAbsent(k, v) : throw new java.lang.IllegalArgumentException("key out of range");
        public override object? remove(object? k) => Inside(k) ? _m.remove(k) : null;
        public Comparator? comparator() => _desc ? Collections.reverseOrder(_m.comparator()) : _m.comparator();
        public object? firstKey() => TreeMap.KeyOrFail(Begin());
        public object? lastKey() => TreeMap.KeyOrFail(End());
        public Map.Entry? firstEntry() => TreeMap.Snap(Begin());
        public Map.Entry? lastEntry() => TreeMap.Snap(End());
        public Map.Entry? pollFirstEntry() { var n = Begin(); var e = TreeMap.Snap(n); if (n is not null) _m.Delete(n); return e; }
        public Map.Entry? pollLastEntry() { var n = End(); var e = TreeMap.Snap(n); if (n is not null) _m.Delete(n); return e; }
        public Map.Entry? lowerEntry(object? k) => TreeMap.Snap(Near(k, false, false));
        public Map.Entry? floorEntry(object? k) => TreeMap.Snap(Near(k, false, true));
        public Map.Entry? ceilingEntry(object? k) => TreeMap.Snap(Near(k, true, true));
        public Map.Entry? higherEntry(object? k) => TreeMap.Snap(Near(k, true, false));
        public object? lowerKey(object? k) => Near(k, false, false)?.K;
        public object? floorKey(object? k) => Near(k, false, true)?.K;
        public object? ceilingKey(object? k) => Near(k, true, true)?.K;
        public object? higherKey(object? k) => Near(k, true, false)?.K;

        public NavigableMap subMap(object? from, bool fi, object? to, bool ti)
        {
            if (!MayBound(from, fi)) throw new java.lang.IllegalArgumentException("fromKey out of range");
            if (!MayBound(to, ti)) throw new java.lang.IllegalArgumentException("toKey out of range");
            return _desc ? Make(_m, true, to, ti, true, from, fi, true) : Make(_m, true, from, fi, true, to, ti, false);
        }
        public NavigableMap headMap(object? to, bool incl)
        {
            if (!MayBound(to, incl)) throw new java.lang.IllegalArgumentException("toKey out of range");
            return _desc ? Make(_m, true, to, incl, _hasHi, _hi, _hiIncl, true) : Make(_m, _hasLo, _lo, _loIncl, true, to, incl, false);
        }
        public NavigableMap tailMap(object? from, bool incl)
        {
            if (!MayBound(from, incl)) throw new java.lang.IllegalArgumentException("fromKey out of range");
            return _desc ? Make(_m, _hasLo, _lo, _loIncl, true, from, incl, true) : Make(_m, true, from, incl, _hasHi, _hi, _hiIncl, false);
        }
        public SortedMap headMap(object? to) => headMap(to, false);
        public SortedMap tailMap(object? from) => tailMap(from, true);
        public SortedMap subMap(object? from, object? to) => subMap(from, true, to, false);
        public NavigableMap descendingMap() => new TreeRange(_m, _hasLo, _lo, _loIncl, _hasHi, _hi, _hiIncl, !_desc);
        public NavigableSet navigableKeySet() => new NavKeySet(this);
        public NavigableSet descendingKeySet() => descendingMap().navigableKeySet();
        public override Set keySet() => navigableKeySet();
        public override Set entrySet() => new NavEntrySet(this, this);
        public override Collection values() => new NavValues(this, this);
        public Iterator Iter(int kind, bool backwards) => new TreeMap.TreeIter(_m, kind, backwards != _desc, backwards != _desc ? Highest() : Lowest(), this);
    }

    internal sealed class NavEntrySet(NavigableMap m, NavIter it) : AbstractSet
    {
        public override int size() => m.size();
        public override Iterator iterator() => it.Iter(2, false);
        public override bool contains(object? o) => o is Map.Entry e && (m.get(e.getKey()) is { } v ? Rt.Eq(v, e.getValue()) : e.getValue() is null && m.containsKey(e.getKey()));
        public override bool remove(object? o) { if (!contains(o)) return false; m.remove(((Map.Entry)o!).getKey()); return true; }
        public override void clear() { if (m is TreeMap) m.clear(); else base.clear(); }
    }
    internal sealed class NavValues(NavigableMap m, NavIter it) : AbstractCollection
    {
        public override int size() => m.size();
        public override Iterator iterator() => it.Iter(1, false);
        public override void clear() { if (m is TreeMap) m.clear(); else base.clear(); }
    }

    /// the navigable set of a navigable map's keys (a live view; keys cannot be added)
    public class NavKeySet : AbstractSet, NavigableSet
    {
        internal readonly NavigableMap m;
        internal NavKeySet(NavigableMap map) { m = map; }
        protected virtual NavigableSet Over(NavigableMap map) => new NavKeySet(map);
        public override Iterator iterator() => ((NavIter)m).Iter(0, false);
        public Iterator descendingIterator() => ((NavIter)m).Iter(0, true);
        public override int size() => m.size();
        public override bool isEmpty() => m.isEmpty();
        public override bool contains(object? o) => m.containsKey(o);
        public override bool remove(object? o) { int n = m.size(); m.remove(o); return m.size() != n; }
        public override void clear() { if (m is TreeMap) m.clear(); else m.entrySet().clear(); }
        public Comparator? comparator() => m.comparator();
        public object? first() => m.firstKey();
        public object? last() => m.lastKey();
        public object? getFirst() => m.firstKey();
        public object? getLast() => m.lastKey();
        public object? lower(object? e) => m.lowerKey(e);
        public object? floor(object? e) => m.floorKey(e);
        public object? ceiling(object? e) => m.ceilingKey(e);
        public object? higher(object? e) => m.higherKey(e);
        public object? pollFirst() => m.pollFirstEntry()?.getKey();
        public object? pollLast() => m.pollLastEntry()?.getKey();
        public NavigableSet descendingSet() => Over(m.descendingMap());
        public virtual NavigableSet reversed() => descendingSet();
        public SortedSet headSet(object? to) => headSet(to, false);
        public NavigableSet headSet(object? to, bool incl) => Over(m.headMap(to, incl));
        public SortedSet tailSet(object? from) => tailSet(from, true);
        public NavigableSet tailSet(object? from, bool incl) => Over(m.tailMap(from, incl));
        public SortedSet subSet(object? from, object? to) => subSet(from, true, to, false);
        public NavigableSet subSet(object? from, bool fromIncl, object? to, bool toIncl) => Over(m.subMap(from, fromIncl, to, toIncl));
    }

    public class TreeSet : NavKeySet, java.lang.Cloneable, java.io.Serializable
    {
        static readonly object PRESENT = new();
        internal TreeSet(NavigableMap map) : base(map) { }
        protected override NavigableSet Over(NavigableMap map) => new TreeSet(map);
        public TreeSet() : base(new TreeMap()) { }
        public TreeSet(Comparator? c) : base(new TreeMap(c)) { }
        public TreeSet(Collection c) : base(new TreeMap()) { addAll(c); }
        public TreeSet(SortedSet s) : base(new TreeMap(s.comparator())) { addAll(s); }
        public override bool add(object? e) => m.put(e, PRESENT) == null;
        public virtual object clone() => new TreeSet(new TreeMap((SortedMap)m));
    }
}
