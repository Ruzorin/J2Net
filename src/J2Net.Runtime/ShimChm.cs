// JDK shim: java.util.concurrent.ConcurrentHashMap (clean-room, written from SPEC.md section 3; see PROVENANCE.md).
// Iteration order, growth points and the order changes caused by growth equal the JVM's for the same operation
// sequence. NOTE: every operation runs under one lock per map (same results as the JDK, different contention);
// iterators are weakly consistent and never throw ConcurrentModificationException.
using J2Net;
using java.util;
using java.util.function;

namespace java.util.concurrent
{
    public interface ConcurrentMap : Map { }

    public class ConcurrentHashMap : AbstractMap, ConcurrentMap, java.io.Serializable
    {
        const int DefaultCapacity = 16, TreeAt = 8, ListAt = 6, TreeMinTable = 64;
        const float DefaultLoad = 0.75f;

        /// a slot whose bucket has moved to a larger table during growth
        sealed class Relay(object?[] next) { internal readonly object?[] Next = next; }

        readonly object _gate = new();
        volatile object?[]? _slots;
        long _count;
        int _grownAt;          // grow once _count reaches this (capacity - capacity/4)
        int _firstCapacity;    // capacity of the first table (0 = default) while _slots is null
        KeySetView? _keys; Collection? _vals; Set? _entries;

        public ConcurrentHashMap() { }
        public ConcurrentHashMap(int initialCapacity) : this(initialCapacity, DefaultLoad, 1) { }
        public ConcurrentHashMap(int initialCapacity, float loadFactor) : this(initialCapacity, loadFactor, 1) { }
        public ConcurrentHashMap(int initialCapacity, float loadFactor, int concurrencyLevel)
        {
            if (!(loadFactor > 0f) || initialCapacity < 0 || concurrencyLevel <= 0) throw new java.lang.IllegalArgumentException();
            if (initialCapacity < concurrencyLevel) initialCapacity = concurrencyLevel;
            long wanted = (long)(1.0 + (float)(long)initialCapacity / loadFactor);
            _firstCapacity = wanted >= Pow2.Max ? Pow2.Max : Pow2.AtLeast((int)wanted);
        }
        public ConcurrentHashMap(Map m) : this(m.size()) { putAll(m); }

        public static KeySetView newKeySet() => new(new ConcurrentHashMap(), true);
        public static KeySetView newKeySet(int n) => new(new ConcurrentHashMap(n), true);

        // ============================================================ hashing, table, growth

        static int Spread(object key) { int h = Rt.Hash(key); return (h ^ (int)((uint)h >> 16)) & 0x7fffffff; }
        static bool SameKey(object? a, object? b) => ReferenceEquals(a, b) || (a is not null && Rt.Eq(a, b));

        object?[] Table()
        {
            var s = _slots;
            if (s is not null) return s;
            int cap = _firstCapacity > 0 ? _firstCapacity : DefaultCapacity;
            _grownAt = cap - (cap >>> 2);
            return _slots = new object?[cap];
        }

        /// a mapping was added: grow while the count has reached the growth point
        void Added()
        {
            _count++;
            while (_slots is { } s && _count >= _grownAt && s.Length < Pow2.Max) Double();
        }

        /// grow until the growth point covers pow2(x + x/2 + 1)
        void Presize(long x)
        {
            int target = x >= (Pow2.Max >>> 1) ? Pow2.Max : Pow2.AtLeast(x + (x >>> 1) + 1);
            if (_slots is null)
            {
                int cap = Math.Max(_firstCapacity, target);
                _slots = new object?[cap]; _grownAt = cap - (cap >>> 2);
            }
            while (target > _grownAt && _slots!.Length < Pow2.Max) Double();
        }

        /// move every bucket into a table twice the size, processing buckets from the highest index down
        void Double()
        {
            var src = _slots!; int n = src.Length;
            var dst = new object?[n << 1];
            var relay = new Relay(dst);
            for (int i = n - 1; i >= 0; i--)
            {
                switch (src[i])
                {
                    case Grove g: MoveGrove(g, dst, i, n); break;
                    case Cell c: MoveChain(c, dst, i, n); break;
                }
                src[i] = relay;
            }
            _slots = dst;
            _grownAt = (n << 1) - (n >>> 1);
        }

