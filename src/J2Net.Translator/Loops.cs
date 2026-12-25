// Array loops. "for (int j = s; j < n; j++) ... a[j] ... c[i][j] ..." tests every index twice: once for Java's exception message,
// once inside .NET. For an innermost counting loop the tests can be made once, before the loop: 0 <= j, n <= length of every array
// that is indexed with j, rows like c[i] exist. If they hold, a copy of the loop without the extra tests runs, and the .NET compiler
// can then drop its own as well. Otherwise the ordinary loop runs and throws exactly where Java does.
using System.Reflection.Emit;

namespace J2Net;

public sealed partial class Translator
{
    sealed partial class Body
    {
        sealed class CountLoop
        {
            public int Head, End, Var;                      // [Head, End); End = pc after the closing goto
            public Action Limit = null!;                    // pushes the limit
            public int LimitArray = -1;                     // "j < a.length": slot of a
            public readonly HashSet<int> Safe = new();      // array accesses that need no index test in the copy
            public readonly HashSet<int> Arrays = new();    // slots of arrays indexed with j
            public readonly Dictionary<(int A, int I), LocalBuilder> Rows = new();   // a[i], both fixed in the loop
            public readonly HashSet<(int A, int I)> SafeRows = new();                // rows indexed with j
            public readonly Dictionary<int, (int A, int I)> RowAt = new();           // pc of "aload a; iload i; aaload"
        }
        Dictionary<int, CountLoop>? _loops;
        CountLoop? _copy; readonly Dictionary<int, Label> _copyLabels = new();
        readonly Dictionary<int, (Label L, int End)> _slowHead = new();
        int _rowEnd = -1;

        int ILoad(int pc) => C[pc] == 21 ? U1(pc + 1) : C[pc] is >= 26 and <= 29 ? C[pc] - 26 : -1;

        void FindLoops(List<int> starts)
        {
            foreach (var pc in starts)
            {
                if (C[pc] != 167 || S2(pc + 1) >= 0) continue;
                int head = pc + S2(pc + 1), end = pc + 3; if (end - head > 160) continue;
                if (TryLoop(starts, head, pc, end) is { } l) { (_loops ??= new())[head] = l; T.Feat("array loop with one test"); }
            }
        }

