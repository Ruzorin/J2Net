// JDK shim: java.util.HashMap, LinkedHashMap, HashSet, LinkedHashSet (clean-room, written from SPEC.md sections 1-2),
// TreeMap/TreeSet (sorted array), EnumMap/EnumSet (ordinal order). Iteration order equals the JVM's for the same
// operation sequence and the same key hashCodes; the rules were derived from probes run on the JVM (see PROVENANCE.md).
using System.Runtime.CompilerServices;
using J2Net;
using java.util.function;

namespace java.util
{
    /// java.util.HashMap (re-implements Map so that remove(k,v)/replace resolve to the methods below, not the interface defaults).
    /// Storage: `_slots` holds, per bucket, nothing / a Cell chain / a Grove (tree bucket).
    /// A LinkedHashMap additionally threads every cell on a whole-map sequence (_oldest .. _newest).
    public class HashMap : AbstractMap, Map, java.lang.Cloneable, java.io.Serializable
    {
        const int DefaultCapacity = 16, TreeAt = 8, ListAt = 6, TreeMinTable = 64;
        internal const float DefaultLoad = 0.75f;

        internal object?[]? _slots;           // null until the first insertion
        internal int _count, _mods, _limit;   // _limit: grow when _count exceeds it
        int _wanted;                          // capacity for the first table (0 = default) while _slots is null
        readonly float _load;

        // LinkedHashMap state (unused by a plain HashMap)
        internal readonly bool _linked, _byAccess;
        internal Cell? _oldest, _newest;

        Set? _keys, _entries; Collection? _vals;

        public HashMap(int initialCapacity, float loadFactor) : this(initialCapacity, loadFactor, false, false) { }
        public HashMap(int initialCapacity) : this(initialCapacity, DefaultLoad) { }
        public HashMap() { _load = DefaultLoad; }
        public HashMap(Map m) { _load = DefaultLoad; Absorb(m, false); }
        internal HashMap(int initialCapacity, float loadFactor, bool linked, bool byAccess)
        {
            if (initialCapacity < 0) throw new java.lang.IllegalArgumentException("Illegal initial capacity: " + initialCapacity);
            if (!(loadFactor > 0)) throw new java.lang.IllegalArgumentException("Illegal load factor: " + Rt.Str(loadFactor));
            _load = loadFactor; _wanted = Pow2.AtLeast(initialCapacity); _linked = linked; _byAccess = byAccess;
        }
        internal HashMap(bool linked) { _load = DefaultLoad; _linked = linked; }

        /// capacity request that holds n mappings at the default load factor
        internal static int CalcCapacity(int n) => (int)Math.Ceiling(n / (double)DefaultLoad);
        internal static int CheckedMappings(int n) => n < 0 ? throw new java.lang.IllegalArgumentException("Negative number of mappings: " + n) : n;
        public static HashMap newHashMap(int n) => new(CalcCapacity(CheckedMappings(n)));

        // ============================================================ hashing and sizing

        internal static int Spread(object? key) { if (key is null) return 0; int h = Rt.Hash(key); return h ^ (int)((uint)h >> 16); }
        static bool SameKey(object? a, object? b) => ReferenceEquals(a, b) || (a is not null && Rt.Eq(a, b));
        int FloorLimit(int capacity) { float f = capacity * _load; return capacity < Pow2.Max && f < Pow2.Max ? (int)f : int.MaxValue; }

        /// create the first table, or double the current one and redistribute
        void Grow()
        {
            if (_slots is null)
            {
                int cap = _wanted > 0 ? _wanted : DefaultCapacity;
                _slots = new object?[cap];
                _limit = _wanted > 0 ? FloorLimit(cap) : (int)(DefaultLoad * DefaultCapacity);
                return;
            }
            int old = _slots.Length;
            if (old >= Pow2.Max) { _limit = int.MaxValue; return; }
            int cap2 = old * 2;
            _limit = old >= DefaultCapacity && cap2 < Pow2.Max ? _limit << 1 : FloorLimit(cap2);
            var dst = new object?[cap2];
            for (int i = 0; i < old; i++)
            {
                switch (_slots[i])
                {
                    case Cell c: SplitChain(c, dst, i, old); break;
                    case Grove g: SplitGrove(g, dst, i, old); break;
                }
            }
            _slots = dst;
        }

        static void SplitChain(Cell? c, object?[] dst, int i, int bit)
        {
            Cell? lowHead = null, lowEnd = null, highHead = null, highEnd = null;
            while (c is not null)
            {
                var following = c.Link; c.Link = null;
                if ((c.Code & bit) == 0) { if (lowEnd is null) lowHead = c; else lowEnd.Link = c; lowEnd = c; }
                else { if (highEnd is null) highHead = c; else highEnd.Link = c; highEnd = c; }
                c = following;
            }
            dst[i] = lowHead; dst[i + bit] = highHead;
        }

        void SplitGrove(Grove g, object?[] dst, int i, int bit)
        {
            var low = new System.Collections.Generic.List<Cell>(); var high = new System.Collections.Generic.List<Cell>();
            for (var c = g.Head; c is not null; c = c.Link) ((c.Code & bit) == 0 ? low : high).Add(c);
            dst[i] = Settle(g, low, high.Count == 0);
            dst[i + bit] = Settle(g, high, low.Count == 0);
        }

        /// one half of a split tree bucket: small halves become chains of fresh cells; a half that kept everything keeps
        /// its tree as it is; otherwise the half's cells are planted into a new tree
        object? Settle(Grove g, System.Collections.Generic.List<Cell> part, bool tookAll)
        {
            if (part.Count == 0) return null;
            if (part.Count <= ListAt) return Flatten(part);
            if (tookAll) return g;
            for (int j = 0; j < part.Count; j++) part[j].Link = j + 1 < part.Count ? part[j + 1] : null;
            var t = Grove.Plant(part[0]);
            t.TopFirst();
            return t;
        }

