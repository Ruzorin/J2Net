// Bucket building blocks shared by java.util.HashMap / LinkedHashMap and java.util.concurrent.ConcurrentHashMap.
// Clean-room implementation written from SPEC.md (behaviour observed on the JVM); see PROVENANCE.md.
//
// A table slot holds nothing, a Cell (the head of a plain chain linked through Cell.Link), or a Grove (a bucket that
// keeps its cells in a red-black search tree *and* in a doubly linked "sequence", which is the bucket's iteration order).
// The red-black code is the textbook (CLRS) algorithm written once with a side index (0 = left, 1 = right) so that the
// mirror-image cases share one code path.
using System.Runtime.CompilerServices;
using java.util;

namespace J2Net
{
    /// one mapping. Plain chains use Link only; tree buckets also use Back (sequence predecessor), Up/Kids/Red (tree);
    /// LinkedHashMap's whole-map order uses Older/Newer.
    /// The tree fields live in a side object that only cells of a tree bucket have, the order fields in a subclass for
    /// linked maps: a cell of a plain HashMap stays small.
    internal class Cell : Map.Entry
    {
        internal readonly int Code;
        internal readonly object? K;
        internal object? V;
        internal Cell? Link;
        Twig? _twig;
        sealed class Twig { internal Cell? Back, Up, Left, Right; internal bool Red; }
        Twig T => _twig ??= new Twig();
        internal Cell? Back { get => _twig?.Back; set { if (value is not null || _twig is not null) T.Back = value; } }
        internal Cell? Up { get => _twig?.Up; set { if (value is not null || _twig is not null) T.Up = value; } }
        internal bool Red { get => _twig is { Red: true }; set { if (value || _twig is not null) T.Red = value; } }
        internal KidPair Kids => new(this);
        internal readonly struct KidPair(Cell c)
        {
            internal Cell? this[int side] => c._twig is { } t ? side == 0 ? t.Left : t.Right : null;
        }
        internal void SetKid(int side, Cell? k) { if (k is null && _twig is null) return; if (side == 0) T.Left = k; else T.Right = k; }
        internal Cell? Older { get => Unsafe.As<LinkedCell>(this).Prev; set => Unsafe.As<LinkedCell>(this).Prev = value; }
        internal Cell? Newer { get => Unsafe.As<LinkedCell>(this).Next; set => Unsafe.As<LinkedCell>(this).Next = value; }

        internal Cell(int code, object? k, object? v) { Code = code; K = k; V = v; }
        internal Cell CopyBare() => this is LinkedCell ? new LinkedCell(Code, K, V) : new Cell(Code, K, V);

        public object? getKey() => K;
        public object? getValue() => V;
        public object? setValue(object? v) { var was = V; V = v; return was; }
        public override string ToString() => Rt.Str(K) + "=" + Rt.Str(V);
        public override int GetHashCode() => Rt.Hash(K) ^ Rt.Hash(V);
        public override bool Equals(object? o) => ReferenceEquals(o, this) || (o is Map.Entry e && Rt.Eq(K, e.getKey()) && Rt.Eq(V, e.getValue()));

        internal void ClearTree() { if (_twig is { } t) { t.Up = t.Left = t.Right = null; t.Red = false; } }
    }
    /// a cell of a LinkedHashMap
    internal sealed class LinkedCell(int code, object? k, object? v) : Cell(code, k, v) { internal Cell? Prev, Next; }

    /// a tree bucket: Head = first cell of the iteration sequence, Top = tree root
    internal sealed class Grove : Cell
    {
        internal Grove() : base(int.MinValue, null, null) { }
        internal Cell? Head, Top;

        internal int Count() { int n = 0; for (var c = Head; c != null; c = c.Link) n++; return n; }

        /// cells of a sequence (linked through Link, in that order) become a fresh tree; the sequence is kept
        internal static Grove Plant(Cell head)
        {
            var g = new Grove { Head = head };
            Cell? before = null;
            for (var c = head; c != null; c = c.Link) { c.Back = before; before = c; c.ClearTree(); }
            for (var c = head; c != null; c = c.Link) g.Attach(c);
            return g;
        }

        /// sequence edits
        internal void Unlink(Cell c)
        {
            if (c.Back is null) Head = c.Link; else c.Back.Link = c.Link;
            if (c.Link is not null) c.Link.Back = c.Back;
        }
        internal void PutFirst(Cell c) { c.Back = null; c.Link = Head; if (Head is not null) Head.Back = c; Head = c; }
        internal void PutAfter(Cell anchor, Cell c) { c.Back = anchor; c.Link = anchor.Link; if (anchor.Link is not null) anchor.Link.Back = c; anchor.Link = c; }
        internal void TopFirst() { var t = Top!; if (ReferenceEquals(t, Head)) return; Unlink(t); PutFirst(t); }