        CountLoop? TryLoop(List<int> starts, int head, int back, int end)
        {
            int a = starts.BinarySearch(head), b = starts.BinarySearch(back); if (a < 0 || b - a < 5) return null;
            var body = starts.GetRange(a, b - a + 1);
            // head: iload j; limit; if_icmpge exit      tail: iinc j, +c; goto head
            var l = new CountLoop { Head = head, End = end, Var = ILoad(head) }; if (l.Var < 0) return null;
            int inc = body[^2]; if (C[inc] != 132 || U1(inc + 1) != l.Var || S1(inc + 2) is < 1 or > 32) return null;
            int p = 1, lim = body[1], limVar = -1;
            bool intConst = C[lim] is 18 or 19 && Cf.Cp[C[lim] == 18 ? U1(lim + 1) : U2(lim + 1)]!.Tag == CpTag.Integer;
            if (C[lim] is >= 2 and <= 8 or 16 or 17 || intConst)
            {
                int v = intConst ? Cf.Cp[C[lim] == 18 ? U1(lim + 1) : U2(lim + 1)]!.I : C[lim] <= 8 ? C[lim] - 3 : C[lim] == 16 ? S1(lim + 1) : S2(lim + 1);
                l.Limit = () => Il.Emit(OpCodes.Ldc_I4, v);
            }
            else if (ILoad(lim) >= 0) { int lv = limVar = ILoad(lim); l.Limit = () => LoadRaw(lv, 'I'); }
            else if (LoadSlot(lim) >= 0 && C[body[2]] == 190) { p = 2; int la = l.LimitArray = LoadSlot(lim); l.Limit = () => { LoadRaw(la, 'A'); Il.Emit(OpCodes.Ldlen); Il.Emit(OpCodes.Conv_I4); }; }
            else return null;
            int test = body[p + 1]; if (C[test] != 162) return null;
            int exit = test + S2(test + 1); if (exit >= head && exit < end) return null;
            // the loop is entered at its head only, contains no other loop, no handler boundary, nothing that creates code
            foreach (var pc in starts)
            {
                bool inside = pc >= head && pc < end;
                if (inside && C[pc] is 168 or 169 or 170 or 171 or 186 or 187 or 194 or 195 or >= 172 and <= 177) return null;
                foreach (var t in Successors(pc))
                {
                    if (!inside && t > head && t < end) return null;
                    if (inside && t <= pc && !(pc == back && t == head)) return null;
                    if (inside && t == back && pc != inc) return null;
                }
            }
            foreach (var e in M.Code!.Exceptions) if (e.StartPc > head && e.StartPc < end || e.EndPc > head && e.EndPc < end || e.HandlerPc >= head && e.HandlerPc < end) return null;
            bool Fixed(int slot) => slot != l.Var && !body.Any(q => q != inc && Writes(q, slot));
            if (body.Any(q => q != inc && Writes(q, l.Var)) || limVar >= 0 && !Fixed(limVar) || l.LimitArray >= 0 && !Fixed(l.LimitArray)) return null;
            bool rowsFixed = !body.Any(q => C[q] == 83 || C[q] is >= 178 and <= 185);   // nothing that could store another row or publish one

            // symbolic operand stack, one entry per slot: which array and which index does an access use?
            var st = new List<(char K, int A, int I)>(); var none = ('?', 0, 0);
            foreach (var pc in body)
            {
                if (_labels.ContainsKey(pc) && pc != head && st.Count > 0) return null;
                int op = C[pc];
                if (LoadSlot(pc) is >= 0 and var s) { st.Add(Fixed(s) ? ('A', s, 0) : none); continue; }
                if (ILoad(pc) is >= 0 and var i) { st.Add(i == l.Var ? ('J', 0, 0) : Fixed(i) ? ('I', i, 0) : none); continue; }
                if (op is >= 46 and <= 53)
                {
                    if (st.Count < 2) return null;
                    var ix = st[^1]; var ar = st[^2]; st.RemoveRange(st.Count - 2, 2);
                    if (op == 50 && ar.K == 'A' && ix.K == 'I' && rowsFixed)
                    {
                        int q = body.IndexOf(pc);   // directly "aload a; iload i; aaload"
                        if (LoadSlot(body[q - 2]) == ar.A && ILoad(body[q - 1]) == ix.A && !_labels.ContainsKey(body[q - 1]) && !_labels.ContainsKey(pc))
                        { l.RowAt[body[q - 2]] = (ar.A, ix.A); st.Add(('R', ar.A, ix.A)); continue; }
                    }
                    if (ix.K == 'J') Mark(ar, pc);
                    st.Add(none); if (op is 47 or 49) st.Add(none);
                    continue;
                }
                if (op is >= 79 and <= 86)
                {
                    int vs = op is 80 or 82 ? 2 : 1; if (st.Count < vs + 2) return null;
                    var ar = st[^(vs + 2)]; var ix = st[^(vs + 1)]; st.RemoveRange(st.Count - vs - 2, vs + 2);
                    if (ix.K == 'J' && op != 83) Mark(ar, pc);
                    continue;
                }
                if (op == 89) { if (st.Count < 1) return null; st.Add(st[^1]); continue; }
                if (op == 92) { if (st.Count < 2) return null; st.AddRange(st.GetRange(st.Count - 2, 2)); continue; }
                if (op is 90 or 91 or 93 or 94 or 95 or 196 or 197) return null;
                int need = Pops(pc); if (st.Count < need) return null;
                int after = st.Count + Delta(pc); st.RemoveRange(st.Count - need, need); while (st.Count < after) st.Add(none);
            }
            return l.Safe.Count == 0 ? null : l;
            void Mark((char K, int A, int I) ar, int pc)
            {
                if (ar.K == 'A') { l.Arrays.Add(ar.A); l.Safe.Add(pc); } else if (ar.K == 'R') { l.SafeRows.Add((ar.A, ar.I)); l.Safe.Add(pc); }
            }
        }
        /// slots an instruction takes off the stack (for those the symbolic pass does not handle itself)
        int Pops(int pc)
        {
            int op = C[pc];
            return op switch
            {
                >= 96 and <= 115 => op % 2 == 0 ? 2 : 4, 116 or 118 => 1, 117 or 119 => 2, 120 or 122 or 124 => 2, 121 or 123 or 125 => 3, 126 or 128 or 130 => 2, 127 or 129 or 131 => 4,
                133 or 134 or 135 or 139 or 140 or 141 or 145 or 146 or 147 => 1, 136 or 137 or 138 or 142 or 143 or 144 => 2,
                148 or 151 or 152 => 4, 149 or 150 => 2, 180 or 188 or 189 or 190 or 192 or 193 => 1,
                182 or 183 or 185 => ArgSlots(Cf.MemberRef(U2(pc + 1)).Desc) + 1, 184 => ArgSlots(Cf.MemberRef(U2(pc + 1)).Desc),
                _ => Math.Max(0, -Delta(pc)),
            };
        }
        void LoadRaw(int slot, char k) { Load(slot, k); Pop(); }