        /// fresh plain cells for a run of cells, chained in that order (LinkedHashMap positions carried over)
        Cell Flatten(System.Collections.Generic.IReadOnlyList<Cell> run)
        {
            Cell? head = null, end = null;
            foreach (var c in run)
            {
                var n = Renew(c);
                if (end is null) head = n; else end.Link = n;
                end = n;
            }
            return head!;
        }
        Cell Flatten(Cell? first) { var run = new System.Collections.Generic.List<Cell>(); for (var c = first; c is not null; c = c.Link) run.Add(c); return Flatten(run); }

        /// a fresh copy of a cell that takes over its place in the LinkedHashMap sequence (the old object is detached)
        Cell Renew(Cell c)
        {
            var n = c.CopyBare();
            if (_linked)
            {
                n.Older = c.Older; n.Newer = c.Newer;
                if (n.Older is null) _oldest = n; else n.Older.Newer = n;
                if (n.Newer is null) _newest = n; else n.Newer.Older = n;
                c.Older = c.Newer = null;
            }
            return n;
        }

        /// a bucket whose chain reached the tree size: a small table doubles instead
        void ToTree(int code)
        {
            var s = _slots!;
            if (s.Length < TreeMinTable) { Grow(); return; }
            int i = code & (s.Length - 1);
            if (s[i] is not Cell head) return;
            var copy = Flatten(head);
            var g = Grove.Plant(copy);
            g.TopFirst();
            s[i] = g;
        }

        // ============================================================ cells and the LinkedHashMap sequence

        Cell Make(int code, object? k, object? v)
        {
            var c = new Cell(code, k, v);
            if (_linked) { c.Older = _newest; if (_newest is null) _oldest = c; else _newest.Newer = c; _newest = c; }
            return c;
        }
        void Forget(Cell c)
        {
            if (!_linked) return;
            if (c.Older is null) _oldest = c.Newer; else c.Older.Newer = c.Newer;
            if (c.Newer is null) _newest = c.Older; else c.Newer.Older = c.Older;
            c.Older = c.Newer = null;
        }
        /// access-ordered LinkedHashMap: a touched cell becomes the newest (a structural modification)
        internal void Touched(Cell c)
        {
            if (!_byAccess || ReferenceEquals(c, _newest)) return;
            Forget(c);
            c.Older = _newest; if (_newest is null) _oldest = c; else _newest.Newer = c; _newest = c;
            _mods++;
        }
        /// LinkedHashMap: offer the eldest mapping for removal after a mapping was added
        void AfterAdd(bool evict)
        {
            if (evict && _linked && _oldest is { } eldest && OfferEldest(eldest)) Drop(Spread(eldest.K), eldest.K, null, false, true);
        }
        internal virtual bool OfferEldest(Map.Entry eldest) => false;

        // ============================================================ lookup, insert, remove

        internal Cell? Find(object? key)
        {
            var s = _slots; if (s is null || _count == 0) return null;
            int code = Spread(key);
            switch (s[code & (s.Length - 1)])
            {
                case Grove g: return g.Lookup(code, key);
                case Cell c:
                    for (; c is not null; c = c.Link!) if (c.Code == code && SameKey(c.K, key)) return c;
                    return null;
                default: return null;
            }
        }

        /// put-style insert: append to a chain, or tree insert. keepCurrent: putIfAbsent semantics
        internal object? Store(object? key, object? value, bool keepCurrent, bool evict)
        {
            int code = Spread(key);
            if (_slots is null || _slots.Length == 0) Grow();
            var s = _slots!; int i = code & (s.Length - 1);
            Cell? hit = null;
            switch (s[i])
            {
                case null: s[i] = Make(code, key, value); break;
                case Grove g:
                    hit = g.Insert(code, key, () => Make(code, key, value), false);
                    break;
                case Cell head:
                    int length = 0; Cell last = head;
                    for (var c = head; c is not null; c = c.Link) { length++; last = c; if (c.Code == code && SameKey(c.K, key)) { hit = c; break; } }
                    if (hit is null)
                    {
                        last.Link = Make(code, key, value);
                        if (length >= TreeAt) ToTree(code);
                    }
                    break;
            }
            if (hit is not null)
            {
                var was = hit.V;
                if (!keepCurrent || was is null) hit.V = value;
                Touched(hit);
                return was;
            }
            _mods++;
            if (++_count > _limit) Grow();
            AfterAdd(evict);
            return null;
        }

        /// compute-style insert of a key known to be absent: chain front, or tree insert
        void StoreFront(int code, object? key, object? value)
        {
            var s = _slots!; int i = code & (s.Length - 1);
            switch (s[i])
            {
                case Grove g: g.Insert(code, key, () => Make(code, key, value), false); break;
                case Cell head:
                    int length = 0; for (var c = head; c is not null; c = c.Link) length++;
                    var n = Make(code, key, value); n.Link = head; s[i] = n;
                    if (length + 1 >= TreeAt) ToTree(code);
                    break;
                default: s[i] = Make(code, key, value); break;
            }
        }

        /// compute/computeIfAbsent/merge grow before looking (and never after inserting)
        void PrepareCompute() { if (_slots is null || _slots.Length == 0 || _count > _limit) Grow(); }