        /// the longest tail of the chain that goes to one side moves as it is; every cell before it is copied and pushed
        /// onto the front of its side (old cells are left untouched for iterators still walking them)
        static void MoveChain(Cell head, object?[] dst, int i, int bit)
        {
            Cell tail = head; bool tailHigh = (head.Code & bit) != 0;
            for (var c = head.Link; c is not null; c = c.Link)
            {
                bool high = (c.Code & bit) != 0;
                if (high != tailHigh) { tail = c; tailHigh = high; }
            }
            Cell? low = tailHigh ? null : tail, highList = tailHigh ? tail : null;
            for (var c = head; !ReferenceEquals(c, tail); c = c.Link!)
            {
                var copy = c.CopyBare();
                if ((c.Code & bit) == 0) { copy.Link = low; low = copy; }
                else { copy.Link = highList; highList = copy; }
            }
            dst[i] = low; dst[i + bit] = highList;
        }

        static void MoveGrove(Grove g, object?[] dst, int i, int bit)
        {
            var low = new System.Collections.Generic.List<Cell>(); var high = new System.Collections.Generic.List<Cell>();
            for (var c = g.Head; c is not null; c = c.Link) ((c.Code & bit) == 0 ? low : high).Add(c);
            dst[i] = Settle(g, low, high.Count == 0);
            dst[i + bit] = Settle(g, high, low.Count == 0);
        }

        static object? Settle(Grove g, System.Collections.Generic.List<Cell> part, bool tookAll)
        {
            if (part.Count == 0) return null;
            if (part.Count <= ListAt) return Chain(part);
            if (tookAll) return g;
            return Grove.Plant(Chain(part));
        }

        /// fresh cells for a run, chained in order
        static Cell Chain(System.Collections.Generic.IEnumerable<Cell> run)
        {
            Cell? head = null, end = null;
            foreach (var c in run) { var n = c.CopyBare(); if (end is null) head = n; else end.Link = n; end = n; }
            return head!;
        }
        static System.Collections.Generic.IEnumerable<Cell> Run(Cell? first) { for (var c = first; c is not null; c = c.Link) yield return c; }

        /// a chain reached the tree size: tree in a big table, presize request otherwise
        void ToTree(object?[] s, int i)
        {
            if (s.Length < TreeMinTable) { Presize(s.Length << 1); return; }
            if (s[i] is Cell head and not Grove) s[i] = Grove.Plant(Chain(Run(head)));
        }

        // ============================================================ core operations (caller holds _gate)

        Cell? Find(object key)
        {
            var s = _slots; if (s is null) return null;
            int code = Spread(key);
            return s[code & (s.Length - 1)] switch
            {
                Grove g => g.Lookup(code, key),
                Cell c => FindInChain(c, code, key),
                _ => null,
            };
        }
        static Cell? FindInChain(Cell? c, int code, object key)
        {
            for (; c is not null; c = c.Link) if (c.Code == code && SameKey(key, c.K)) return c;
            return null;
        }

        /// the shared shape of put/compute-style updates: locate the key's cell (or its absence) and the bucket size,
        /// let `decide` choose the new value (null = remove / do not add), then apply it
        object? Update(object key, Func<Cell?, (object? value, bool write)> decide, out bool added)
        {
            added = false;
            var s = Table();
            int code = Spread(key), i = code & (s.Length - 1);
            switch (s[i])
            {
                case null:
                {
                    var (v, write) = decide(null);
                    if (!write || v is null) return null;
                    s[i] = new Cell(code, key, v);
                    added = true;
                    return v;
                }
                case Grove g:
                {
                    var hit = g.Lookup(code, key);
                    var (v, write) = decide(hit);
                    if (!write) return v;
                    if (hit is not null)
                    {
                        if (v is not null) hit.V = v; else DropFromGrove(s, i, g, hit);
                        return v;
                    }
                    if (v is null) return null;
                    g.Insert(code, key, () => new Cell(code, key, v), true);
                    added = true;
                    return v;
                }
                default:
                {
                    var head = (Cell)s[i]!;
                    int position = 0; Cell? before = null, hit = null, last = head;
                    for (var c = head; c is not null; before = c, c = c.Link)
                    {
                        position++; last = c;
                        if (c.Code == code && SameKey(key, c.K)) { hit = c; break; }
                    }
                    var (v, write) = decide(hit);
                    object? result = v;
                    if (write)
                    {
                        if (hit is not null)
                        {
                            if (v is not null) hit.V = v;
                            else if (before is null) s[i] = hit.Link; else before.Link = hit.Link;
                        }
                        else if (v is not null) { last.Link = new Cell(code, key, v); added = true; }
                    }
                    if (position >= TreeAt) ToTree(s, i);
                    return result;
                }
            }
        }