        // ------------------------------------------------------------ ordering of keys inside a tree

        /// "self-comparable": the key's class directly implements Comparable of itself
        static bool SelfComparable(object? x) => x is string or int or long or double or float or char or short or sbyte or bool
            or java.math.BigInteger or java.math.BigDecimal or java.util.UUID || (x is not null && Rt.IsSelfComparable(x.GetType()));

        /// natural order between keys of the same self-comparable class, else 0 (undecided)
        static int Natural(object? a, object? b) => a is not null && b is not null && a.GetType() == b.GetType() && SelfComparable(a) ? Rt.Cmp(a, b) : 0;

        /// last resort for undecided keys: class names, then identity hashes (smaller-or-equal goes left)
        internal static int Tie(object? a, object? b)
        {
            if (a is not null && b is not null)
            {
                int byName = Rt.JString.compareTo(Rt.JClass.getName(a.GetType()), Rt.JClass.getName(b.GetType()));
                if (byName != 0) return byName;
            }
            return RuntimeHelpers.GetHashCode(a!) <= RuntimeHelpers.GetHashCode(b!) ? -1 : 1;
        }
        static bool SameKey(object? a, object? b) => ReferenceEquals(a, b) || (a is not null && Rt.Eq(a, b));

        /// side (0/1) for a new key relative to an existing cell, when the keys are known to be different
        static int SideOf(int code, object? k, Cell at)
        {
            if (code != at.Code) return code < at.Code ? 0 : 1;
            int d = Natural(k, at.K);
            if (d == 0) d = Tie(k, at.K);
            return d < 0 ? 0 : 1;
        }

        // ------------------------------------------------------------ lookup / insert

        internal Cell? Lookup(int code, object? k) => Search(Top, code, k);

        static Cell? Search(Cell? n, int code, object? k)
        {
            while (n is not null)
            {
                if (code < n.Code) { n = n.Kids[0]; continue; }
                if (code > n.Code) { n = n.Kids[1]; continue; }
                if (SameKey(k, n.K)) return n;
                int d = Natural(k, n.K);
                if (d != 0) { n = n.Kids[d < 0 ? 0 : 1]; continue; }
                // equal hashes, order unknown: either side may hold it
                return Search(n.Kids[1], code, k) ?? Search(n.Kids[0], code, k);
            }
            return null;
        }

        /// insert a cell built from (code, k, v) unless the key is present. Returns the existing cell, or null after
        /// inserting `fresh` (which the caller allocates). frontOfSequence: true = new cell becomes the sequence head
        /// (ConcurrentHashMap); false = it follows its tree parent in the sequence and the root then moves to the front (HashMap).
        internal Cell? Insert(int code, object? k, Func<Cell> fresh, bool frontOfSequence)
        {
            Cell? parent = null; int side = 0; bool lookedAround = false;
            for (var n = Top; n is not null; n = n.Kids[side])
            {
                parent = n;
                if (code != n.Code) { side = code < n.Code ? 0 : 1; continue; }
                if (SameKey(k, n.K)) return n;
                int d = Natural(k, n.K);
                if (d == 0)
                {
                    if (!lookedAround)
                    {
                        lookedAround = true;
                        var hit = Search(n.Kids[0], code, k) ?? Search(n.Kids[1], code, k);
                        if (hit is not null) return hit;
                    }
                    d = Tie(k, n.K);
                }
                side = d < 0 ? 0 : 1;
            }
            var c = fresh();
            c.ClearTree();
            if (frontOfSequence || parent is null) PutFirst(c); else PutAfter(parent, c);
            Hang(parent, side, c);
            if (!frontOfSequence) TopFirst();
            return null;
        }

        /// tree-insert an existing sequence member (keys are distinct); used when planting
        void Attach(Cell c)
        {
            Cell? parent = null; int side = 0;
            for (var n = Top; n is not null; n = n.Kids[side]) { parent = n; side = SideOf(c.Code, c.K, n); }
            Hang(parent, side, c);
        }

        void Hang(Cell? parent, int side, Cell c)
        {
            c.Up = parent;
            if (parent is null) Top = c; else parent.SetKid(side, c);
            c.Red = true;
            RepairAfterInsert(c);
        }

        // ------------------------------------------------------------ removal

        /// true when the tree, with the cell still in it, is too small to stay a tree: the root lacks a child on either
        /// side, or its left child lacks a left child
        internal bool Sparse() { var t = Top; return t is null || t.Kids[1] is null || t.Kids[0] is null || t.Kids[0]!.Kids[0] is null; }