        /// remove by key (and value if matchValue). movable = false for iterator removal: no root move, no conversion to a chain
        internal Cell? Drop(int code, object? key, object? value, bool matchValue, bool movable)
        {
            var s = _slots; if (s is null || _count == 0) return null;
            int i = code & (s.Length - 1);
            Cell? found = null, before = null;
            var g = s[i] as Grove;
            if (g is not null) found = g.Lookup(code, key);
            else for (var c = s[i] as Cell; c is not null; before = c, c = c.Link) if (c.Code == code && SameKey(c.K, key)) { found = c; break; }
            if (found is null) return null;
            if (matchValue && !SameKey(value, found.V)) return null;
            if (g is not null) DropFromGrove(g, i, found, movable);
            else if (before is null) s[i] = found.Link; else before.Link = found.Link;
            _mods++; _count--;
            Forget(found);
            return found;
        }

        void DropFromGrove(Grove g, int i, Cell c, bool movable)
        {
            g.Unlink(c);
            if (g.Head is null) { _slots![i] = null; return; }
            if (movable && g.Sparse()) { _slots![i] = Flatten(g.Head); return; }
            g.Detach(c);
            if (movable) g.TopFirst();
        }

        internal void Absorb(Map m, bool evict)
        {
            int n = m.size();
            if (n <= 0) return;
            if (_slots is null)
            {
                double want = Math.Ceiling(n / (double)_load);
                int t = want < Pow2.Max ? (int)want : Pow2.Max;
                if (t > _wanted) _wanted = Pow2.AtLeast(t);
            }
            else while (n > _limit && _slots.Length < Pow2.Max) Grow();
            var it = m.entrySet().iterator();
            while (it.hasNext()) { var e = (Map.Entry)it.next()!; Store(e.getKey(), e.getValue(), false, evict); }
        }

        // ============================================================ Map API

        public override int size() => _count;
        public override bool isEmpty() => _count == 0;
        public override object? get(object? key) { var c = Find(key); if (c is null) return null; Touched(c); return c.V; }
        public override bool containsKey(object? key) => Find(key) is not null;
        public override object? put(object? key, object? value) => Store(key, value, false, true);
        public override void putAll(Map m) => Absorb(m, true);
        public override object? remove(object? key) => Drop(Spread(key), key, null, false, true)?.V;
        public override void clear()
        {
            _mods++;
            if (_slots is not null && _count > 0) { _count = 0; Array.Clear(_slots); }
            _oldest = _newest = null;
        }
        public override bool containsValue(object? value)
        {
            for (var w = new Walk(this, 2); w.HasMore; ) if (SameKey(value, w.Step().V)) return true;
            return false;
        }
        public override object? getOrDefault(object? key, object? d) { var c = Find(key); if (c is null) return d; Touched(c); return c.V; }
        public override object? putIfAbsent(object? key, object? value) => Store(key, value, true, true);
        public bool remove(object? key, object? value) => Drop(Spread(key), key, value, true, true) is not null;
        public bool replace(object? key, object? ov, object? nv)
        {
            var c = Find(key);
            if (c is null || !SameKey(c.V, ov)) return false;
            c.V = nv; Touched(c); return true;
        }
        public object? replace(object? key, object? value)
        {
            var c = Find(key); if (c is null) return null;
            var was = c.V; c.V = value; Touched(c); return was;
        }

        public override object? computeIfAbsent(object? key, Function f)
        {
            Rt.Nn(f);
            PrepareCompute();
            int code = Spread(key);
            var c = Find(key);
            if (c is not null && c.V is not null) { Touched(c); return c.V; }
            int seen = _mods;
            var v = f.apply(key);
            if (seen != _mods) throw new ConcurrentModificationException();
            if (v is null) return null;
            if (c is not null) { c.V = v; Touched(c); return v; }
            StoreFront(code, key, v);
            _mods = seen + 1; _count++;
            AfterAdd(true);
            return v;
        }

        public override object? computeIfPresent(object? key, BiFunction f)
        {
            Rt.Nn(f);
            var c = Find(key);
            if (c is null || c.V is null) return null;
            int seen = _mods;
            var v = f.apply(key, c.V);
            if (seen != _mods) throw new ConcurrentModificationException();
            if (v is null) { Drop(Spread(key), key, null, false, true); return null; }
            c.V = v; Touched(c); return v;
        }

        public override object? compute(object? key, BiFunction f)
        {
            Rt.Nn(f);
            PrepareCompute();
            int code = Spread(key);
            var c = Find(key);
            int seen = _mods;
            var v = f.apply(key, c?.V);
            if (seen != _mods) throw new ConcurrentModificationException();
            if (c is not null)
            {
                if (v is not null) { c.V = v; Touched(c); }
                else Drop(code, key, null, false, true);
            }
            else if (v is not null)
            {
                StoreFront(code, key, v);
                _mods = seen + 1; _count++;
                AfterAdd(true);
            }
            return v;
        }

        public override object? merge(object? key, object? value, BiFunction f)
        {
            Rt.Nn(value); Rt.Nn(f);
            PrepareCompute();
            int code = Spread(key);
            var c = Find(key);
            if (c is not null)
            {
                object? v = value;
                if (c.V is not null)
                {
                    int seen = _mods;
                    v = f.apply(c.V, value);
                    if (seen != _mods) throw new ConcurrentModificationException();
                }
                if (v is not null) { c.V = v; Touched(c); }
                else Drop(code, key, null, false, true);
                return v;
            }
            StoreFront(code, key, value);
            _mods++; _count++;
            AfterAdd(true);
            return value;
        }

        public override void forEach(BiConsumer action)
        {
            Rt.Nn(action);
            if (_count == 0) return;
            int seen = _mods;
            for (var w = new Walk(this, 2); w.HasMore; ) { var c = w.Step(); action.accept(c.K, c.V); }
            if (seen != _mods) throw new ConcurrentModificationException();
        }
        public override void replaceAll(BiFunction f)
        {
            Rt.Nn(f);
            if (_count == 0) return;
            int seen = _mods;
            for (var w = new Walk(this, 2); w.HasMore; ) { var c = w.Step(); c.V = f.apply(c.K, c.V); }
            if (seen != _mods) throw new ConcurrentModificationException();
        }