        void DropFromGrove(object?[] s, int i, Grove g, Cell c)
        {
            g.Unlink(c);
            if (g.Head is null) { s[i] = null; return; }
            if (g.Sparse()) { s[i] = Chain(Run(g.Head)); return; }
            g.Detach(c);
        }

        /// replace (value != null) or remove (value == null) the mapping of key, if its value matches `expect` (null = any)
        object? Replace(object key, object? value, object? expect)
        {
            var s = _slots; if (s is null) return null;
            int code = Spread(key), i = code & (s.Length - 1);
            Cell? hit = null, before = null; var g = s[i] as Grove;
            if (g is not null) hit = g.Lookup(code, key);
            else for (var c = s[i] as Cell; c is not null; before = c, c = c.Link) if (c.Code == code && SameKey(key, c.K)) { hit = c; break; }
            if (hit is null) return null;
            var was = hit.V;
            if (expect is not null && !ReferenceEquals(expect, was) && !Rt.Eq(expect, was)) return null;
            if (value is not null) { hit.V = value; return was; }
            if (g is not null) DropFromGrove(s, i, g, hit);
            else if (before is null) s[i] = hit.Link; else before.Link = hit.Link;
            _count--;
            return was;
        }

        object? PutCore(object? key, object? value, bool keepCurrent)
        {
            Rt.Nn(key); Rt.Nn(value);
            lock (_gate)
            {
                object? previous = null;
                Update(key!, hit =>
                {
                    if (hit is null) return (value, true);
                    previous = hit.V;
                    return keepCurrent ? (hit.V, false) : (value, true);
                }, out bool added);
                if (added) Added();
                return previous;
            }
        }

        // ============================================================ Map API

        public override int size() { lock (_gate) return _count > int.MaxValue ? int.MaxValue : (int)_count; }
        public long mappingCount() { lock (_gate) return _count; }
        public override bool isEmpty() => mappingCount() == 0;
        public override object? get(object? key) { Rt.Nn(key); lock (_gate) return Find(key!)?.V; }
        public override bool containsKey(object? key) => get(key) is not null;
        public override bool containsValue(object? value)
        {
            Rt.Nn(value);
            for (var t = new Trail(this); t.Next() is { } c; ) { var v = c.V; if (ReferenceEquals(v, value) || (v is not null && Rt.Eq(value, v))) return true; }
            return false;
        }
        public bool contains(object? value) => containsValue(value);
        public override object? put(object? key, object? value) => PutCore(key, value, false);
        public override object? putIfAbsent(object? key, object? value) => PutCore(key, value, true);
        public override void putAll(Map m)
        {
            lock (_gate) { if (_slots is not null) Presize(_count + m.size()); }
            var it = m.entrySet().iterator();
            while (it.hasNext()) { var e = (Map.Entry)it.next()!; PutCore(e.getKey(), e.getValue(), false); }
        }
        public override object? remove(object? key) { Rt.Nn(key); lock (_gate) return Replace(key!, null, null); }
        public bool remove(object? key, object? value) { Rt.Nn(key); if (value is null) return false; lock (_gate) return Replace(key!, null, value) is not null; }
        public bool replace(object? key, object? oldValue, object? newValue)
        {
            Rt.Nn(key); Rt.Nn(oldValue); Rt.Nn(newValue);
            lock (_gate) return Replace(key!, newValue, oldValue) is not null;
        }
        public object? replace(object? key, object? value) { Rt.Nn(key); Rt.Nn(value); lock (_gate) return Replace(key!, value, null); }
        public override void clear() { lock (_gate) { if (_slots is { } s) Array.Clear(s); _count = 0; } }