        /// at the head of such a loop: the tests, then the copy; what follows is the ordinary loop (label _slowHead)
        void LoopCopy(int pc, List<int> starts)
        {
            if (_loops is null || _copy is not null || !_loops.TryGetValue(pc, out var l) || _st.Count > 0) return;
            var slow = Il.DefineLabel(); _slowHead[pc] = (slow, l.End);
            LoadRaw(l.Var, 'I'); Il.Emit(OpCodes.Ldc_I4_0); Il.Emit(OpCodes.Blt, slow);
            if (l.LimitArray >= 0) { LoadRaw(l.LimitArray, 'A'); Il.Emit(OpCodes.Brfalse, slow); }
            foreach (var a in l.Arrays)
            {
                if (a == l.LimitArray) continue;
                LoadRaw(a, 'A'); Il.Emit(OpCodes.Brfalse, slow);
                l.Limit(); LoadRaw(a, 'A'); Il.Emit(OpCodes.Ldlen); Il.Emit(OpCodes.Conv_I4); Il.Emit(OpCodes.Bgt, slow);
            }
            foreach (var r in l.RowAt.Values.Distinct())
            {
                var row = l.Rows[r] = Il.DeclareLocal(typeof(object));
                LoadRaw(r.A, 'A'); Il.Emit(OpCodes.Brfalse, slow);
                LoadRaw(r.I, 'I'); LoadRaw(r.A, 'A'); Il.Emit(OpCodes.Ldlen); Il.Emit(OpCodes.Conv_I4); Il.Emit(OpCodes.Bge_Un, slow);
                LoadRaw(r.A, 'A'); LoadRaw(r.I, 'I'); Il.Emit(OpCodes.Ldelem_Ref); Il.Emit(OpCodes.Stloc, row);
                Il.Emit(OpCodes.Ldloc, row); Il.Emit(OpCodes.Brfalse, slow);
                if (l.SafeRows.Contains(r)) { l.Limit(); Il.Emit(OpCodes.Ldloc, row); Il.Emit(OpCodes.Ldlen); Il.Emit(OpCodes.Conv_I4); Il.Emit(OpCodes.Bgt, slow); }
            }
            _copy = l; _copyLabels.Clear(); bool reachable = true;
            foreach (var p in starts)
            {
                if (p < l.Head || p >= l.End) continue;
                if (!reachable) _st = _saved.TryGetValue(p, out var sv) ? new List<SK>(sv) : new List<SK>();
                Il.MarkLabel(CopyLabel(p)); _cur = p;
                if (p < _rowEnd) continue;
                if (l.RowAt.TryGetValue(p, out var ra)) { Il.Emit(OpCodes.Ldloc, l.Rows[ra]); Push('A'); _rowEnd = p; for (int k = 0; k < 3; k++) _rowEnd += Len(_rowEnd); reachable = true; continue; }
                reachable = Op(p);
            }
            _copy = null; _rowEnd = -1; _st = new List<SK>();
            Il.MarkLabel(slow);
        }
        Label CopyLabel(int pc) => _copyLabels.TryGetValue(pc, out var l) ? l : _copyLabels[pc] = Il.DefineLabel();
        /// the label of a jump inside a copied loop, or of the closing jump of the ordinary one
        bool LoopLabel(int tgt, out Label l)
        {
            if (_copy is { } c && tgt >= c.Head && tgt < c.End) { l = CopyLabel(tgt); return true; }
            if (_copy is null && _slowHead.TryGetValue(tgt, out var s) && _cur >= tgt && _cur < s.End) { l = s.L; return true; }
            l = default; return false;
        }
    }
}