        public virtual object clone()
        {
            var copy = (HashMap)MemberwiseClone();
            copy._slots = null; copy._count = 0; copy._mods = 0; copy._limit = 0; copy._wanted = 0;
            copy._oldest = copy._newest = null; copy._keys = copy._entries = null; copy._vals = null;
            copy.Absorb(this, false);
            return copy;
        }

        public override Set keySet() => _keys ??= new KeyView(this);
        public override Collection values() => _vals ??= new ValueView(this);
        public override Set entrySet() => _entries ??= new EntryView(this);

        // ============================================================ traversal

        /// snapshot-free traversal over cells: table order (bucket by bucket) or, for a LinkedHashMap, its sequence.
        /// Used by forEach-like loops that check modifications themselves.
        internal struct Walk
        {
            readonly HashMap _m; readonly object?[]? _s; int _slot; Cell? _at;
            internal Walk(HashMap m, int _) { _m = m; _s = m._slots; _slot = 0; _at = null; _at = m._linked ? m._oldest : NextFilled(); }
            Cell? NextFilled()
            {
                if (_s is null) return null;
                while (_slot < _s.Length)
                {
                    var o = _s[_slot++];
                    if (o is Cell c) return c;
                    if (o is Grove g) return g.Head;
                }
                return null;
            }
            internal readonly bool HasMore => _at is not null;
            internal Cell Step() { var c = _at!; _at = _m._linked ? c.Newer : c.Link ?? NextFilled(); return c; }
        }

        /// fail-fast iterator (kind 0 = keys, 1 = values, 2 = entries). The following cell is located in advance.
        internal sealed class Cursor : Iterator
        {
            readonly HashMap _m; readonly int _kind; int _expect, _slot; Cell? _upcoming, _last;
            internal Cursor(HashMap m, int kind)
            {
                _m = m; _kind = kind; _expect = m._mods;
                _upcoming = m._linked ? m._oldest : (m._count > 0 ? Scan() : null);
            }
            Cell? Scan()
            {
                var s = _m._slots; if (s is null) return null;
                while (_slot < s.Length)
                {
                    var o = s[_slot++];
                    if (o is Cell c) return c;
                    if (o is Grove g) return g.Head;
                }
                return null;
            }
            public bool hasNext() => _upcoming is not null;
            public object? next()
            {
                if (_m._mods != _expect) throw new ConcurrentModificationException();
                var c = _upcoming ?? throw new NoSuchElementException();
                _last = c;
                _upcoming = _m._linked ? c.Newer : c.Link ?? Scan();
                return _kind == 0 ? c.K : _kind == 1 ? c.V : c;
            }
            public void remove()
            {
                var c = _last ?? throw new java.lang.IllegalStateException();
                if (_m._mods != _expect) throw new ConcurrentModificationException();
                _last = null;
                _m.Drop(c.Code, c.K, null, false, false);
                _expect = _m._mods;
            }
            public void forEachRemaining(Consumer a) { Rt.Nn(a); while (hasNext()) a.accept(next()); }
        }
        internal Iterator Iter(int kind) => new Cursor(this, kind);

        void EachView(Consumer action, int kind)
        {
            Rt.Nn(action);
            if (_count == 0) return;
            int seen = _mods;
            for (var w = new Walk(this, 2); w.HasMore; ) { var c = w.Step(); action.accept(kind == 0 ? c.K : kind == 1 ? c.V : c); }
            if (seen != _mods) throw new ConcurrentModificationException();
        }

        internal sealed class KeyView(HashMap m) : AbstractSet
        {
            public override int size() => m._count;
            public override void clear() => m.clear();
            public override Iterator iterator() => m.Iter(0);
            public override bool contains(object? o) => m.containsKey(o);
            public override bool remove(object? key) => m.Drop(Spread(key), key, null, false, true) is not null;
            public override void forEach(Consumer action) => m.EachView(action, 0);
        }
        internal sealed class ValueView(HashMap m) : AbstractCollection
        {
            public override int size() => m._count;
            public override void clear() => m.clear();
            public override Iterator iterator() => m.Iter(1);
            public override bool contains(object? o) => m.containsValue(o);
            public override void forEach(Consumer action) => m.EachView(action, 1);
        }
        internal sealed class EntryView(HashMap m) : AbstractSet
        {
            public override int size() => m._count;
            public override void clear() => m.clear();
            public override Iterator iterator() => m.Iter(2);
            public override bool contains(object? o) => o is Map.Entry e && m.Find(e.getKey()) is { } c && c.Equals(e);
            public override bool remove(object? o) => o is Map.Entry e && m.Drop(Spread(e.getKey()), e.getKey(), e.getValue(), true, true) is not null;
            public override void forEach(Consumer action) => m.EachView(action, 2);
        }
    }

    /// java.util.LinkedHashMap: insertion order, or access order (get/put/compute... move a mapping to the end);
    /// removeEldestEntry is offered the oldest mapping after each added mapping.
    public class LinkedHashMap : HashMap, SequencedMapLike
    {
        public LinkedHashMap() : base(true) { }
        public LinkedHashMap(int cap) : base(cap, DefaultLoad, true, false) { }
        public LinkedHashMap(int cap, float lf) : base(cap, lf, true, false) { }
        public LinkedHashMap(int cap, float lf, bool accessOrder) : base(cap, lf, true, accessOrder) { }
        public LinkedHashMap(Map m) : base(true) { Absorb(m, false); }
        public static LinkedHashMap newLinkedHashMap(int n) => new(CalcCapacity(CheckedMappings(n)));