        public override object? computeIfAbsent(object? key, Function f)
        {
            Rt.Nn(key); Rt.Nn(f);
            lock (_gate)
            {
                var r = Update(key!, hit => hit is not null ? (hit.V, false) : (f.apply(key), true), out bool added);
                if (added) Added();
                return r;
            }
        }
        public override object? computeIfPresent(object? key, BiFunction f)
        {
            Rt.Nn(key); Rt.Nn(f);
            lock (_gate)
            {
                Table();   // like every compute-style call, this creates the first table
                var hit = Find(key!);
                if (hit is null) return null;
                var v = f.apply(key, hit.V);
                if (v is not null) { hit.V = v; return v; }
                Replace(key!, null, null);
                return null;
            }
        }
        public override object? compute(object? key, BiFunction f)
        {
            Rt.Nn(key); Rt.Nn(f);
            lock (_gate)
            {
                bool removed = false;
                var r = Update(key!, hit => { var v = f.apply(key, hit?.V); removed = hit is not null && v is null; return (v, true); }, out bool added);
                if (removed) _count--;
                if (added) Added();
                return r;
            }
        }
        public override object? merge(object? key, object? value, BiFunction f)
        {
            Rt.Nn(key); Rt.Nn(value); Rt.Nn(f);
            lock (_gate)
            {
                bool removed = false;
                var r = Update(key!, hit =>
                {
                    if (hit is null) return (value, true);
                    var v = f.apply(hit.V, value); removed = v is null; return (v, true);
                }, out bool added);
                if (removed) _count--;
                if (added) Added();
                return r;
            }
        }
        public override object? getOrDefault(object? key, object? d) => get(key) ?? d;
        public override void forEach(BiConsumer action) { Rt.Nn(action); for (var t = new Trail(this); t.Next() is { } c; ) action.accept(c.K, c.V); }
        public override void replaceAll(BiFunction f)
        {
            Rt.Nn(f);
            for (var t = new Trail(this); t.Next() is { } c; )
            {
                var current = c.V; var key = c.K!;
                while (true)
                {
                    var nv = f.apply(key, current) ?? throw new java.lang.NullPointerException();
                    lock (_gate) { if (Replace(key, nv, current) is not null) break; }
                    if ((current = get(key)) is null) break;
                }
            }
        }

        // ============================================================ traversal

        /// weakly consistent walk. Base positions 0..B-1 of the table seen at the start; a slot that has moved to a larger
        /// table is replaced by its positions p, p + (size of the table it was found in), ... of that larger table,
        /// recursively. Inside a bucket the walk follows the cells' links from where it is.
        internal sealed class Trail
        {
            sealed class Frame(object?[] t, int pos, int step) { internal readonly object?[] T = t; internal int Pos = pos; internal readonly int Step = step; }
            readonly ConcurrentHashMap _m;
            readonly System.Collections.Generic.Stack<Frame> _frames = new();
            Cell? _at;
            internal Trail(ConcurrentHashMap m) { _m = m; var s = m._slots; if (s is not null) _frames.Push(new Frame(s, 0, 1)); }
            internal Cell? Next()
            {
                lock (_m._gate)
                {
                    if (_at?.Link is { } n) return _at = n;
                    while (_frames.Count > 0)
                    {
                        var f = _frames.Peek();
                        if (f.Pos >= f.T.Length)
                        {
                            _frames.Pop();
                            if (_frames.Count > 0) _frames.Peek().Pos += _frames.Peek().Step;
                            continue;
                        }
                        switch (f.T[f.Pos])
                        {
                            case Relay r: _frames.Push(new Frame(r.Next, f.Pos, f.T.Length)); continue;
                            case Grove g when g.Head is not null: f.Pos += f.Step; return _at = g.Head;
                            case Cell c and not Grove: f.Pos += f.Step; return _at = c;
                            default: f.Pos += f.Step; continue;
                        }
                    }
                    return _at = null;
                }
            }
        }

        /// kind 0 = keys, 1 = values, 2 = entries; the next cell is located in advance
        sealed class Cursor : Iterator
        {
            readonly ConcurrentHashMap _m; readonly int _kind; readonly Trail _t; Cell? _upcoming, _last;
            internal Cursor(ConcurrentHashMap m, int kind) { _m = m; _kind = kind; _t = new Trail(m); _upcoming = _t.Next(); }
            public bool hasNext() => _upcoming is not null;
            public object? next()
            {
                var c = _upcoming ?? throw new NoSuchElementException();
                var k = c.K; var v = c.V;
                _last = c;
                _upcoming = _t.Next();
                return _kind == 0 ? k : _kind == 1 ? v : new Snapshot(k!, v!, _m);
            }
            public void remove()
            {
                var c = _last ?? throw new java.lang.IllegalStateException();
                _last = null;
                lock (_m._gate) _m.Replace(c.K!, null, null);
            }
            public void forEachRemaining(Consumer a) { Rt.Nn(a); while (hasNext()) a.accept(next()); }
        }