        /// remove a cell from the tree only (the sequence is handled by the caller)
        internal void Detach(Cell z)
        {
            if (z.Kids[0] is not null && z.Kids[1] is not null)
            {
                var s = z.Kids[1]!; while (s.Kids[0] is not null) s = s.Kids[0]!;
                Exchange(z, s);
            }
            var child = z.Kids[0] ?? z.Kids[1];
            if (child is not null)
            {
                Replace(z, child);
                if (!z.Red) RepairAfterRemove(child);
            }
            else
            {
                if (!z.Red) RepairAfterRemove(z);
                Replace(z, null);
            }
            z.ClearTree();
        }

        /// swap the tree positions (and colours) of a and b, where b is in a's right subtree
        void Exchange(Cell a, Cell b)
        {
            (a.Red, b.Red) = (b.Red, a.Red);
            var aUp = a.Up; var aL = a.Kids[0]; var aR = a.Kids[1];
            var bUp = b.Up; var bR = b.Kids[1];          // b has no left child (leftmost)
            // b takes a's place
            b.Up = aUp;
            if (aUp is null) Top = b; else aUp.SetKid(ReferenceEquals(aUp.Kids[0], a) ? 0 : 1, b);
            b.SetKid(0, aL); if (aL is not null) aL.Up = b;
            if (ReferenceEquals(bUp, a)) { b.SetKid(1, a); a.Up = b; }
            else
            {
                b.SetKid(1, aR); if (aR is not null) aR.Up = b;
                a.Up = bUp; bUp!.SetKid(ReferenceEquals(bUp.Kids[0], b) ? 0 : 1, a);
            }
            // a takes b's old children
            a.SetKid(0, null);
            a.SetKid(1, bR); if (bR is not null) bR.Up = a;
        }

        void Replace(Cell old, Cell? by)
        {
            var p = old.Up;
            if (by is not null) by.Up = p;
            if (p is null) Top = by;
            else p.SetKid(ReferenceEquals(p.Kids[0], old) ? 0 : 1, by);
        }

        // ------------------------------------------------------------ red-black repair (CLRS, side-indexed)

        static bool IsRed(Cell? c) => c is not null && c.Red;

        /// rotate n so that its child on side (1 - side) rises and n moves down to that child's `side`
        void Turn(Cell n, int side)
        {
            var up = n.Kids[1 - side]!;
            var inner = up.Kids[side];
            n.SetKid(1 - side, inner); if (inner is not null) inner.Up = n;
            Replace(n, up);
            up.SetKid(side, n); n.Up = up;
        }

        void RepairAfterInsert(Cell x)
        {
            while (IsRed(x.Up) && x.Up!.Up is not null)
            {
                var p = x.Up!; var g = p.Up!;
                int side = ReferenceEquals(g.Kids[0], p) ? 0 : 1;
                var uncle = g.Kids[1 - side];
                if (IsRed(uncle)) { p.Red = false; uncle!.Red = false; g.Red = true; x = g; continue; }
                if (ReferenceEquals(x, p.Kids[1 - side])) { x = p; Turn(x, side); p = x.Up!; }
                p.Red = false; g.Red = true; Turn(g, 1 - side);
            }
            Top!.Red = false;
        }

        void RepairAfterRemove(Cell x)
        {
            while (!ReferenceEquals(x, Top) && !x.Red)
            {
                var p = x.Up!;
                int side = ReferenceEquals(p.Kids[0], x) ? 0 : 1;
                var w = p.Kids[1 - side];
                if (IsRed(w)) { w!.Red = false; p.Red = true; Turn(p, side); w = p.Kids[1 - side]; }
                if (w is null) { x = p; continue; }
                if (!IsRed(w.Kids[0]) && !IsRed(w.Kids[1])) { w.Red = true; x = p; continue; }
                if (!IsRed(w.Kids[1 - side])) { if (w.Kids[side] is not null) w.Kids[side]!.Red = false; w.Red = true; Turn(w, 1 - side); w = p.Kids[1 - side]!; }
                w.Red = p.Red; p.Red = false;
                if (w.Kids[1 - side] is not null) w.Kids[1 - side]!.Red = false;
                Turn(p, side);
                x = Top!;
            }
            x.Red = false;
        }
    }

    internal static class Pow2
    {
        internal const int Max = 1 << 30;
        /// smallest power of two >= n (n <= 1 gives 1), capped at 2^30
        internal static int AtLeast(long n)
        {
            if (n <= 1) return 1;
            if (n >= Max) return Max;
            return (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)n);
        }
    }
}