        protected virtual bool removeEldestEntry(Map.Entry eldest) => false;
        internal override bool OfferEldest(Map.Entry eldest) => removeEldestEntry(eldest);

        public override bool containsValue(object? value)
        {
            for (var c = _oldest; c is not null; c = c.Newer) if (ReferenceEquals(c.V, value) || (value is not null && Rt.Eq(value, c.V))) return true;
            return false;
        }
        public Map.Entry? firstEntry() => _oldest is { } c ? new KeyValueHolder(c.K, c.V) : null;
        public Map.Entry? lastEntry() => _newest is { } c ? new KeyValueHolder(c.K, c.V) : null;
        /// polling removes the way an iterator does (no tree root move, no conversion back to a chain)
        public Map.Entry? pollFirstEntry() => Poll(_oldest);
        public Map.Entry? pollLastEntry() => Poll(_newest);
        Map.Entry? Poll(Cell? c)
        {
            if (c is null) return null;
            var e = new KeyValueHolder(c.K, c.V);
            Drop(c.Code, c.K, null, false, false);
            return e;
        }
    }

    public interface SequencedMapLike { }

    /// java.util.HashSet: the keys of a HashMap (LinkedHashSet: of a LinkedHashMap)
    public class HashSet : AbstractSet, java.lang.Cloneable, java.io.Serializable
    {
        internal HashMap map;
        static readonly object Marker = new();
        public HashSet() { map = new HashMap(); }
        /// sized for max(n, 12) elements, then filled in the collection's order
        public HashSet(Collection c) { map = HashMap.newHashMap(Math.Max(c.size(), 12)); addAll(c); }
        public HashSet(int cap, float lf) { map = new HashMap(cap, lf); }
        public HashSet(int cap) { map = new HashMap(cap); }
        internal HashSet(int cap, float lf, bool linked) { map = new LinkedHashMap(cap, lf); }
        public static HashSet newHashSet(int n) => new(HashMap.CalcCapacity(HashMap.CheckedMappings(n)));
        public override Iterator iterator() => map.keySet().iterator();
        public override int size() => map.size();
        public override bool isEmpty() => map.isEmpty();
        public override bool contains(object? o) => map.containsKey(o);
        public override bool add(object? e) => map.put(e, Marker) == null;
        public override bool remove(object? o) => ReferenceEquals(map.remove(o), Marker);
        public override void clear() => map.clear();
        public virtual object clone() { var s = (HashSet)MemberwiseClone(); s.map = (HashMap)map.clone(); return s; }
        public override object?[] toArray() { var a = new object?[map.size()]; int i = 0; for (var it = map.keySet().iterator(); it.hasNext(); ) a[i++] = it.next(); return a; }
    }

    public class LinkedHashSet : HashSet
    {
        public LinkedHashSet() : base(16, .75f, true) { }
        public LinkedHashSet(int cap) : base(cap, .75f, true) { }
        public LinkedHashSet(int cap, float lf) : base(cap, lf, true) { }
        public LinkedHashSet(Collection c) : base(HashMap.CalcCapacity(Math.Max(c.size(), 12)), .75f, true) { addAll(c); }
        public static LinkedHashSet newLinkedHashSet(int n) => new(HashMap.CalcCapacity(HashMap.CheckedMappings(n)));
        public object? getFirst() => map._oldest is { } c ? c.K : throw new NoSuchElementException();
        public object? getLast() => map._newest is { } c ? c.K : throw new NoSuchElementException();
    }


    // ================================================================== TreeMap / TreeSet