        /// entry handed out by entry iterators: a (key, value) pair whose setValue writes through with put
        sealed class Snapshot(object k, object v, ConcurrentHashMap m) : Map.Entry
        {
            object _v = v;
            public object? getKey() => k;
            public object? getValue() => _v;
            public object? setValue(object? x) { Rt.Nn(x); var was = _v; _v = x!; m.put(k, x); return was; }
            public override string ToString() => Rt.Str(k) + "=" + Rt.Str(_v);
            public override int GetHashCode() => Rt.Hash(k) ^ Rt.Hash(_v);
            public override bool Equals(object? o) => o is Map.Entry e && e.getKey() is { } ok && e.getValue() is { } ov && SameKey(ok, k) && SameKey(ov, _v);
        }

        public override Set keySet() => _keys ??= new KeySetView(this, null);
        public KeySetView keySet(object? mappedValue) => new(this, Rt.Nn(mappedValue));
        public override Collection values() => _vals ??= new ValueView(this);
        public override Set entrySet() => _entries ??= new EntryView(this);
        public Enumeration keys() => new IteratorEnumeration(new Cursor(this, 0));
        public Enumeration elements() => new IteratorEnumeration(new Cursor(this, 1));

        sealed class ValueView(ConcurrentHashMap m) : AbstractCollection
        {
            public override Iterator iterator() => new Cursor(m, 1);
            public override int size() => m.size();
            public override void clear() => m.clear();
            public override bool contains(object? o) => m.containsValue(o);
            public override bool remove(object? o)
            {
                if (o is null) return false;
                for (var it = iterator(); it.hasNext(); ) if (Rt.Eq(o, it.next())) { it.remove(); return true; }
                return false;
            }
        }
        sealed class EntryView(ConcurrentHashMap m) : AbstractSet
        {
            public override Iterator iterator() => new Cursor(m, 2);
            public override int size() => m.size();
            public override void clear() => m.clear();
            public override bool contains(object? o) => o is Map.Entry e && e.getKey() is { } k && m.get(k) is { } r && e.getValue() is { } v && SameKey(v, r);
            public override bool remove(object? o) => o is Map.Entry e && e.getKey() is { } k && e.getValue() is { } v && m.remove(k, v);
            public override bool add(object? o) { var e = (Map.Entry)Rt.Nn(o)!; return m.PutCore(e.getKey(), e.getValue(), false) is null; }
        }
        public sealed class KeySetView : AbstractSet
        {
            readonly ConcurrentHashMap m; readonly object? value;
            internal KeySetView(ConcurrentHashMap m, object? value) { this.m = m; this.value = value; }
            internal KeySetView(ConcurrentHashMap m, bool _) : this(m, (object)true) { }
            public ConcurrentHashMap getMap() => m;
            public object? getMappedValue() => value;
            public override Iterator iterator() => new Cursor(m, 0);
            public override int size() => m.size();
            public override bool contains(object? o) => m.containsKey(o);
            public override bool remove(object? o) => m.remove(o) is not null;
            public override void clear() => m.clear();
            public override bool add(object? e) => value is null ? throw new java.lang.UnsupportedOperationException() : m.PutCore(e, value, true) is null;
        }

        public override int hashCode()
        {
            int h = 0;
            for (var t = new Trail(this); t.Next() is { } c; ) h += Rt.Hash(c.K) ^ Rt.Hash(c.V);
            return h;
        }
        public override string toString()
        {
            var sb = new System.Text.StringBuilder("{");
            bool first = true;
            for (var t = new Trail(this); t.Next() is { } c; )
            {
                if (!first) sb.Append(", ");
                first = false;
                sb.Append(ReferenceEquals(c.K, this) ? "(this Map)" : Rt.Str(c.K)).Append('=').Append(ReferenceEquals(c.V, this) ? "(this Map)" : Rt.Str(c.V));
            }
            return sb.Append('}').ToString();
        }
    }
}

namespace java.util
{
    public interface Enumeration
    {
        bool hasMoreElements(); object? nextElement();
        Iterator asIterator() => new Iter(this);
        private sealed class Iter(Enumeration e) : Iterator { public bool hasNext() => e.hasMoreElements(); public object? next() => e.nextElement(); }
    }
    /// java.util.Enumeration over an Iterator
    sealed class IteratorEnumeration(Iterator it) : Enumeration
    {
        public bool hasMoreElements() => it.hasNext();
        public object? nextElement() => it.next();
        public Iterator asIterator() => it;
    }
}