    /// JDK: java.util.TreeMap: comparator (or natural) order. NOTE: sorted array + binary search instead of a red-black tree;
    /// iteration order, lookups and navigation are the same (comparator call counts differ).
    public class TreeMap : AbstractMap, NavigableMap, java.lang.Cloneable, java.io.Serializable
    {
        internal readonly System.Collections.Generic.List<Ent> L = new();
        readonly Comparator? _cmp; internal int modCount;
        internal sealed class Ent(object? k, object? v) : Map.Entry
        {
            internal readonly object? K = k; internal object? V = v;
            public object? getKey() => K; public object? getValue() => V;
            public object? setValue(object? x) { var o = V; V = x; return o; }
            public override string ToString() => Rt.Str(K) + "=" + Rt.Str(V);
            public override int GetHashCode() => Rt.Hash(K) ^ Rt.Hash(V);
            public override bool Equals(object? o) => o is Map.Entry e && Rt.Eq(K, e.getKey()) && Rt.Eq(V, e.getValue());
        }
        public TreeMap() { }
        public TreeMap(Comparator? c) { _cmp = c; }
        public TreeMap(Map m) { if (m is SortedMap sm) _cmp = sm.comparator(); putAll(m); }
        internal int C(object? a, object? b) => _cmp is null ? Rt.Cmp(a, b) : _cmp.compare(a, b);
        /// index of key, or ~insertion point
        internal int Find(object? k)
        {
            if (_cmp is null) Rt.Nn(k);
            int lo = 0, hi = L.Count - 1;
            while (lo <= hi) { int mid = (lo + hi) >>> 1; int c = C(L[mid].K, k); if (c < 0) lo = mid + 1; else if (c > 0) hi = mid - 1; else return mid; }
            return ~lo;
        }
        public override int size() => L.Count;
        public override bool containsKey(object? k) => Find(k) >= 0;
        public override object? get(object? k) { int i = Find(k); return i >= 0 ? L[i].V : null; }
        public override object? put(object? k, object? v)
        {
            if (L.Count == 0) { C(k, k); L.Add(new Ent(k, v)); modCount++; return null; }   // JDK: TreeMap.put: compare(key, key) type/null check
            int i = Find(k);
            if (i >= 0) { var o = L[i].V; L[i].V = v; return o; }
            L.Insert(~i, new Ent(k, v)); modCount++; return null;
        }
        public override object? remove(object? k) { int i = Find(k); if (i < 0) return null; var o = L[i].V; L.RemoveAt(i); modCount++; return o; }
        public override void clear() { L.Clear(); modCount++; }
        public Comparator? comparator() => _cmp;
        public object? firstKey() => L.Count == 0 ? throw new NoSuchElementException() : L[0].K;
        public object? lastKey() => L.Count == 0 ? throw new NoSuchElementException() : L[^1].K;
        static Map.Entry? Snap(Ent? e) => e is null ? null : new AbstractMap_SimpleImmutableEntry(e.K, e.V);
        public Map.Entry? firstEntry() => Snap(L.Count == 0 ? null : L[0]);
        public Map.Entry? lastEntry() => Snap(L.Count == 0 ? null : L[^1]);
        public Map.Entry? pollFirstEntry() { var e = firstEntry(); if (e != null) { L.RemoveAt(0); modCount++; } return e; }
        public Map.Entry? pollLastEntry() { var e = lastEntry(); if (e != null) { L.RemoveAt(L.Count - 1); modCount++; } return e; }
        int Lower(object? k) { int i = Find(k); return (i >= 0 ? i : ~i) - 1; }
        int Floor(object? k) { int i = Find(k); return i >= 0 ? i : ~i - 1; }
        int Ceil(object? k) { int i = Find(k); return i >= 0 ? i : ~i; }
        int Higher(object? k) { int i = Find(k); return i >= 0 ? i + 1 : ~i; }
        Ent? At(int i) => i >= 0 && i < L.Count ? L[i] : null;
        public Map.Entry? lowerEntry(object? k) => Snap(At(Lower(k)));
        public Map.Entry? floorEntry(object? k) => Snap(At(Floor(k)));
        public Map.Entry? ceilingEntry(object? k) => Snap(At(Ceil(k)));
        public Map.Entry? higherEntry(object? k) => Snap(At(Higher(k)));
        public object? lowerKey(object? k) => At(Lower(k))?.K;
        public object? floorKey(object? k) => At(Floor(k))?.K;
        public object? ceilingKey(object? k) => At(Ceil(k))?.K;
        public object? higherKey(object? k) => At(Higher(k))?.K;
        TreeMap Copy(IEnumerable<Ent> es) { var t = new TreeMap(_cmp); foreach (var e in es) t.L.Add(new Ent(e.K, e.V)); return t; }
        /// NOTE: sub-map views are snapshots (Java's are live views)
        public SortedMap headMap(object? to) => headMap(to, false);
        public NavigableMap headMap(object? to, bool incl) => Copy(L.Where(e => C(e.K, to) is var c && (c < 0 || (incl && c == 0))));
        public SortedMap tailMap(object? from) => tailMap(from, true);
        public NavigableMap tailMap(object? from, bool incl) => Copy(L.Where(e => C(e.K, from) is var c && (c > 0 || (incl && c == 0))));
        public SortedMap subMap(object? from, object? to) => Copy(L.Where(e => C(e.K, from) >= 0 && C(e.K, to) < 0));
        public NavigableMap descendingMap() { var t = new TreeMap(Collections.reverseOrder(_cmp)); foreach (var e in Enumerable.Reverse(L)) t.L.Add(new Ent(e.K, e.V)); return t; }
        public NavigableSet navigableKeySet() => new TreeSet(this, true);
        public NavigableSet descendingKeySet() => new TreeSet((TreeMap)descendingMap(), true);
        public override Set keySet() => new TreeSet(this, true);
        public override Set entrySet() => new EntryView(this);
        public override Collection values() => new ValView(this);
        public virtual object clone() => Copy(L);
        public override void forEach(BiConsumer action) { Rt.Nn(action); int mc = modCount; foreach (var e in L) { action.accept(e.K, e.V); if (mc != modCount) throw new ConcurrentModificationException(); } }
        internal Iterator Iter(int kind, bool desc = false) => new It(this, kind, desc);
        sealed class EntryView(TreeMap m) : AbstractSet
        {
            public override int size() => m.L.Count;
            public override Iterator iterator() => m.Iter(2);
            public override void clear() => m.clear();
        }
        sealed class ValView(TreeMap m) : AbstractCollection
        {
            public override int size() => m.L.Count;
            public override Iterator iterator() => m.Iter(1);
            public override void clear() => m.clear();
        }
        sealed class It(TreeMap m, int kind, bool desc) : Iterator
        {
            int _i = desc ? m.L.Count - 1 : 0, _last = -1, _exp = m.modCount;
            public bool hasNext() => desc ? _i >= 0 : _i < m.L.Count;
            public object? next()
            {
                if (_exp != m.modCount) throw new ConcurrentModificationException();
                if (!hasNext()) throw new NoSuchElementException();
                _last = _i; var e = m.L[_i]; _i += desc ? -1 : 1;
                return kind == 0 ? e.K : kind == 1 ? e.V : e;
            }
            public void remove()
            {
                if (_last < 0) throw new java.lang.IllegalStateException();
                if (_exp != m.modCount) throw new ConcurrentModificationException();
                m.L.RemoveAt(_last); m.modCount++; _exp = m.modCount; if (!desc) _i = _last; _last = -1;
            }
            public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
        }
    }
    public class AbstractMap_SimpleImmutableEntry(object? k, object? v) : Map.Entry
    {
        public virtual object? getKey() => k; public virtual object? getValue() => v;
        public virtual object? setValue(object? x) => throw new java.lang.UnsupportedOperationException();
        public override bool Equals(object? o) => o is Map.Entry e && Rt.Eq(k, e.getKey()) && Rt.Eq(v, e.getValue());
        public override int GetHashCode() => Rt.Hash(k) ^ Rt.Hash(v);
        public override string ToString() => Rt.Str(k) + "=" + Rt.Str(v);
    }

    public class TreeSet : AbstractSet, NavigableSet, java.lang.Cloneable, java.io.Serializable
    {
        readonly TreeMap m;
        static readonly object PRESENT = new();
        internal TreeSet(TreeMap map, bool view) { m = map; }
        public TreeSet() { m = new TreeMap(); }
        public TreeSet(Comparator? c) { m = new TreeMap(c); }
        public TreeSet(Collection c) { m = c is SortedSet ss ? new TreeMap(ss.comparator()) : new TreeMap(); addAll(c); }
        public override Iterator iterator() => m.Iter(0);
        public Iterator descendingIterator() => m.Iter(0, true);
        public override int size() => m.size();
        public override bool contains(object? o) => m.containsKey(o);
        public override bool add(object? e) => m.put(e, PRESENT) == null;
        public override bool remove(object? o) => m.remove(o) == PRESENT;
        public override void clear() => m.clear();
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
        public NavigableSet descendingSet() => new TreeSet((TreeMap)m.descendingMap(), true);
        public SortedSet headSet(object? to) => new TreeSet((TreeMap)m.headMap(to, false), true);
        public NavigableSet headSet(object? to, bool incl) => new TreeSet((TreeMap)m.headMap(to, incl), true);
        public SortedSet tailSet(object? from) => new TreeSet((TreeMap)m.tailMap(from, true), true);
        public NavigableSet tailSet(object? from, bool incl) => new TreeSet((TreeMap)m.tailMap(from, incl), true);
        public SortedSet subSet(object? from, object? to) => new TreeSet((TreeMap)m.subMap(from, to), true);
        public virtual object clone() => new TreeSet((TreeMap)m.clone(), true);
    }

    // ================================================================== EnumMap / EnumSet

    /// JDK: java.util.EnumMap: array indexed by ordinal; iteration in ordinal order; null keys rejected
    public class EnumMap : AbstractMap, java.lang.Cloneable, java.io.Serializable
    {
        readonly Type _keyType; readonly java.lang.Enum[] _universe; object?[] _vals; int _size;
        static readonly object NULL = new();
        public EnumMap(Type keyType) { _keyType = keyType; _universe = java.lang.Enum.ConstantsOf(keyType); _vals = new object?[_universe.Length]; }
        public EnumMap(EnumMap m) { _keyType = m._keyType; _universe = m._universe; _vals = (object?[])m._vals.Clone(); _size = m._size; }
        public EnumMap(Map m)
        {
            if (m is EnumMap em) { _keyType = em._keyType; _universe = em._universe; _vals = (object?[])em._vals.Clone(); _size = em._size; return; }
            if (m.isEmpty()) throw new java.lang.IllegalArgumentException("Specified map is empty");
            var first = (java.lang.Enum)((Map.Entry)m.entrySet().iterator().next()!).getKey()!;
            _keyType = first.getDeclaringClass(); _universe = java.lang.Enum.ConstantsOf(_keyType); _vals = new object?[_universe.Length]; putAll(m);
        }
        int Idx(object? k, bool throwBad)
        {
            if (k is java.lang.Enum e && e.getDeclaringClass() == _keyType) return e.ordinal();
            if (k is null && throwBad) throw new java.lang.NullPointerException();
            if (throwBad) throw new java.lang.ClassCastException(Rt.JClass.getName(k!.GetType()) + " != " + Rt.JClass.getName(_keyType));
            return -1;
        }
        public override int size() => _size;
        public override bool containsKey(object? k) { int i = Idx(k, false); return i >= 0 && _vals[i] != null; }
        public override bool containsValue(object? v) { var x = v ?? NULL; foreach (var o in _vals) if (o != null && Rt.Eq(x, o)) return true; return false; }
        public override object? get(object? k) { int i = Idx(k, false); return i < 0 ? null : Un(_vals[i]); }
        static object? Un(object? v) => ReferenceEquals(v, NULL) ? null : v;
        public object? put(java.lang.Enum k, object? v) => put((object)k, v);
        public override object? put(object? k, object? v)
        {
            int i = Idx(k, true); var old = _vals[i]; _vals[i] = v ?? NULL;
            if (old == null) _size++;
            return Un(old);
        }
        public override object? remove(object? k) { int i = Idx(k, false); if (i < 0) return null; var old = _vals[i]; _vals[i] = null; if (old != null) _size--; return Un(old); }
        public override void clear() { Array.Clear(_vals); _size = 0; }
        public override Set entrySet() => new Es(this, 2);
        public override Set keySet() => new Es(this, 0);
        public override Collection values() => new Es(this, 1);
        public virtual object clone() => new EnumMap(this);
        sealed class Es(EnumMap m, int kind) : AbstractSet
        {
            public override int size() => m._size;
            public override bool contains(object? o) => kind == 0 ? m.containsKey(o) : kind == 1 ? m.containsValue(o) : base.contains(o);
            public override Iterator iterator() => new It(m, kind);
            public override void clear() => m.clear();
        }
        sealed class It(EnumMap m, int kind) : Iterator
        {
            int _i, _last = -1;
            public bool hasNext() { while (_i < m._vals.Length && m._vals[_i] == null) _i++; return _i < m._vals.Length; }
            public object? next()
            {
                if (!hasNext()) throw new NoSuchElementException();
                _last = _i++;
                var k = m._universe[_last];
                return kind == 0 ? k : kind == 1 ? Un(m._vals[_last]) : new Entry(m, _last);
            }
            public void remove() { if (_last < 0) throw new java.lang.IllegalStateException(); if (m._vals[_last] != null) { m._vals[_last] = null; m._size--; } _last = -1; }
            public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
        }
        sealed class Entry(EnumMap m, int i) : Map.Entry
        {
            public object? getKey() => m._universe[i];
            public object? getValue() => Un(m._vals[i]);
            public object? setValue(object? v) { var o = Un(m._vals[i]); m._vals[i] = v ?? NULL; return o; }
            public override string ToString() => Rt.Str(getKey()) + "=" + Rt.Str(getValue());
            public override int GetHashCode() => Rt.Hash(getKey()) ^ Rt.Hash(getValue());
            public override bool Equals(object? o) => o is Map.Entry e && ReferenceEquals(getKey(), e.getKey()) && Rt.Eq(getValue(), e.getValue());
        }
    }

    /// JDK: java.util.EnumSet (RegularEnumSet/JumboEnumSet): bit set over ordinals, ordinal iteration order
    public class EnumSet : AbstractSet, java.lang.Cloneable, java.io.Serializable
    {
        readonly Type _type; readonly java.lang.Enum[] _universe; readonly System.Collections.BitArray _bits; int _size;
        EnumSet(Type t) { _type = t; _universe = java.lang.Enum.ConstantsOf(t); _bits = new(_universe.Length); }
        public static EnumSet noneOf(Type t) => new(t);
        public static EnumSet allOf(Type t) { var s = new EnumSet(t); for (int i = 0; i < s._universe.Length; i++) s.Set(i); return s; }
        public static EnumSet copyOf(Collection c)
        {
            if (c is EnumSet es) return (EnumSet)es.clone();
            if (c.isEmpty()) throw new java.lang.IllegalArgumentException("Collection is empty");
            var it = c.iterator(); var first = (java.lang.Enum)it.next()!; var s = of(first);
            while (it.hasNext()) s.add(it.next());
            return s;
        }
        public static EnumSet complementOf(EnumSet o) { var s = new EnumSet(o._type); for (int i = 0; i < s._universe.Length; i++) if (!o._bits[i]) s.Set(i); return s; }
        public static EnumSet of(java.lang.Enum e) { var s = new EnumSet(e.getDeclaringClass()); s.add(e); return s; }
        public static EnumSet of(java.lang.Enum a, java.lang.Enum b) { var s = of(a); s.add(b); return s; }
        public static EnumSet of(java.lang.Enum a, java.lang.Enum b, java.lang.Enum c) { var s = of(a, b); s.add(c); return s; }
        public static EnumSet of(java.lang.Enum a, java.lang.Enum b, java.lang.Enum c, java.lang.Enum d) { var s = of(a, b, c); s.add(d); return s; }
        public static EnumSet of(java.lang.Enum a, java.lang.Enum b, java.lang.Enum c, java.lang.Enum d, java.lang.Enum e) { var s = of(a, b, c, d); s.add(e); return s; }
        public static EnumSet of(java.lang.Enum first, java.lang.Enum[] rest) { var s = of(first); foreach (var e in rest) s.add(e); return s; }
        public static EnumSet range(java.lang.Enum from, java.lang.Enum to)
        {
            if (from.compareTo(to) > 0) throw new java.lang.IllegalArgumentException(from + " > " + to);
            var s = new EnumSet(from.getDeclaringClass()); for (int i = from.ordinal(); i <= to.ordinal(); i++) s.Set(i); return s;
        }
        void Set(int i) { if (!_bits[i]) { _bits[i] = true; _size++; } }
        int Idx(object? o) => o is java.lang.Enum e && e.getDeclaringClass() == _type ? e.ordinal() : -1;
        public override int size() => _size;
        public override bool contains(object? o) { int i = Idx(o); return i >= 0 && _bits[i]; }
        public override bool add(object? o)
        {
            Rt.Nn(o); int i = Idx(o);
            if (i < 0) throw new java.lang.ClassCastException(Rt.JClass.getName(o!.GetType()) + " != " + Rt.JClass.getName(_type));
            if (_bits[i]) return false; _bits[i] = true; _size++; return true;
        }
        public override bool remove(object? o) { int i = Idx(o); if (i < 0 || !_bits[i]) return false; _bits[i] = false; _size--; return true; }
        public override void clear() { _bits.SetAll(false); _size = 0; }
        public override Iterator iterator() => new It(this);
        public virtual object clone() { var s = new EnumSet(_type); for (int i = 0; i < _universe.Length; i++) if (_bits[i]) s.Set(i); return s; }
        sealed class It(EnumSet s) : Iterator
        {
            int _i, _last = -1;
            public bool hasNext() { while (_i < s._universe.Length && !s._bits[_i]) _i++; return _i < s._universe.Length; }
            public object? next() { if (!hasNext()) throw new NoSuchElementException(); _last = _i++; return s._universe[_last]; }
            public void remove() { if (_last < 0) throw new java.lang.IllegalStateException(); if (s._bits[_last]) { s._bits[_last] = false; s._size--; } _last = -1; }
            public void forEachRemaining(Consumer a) { while (hasNext()) a.accept(next()); }
        }
    }
}

namespace J2Net
{
    public static partial class Rt
    {
        /// translated classes declared "implements Comparable<Self>" (class Signature); HashMap.comparableClassFor needs it
        public static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, bool> SelfComparable = new();
        /// emitted on translated classes declared "implements Comparable<Self>" (also read when the dll is used without the translator)
        [AttributeUsage(AttributeTargets.Class, Inherited = false)]
        public sealed class JavaSelfComparableAttribute : Attribute { }
        internal static bool IsSelfComparable(Type t) => SelfComparable.GetOrAdd(t, x => x.IsDefined(typeof(JavaSelfComparableAttribute), false));
    }
}
