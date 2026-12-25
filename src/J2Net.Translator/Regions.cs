// Exception regions. Java's exception table holds arbitrary pc ranges, IL has nested blocks. Compilers emit ranges that nest
// (after moving a few boundaries over instructions that cannot throw), and those become real IL blocks: try/catch around exactly
// the covered instructions, the handler code outside, reached with 'leave'. Everything else keeps the dispatcher in Body.Emit.
using System.Reflection;
using System.Reflection.Emit;

namespace J2Net;

public sealed partial class Translator
{
    sealed partial class Body
    {
        sealed class Region
        {
            public int Start, End; public readonly List<ExceptionEntry> Entries = new(); public Region? Parent; public int Depth;
            public readonly List<Action> Tail = new();   // code placed inside the region after its last instruction (branch trampolines)
        }
        List<Region>? _regions;
        readonly List<Region> _open = new();
        readonly List<Action> _rootTail = new();
        readonly Dictionary<(int Pc, int Level), Label> _levelLabels = new();
        int _cur = -1;
        bool _retUsed;

        /// can this instruction throw a Java exception? (asynchronous exceptions do not count: the JVM delivers none here either)
        bool Throws(int pc) => C[pc] switch
        {
            18 => LdcThrows(U1(pc + 1)), 19 or 20 => LdcThrows(U2(pc + 1)),
            <= 45 => false, <= 53 => true, <= 78 => false, <= 86 => true,
            108 or 109 or 112 or 113 => true, <= 177 => false, 196 => false, 198 or 199 or 200 => false, _ => true,
        };
        bool LdcThrows(int cp) => Cf.Cp[cp]!.Tag is not (CpTag.Integer or CpTag.Float or CpTag.Long or CpTag.Double or CpTag.String);

        IEnumerable<int> Successors(int pc)
        {
            int op = C[pc];
            if (op is >= 153 and <= 166 or 198 or 199) { yield return pc + S2(pc + 1); yield return pc + Len(pc); }
            else if (op == 167) yield return pc + S2(pc + 1);
            else if (op == 200) yield return pc + S4(pc + 1);
            else if (op is 170 or 171)
            {
                int p = (pc + 4) & ~3; yield return pc + S4(p);
                if (op == 170) { int lo = S4(p + 4), hi = S4(p + 8); for (int i = 0; i <= hi - lo; i++) yield return pc + S4(p + 12 + 4 * i); }
                else { int n = S4(p + 4); for (int i = 0; i < n; i++) yield return pc + S4(p + 12 + 8 * i); }
            }
            else if (op is not (>= 172 and <= 177 or 191)) yield return pc + Len(pc);
        }

        static int Slots(string d, int i = 0) => d[i] == 'V' ? 0 : d[i] is 'J' or 'D' ? 2 : 1;
        static int ArgSlots(string d) { int n = 0; foreach (var k in ParamKinds(d)) n += k is 'J' or 'D' ? 2 : 1; return n; }
        /// change of the operand stack depth (in slots)
        int Delta(int pc)
        {
            int op = C[pc];
            switch (op)
            {
                case 0: case 116: case 117: case 118: case 119: case 132: case 134: case 138: case 139: case 143: case 145: case 146: case 147: case 167: case 169: case 177: case 188: case 189: case 190: case 192: case 193: case 200: case 47: case 49: case 95: return 0;
                case 9: case 10: case 14: case 15: case 20: case 22: case 24: case >= 30 and <= 33: case >= 38 and <= 41: case 92: case 93: case 94: return 2;
                case >= 1 and <= 45: return 1;
                case 46: case 48: case >= 50 and <= 53: return -1;
                case 54: case 56: case 58: case >= 59 and <= 62: case >= 67 and <= 70: case >= 75 and <= 78: return -1;
                case 55: case 57: case >= 63 and <= 66: case >= 71 and <= 74: return -2;
                case 80: case 82: return -4;
                case 79: case 81: case >= 83 and <= 86: return -3;
                case 87: return -1; case 88: return -2;
                case 89: case 90: case 91: return 1;
                case >= 96 and <= 115: return (op & 1) == 0 ? -1 : -2;
                case >= 120 and <= 125: return -1;
                case >= 126 and <= 131: return (op & 1) == 0 ? -1 : -2;
                case 133: case 135: case 140: case 141: return 1;
                case 136: case 137: case 142: case 144: return -1;
                case 148: case 151: case 152: return -3;
                case 149: case 150: return -1;
                case >= 153 and <= 158: case 170: case 171: case 172: case 174: case 176: case 191: case 194: case 195: case 198: case 199: return -1;
                case >= 159 and <= 166: case 173: case 175: return -2;
                case 178: return Slots(Cf.MemberRef(U2(pc + 1)).Desc);
                case 179: return -Slots(Cf.MemberRef(U2(pc + 1)).Desc);
                case 180: return Slots(Cf.MemberRef(U2(pc + 1)).Desc) - 1;
                case 181: return -Slots(Cf.MemberRef(U2(pc + 1)).Desc) - 1;
                case >= 182 and <= 185: { var d = Cf.MemberRef(U2(pc + 1)).Desc; return Slots(d, d.IndexOf(')') + 1) - ArgSlots(d) - (op == 184 ? 0 : 1); }
                case 186: { var d = Cf.NameAndType(Cf.Cp[U2(pc + 1)]!.B).Desc; return Slots(d, d.IndexOf(')') + 1) - ArgSlots(d); }
                case 187: return 1;
                case 196: return C[pc + 1] switch { 21 or 23 or 25 => 1, 22 or 24 => 2, 54 or 56 or 58 => -1, 55 or 57 => -2, _ => 0 };
                case 197: return 1 - U1(pc + 3);
            }
            throw new NotSupportedException("stack effect of " + op);
        }

        /// operand stack depth before every reachable instruction
        Dictionary<int, int> StackDepths(List<int> handlers)
        {
            var d = new Dictionary<int, int> { [0] = 0 }; var work = new Stack<int>(); work.Push(0);
            foreach (var h in handlers) if (d.TryAdd(h, 1)) work.Push(h);
            while (work.Count > 0)
            {
                int pc = work.Pop(), after = d[pc] + Delta(pc);
                foreach (var s in Successors(pc)) if (d.TryAdd(s, after)) work.Push(s);
            }
            return d;
        }

        /// plans nested IL regions for the exception table; false = the dispatcher has to do it
        bool PlanRegions(List<int> starts, List<ExceptionEntry> exs)
        {
            var isStart = new HashSet<int>(starts); var next = new Dictionary<int, int>();
            for (int i = 0; i < starts.Count; i++) next[starts[i]] = i + 1 < starts.Count ? starts[i + 1] : C.Length;
            var depth = StackDepths(exs.Select(e => e.HandlerPc).ToList());
            var regs = new List<Region>();
            for (int k = 0; k < exs.Count; k++)
            {
                var e = exs[k]; int s = e.StartPc, end = e.EndPc;
                if (!isStart.Contains(s) || end != C.Length && !isStart.Contains(end) || !isStart.Contains(e.HandlerPc)) return false;
                bool Hot(int pc) => Throws(pc) && depth.ContainsKey(pc);   // unreachable code cannot throw either
                bool any = false; for (int p = s; p < end; p = next[p]) any |= Hot(p);
                if (!any) continue;   // nothing in the range can throw
                // start as late as possible: the last place with an empty stack before the first instruction that can throw, but
                // not past a jump or a jump target (a loop stays inside its try)
                int best = -1;
                for (; ; s = next[s])
                {
                    if (depth.TryGetValue(s, out var ds) && ds == 0) { best = s; if (_labels.ContainsKey(s) || C[s] is >= 153 and <= 171 or >= 198 and <= 200) break; }
                    if (Hot(s)) break;
                }
                if (best < 0) return false;
                s = best;
                // 'monitorexit' in a javac finally handler protects itself: [handler, monitorexit] -> handler. The monitor is held there.
                if (e.HandlerPc >= s && e.HandlerPc < end || e.HandlerPc >= e.StartPc && e.HandlerPc < e.EndPc)
                {
                    bool onlyExit = true; for (int p = s; p < end; p = next[p]) if (Hot(p) && C[p] != 195) onlyExit = false;
                    if (onlyExit) continue;
                    return false;
                }
                // the last instruction must leave an empty stack: include following instructions that cannot throw (return, store)
                while (true)
                {
                    int last = starts[starts.BinarySearch(end) is var bi && bi >= 0 ? bi - 1 : ~bi - 1];
                    if (!depth.TryGetValue(last, out var dl) || !Successors(last).Contains(end) || dl + Delta(last) == 0) break;
                    if (end >= C.Length || Throws(end)) return false;
                    end = next[end];
                }
                if (regs.Find(x => x.Start == s && x.End == end) is { } same) { same.Entries.Add(e); continue; }
                var r = new Region { Start = s, End = end }; r.Entries.Add(e); regs.Add(r);
            }
            // table order must be inner before outer
            for (int i = 0; i < regs.Count; i++)
                for (int j = i + 1; j < regs.Count; j++)
                {
                    var a = regs[i]; var b = regs[j];
                    if (a.End <= b.Start || b.End <= a.Start) continue;
                    if (b.Start <= a.Start && a.End <= b.End) { a.Parent ??= b; continue; }
                    return false;
                }
            foreach (var r in regs) for (var p = r.Parent; p is not null; p = p.Parent) r.Depth++;
            _regions = regs.OrderBy(r => r.Depth).ToList();
            // every jump must enter a region at its first instruction, and leave or enter with an empty stack
            bool Jump(int src, int tgt, int stackAt)
            {
                var a = Chain(src); var b = Chain(tgt); int k = Common(a, b);
                if (b.Count - b.Count(r => r.Start == tgt) > k) return false;
                return a.Count == k && b.Count == k || stackAt == 0;
            }
            foreach (var pc in starts)
            {
                if (!depth.TryGetValue(pc, out var d)) continue;
                int after = d + Delta(pc);
                foreach (var t in Successors(pc)) { if (t >= C.Length) return false; if (!Jump(pc, t, after)) { _regions = null; return false; } }
            }
            foreach (var r in regs)
                foreach (var e in r.Entries)
                {
                    var b = Chain(e.HandlerPc); int k = Common(Chain(r.Start).Where(x => x.Depth < r.Depth).ToList(), b);
                    if (b.Count > k) { _regions = null; return false; }   // a region that starts at a handler would start with the exception on the stack
                }
            // handlers of ranges that cannot throw are dead code and are left out
            var live = regs.SelectMany(r => r.Entries).Select(e => e.HandlerPc).Distinct().ToList();
            foreach (var h in live) _saved[h] = new List<SK> { new SK('A') };
            _reach = StackDepths(live);
            return true;
        }
        Dictionary<int, int>? _reach;
        List<Region> Chain(int pc) => _regions!.Where(r => r.Start <= pc && pc < r.End).ToList();   // outer to inner
        static int Common(List<Region> a, List<Region> b) { int k = 0; while (k < a.Count && k < b.Count && a[k] == b[k]) k++; return k; }

        /// label of a target as seen from code whose innermost common region has the given depth
        Label LevelLabel(int tgt, int level) => _levelLabels.TryGetValue((tgt, level), out var l) ? l : _levelLabels[(tgt, level)] = Il.DefineLabel();
        Label Target(int tgt, out bool leaves)
        {
            leaves = false;
            if (LoopLabel(tgt, out var ll)) return ll;
            if (_regions is null) return L(tgt);
            return TargetFrom(_open, tgt, out leaves);
        }
        Label TargetFrom(List<Region> src, int tgt, out bool leaves)
        {
            var b = Chain(tgt); int k = Common(src, b);
            leaves = src.Count > k;
            return LevelLabel(tgt, k);
        }
        /// conditional or unconditional branch to a Java pc; leaves regions when the target is outside
        void Br(OpCode op, int tgt)
        {
            var l = Target(tgt, out var leaves);
            if (!leaves) { Il.Emit(op, l); return; }
            if (op == OpCodes.Br) { Il.Emit(OpCodes.Leave, l); return; }
            Il.Emit(op, Trampoline(l));
        }
        Label Trampoline(Label l)
        {
            var t = Il.DefineLabel(); _open[^1].Tail.Add(() => { Il.MarkLabel(t); Il.Emit(OpCodes.Leave, l); });
            return t;
        }
        Label SwitchTarget(int tgt) { var l = Target(tgt, out var leaves); return leaves ? Trampoline(l) : l; }

        void EmitRegions(List<int> starts)
        {
            _exLoc = Il.DeclareLocal(typeof(java.lang.Throwable));
            var rt = M.Name is "<init>" or "<clinit>" ? typeof(void) : T.MapMethodDesc(M.Desc).R;
            if (rt != typeof(void)) _retLoc = Il.DeclareLocal(rt);
            _retLabel = Il.DefineLabel();
            bool reachable = true;
            foreach (var pc in starts)
            {
                while (_open.Count > 0 && _open[^1].End <= pc) Close(reachable);
                if (!reachable) _st = _saved.TryGetValue(pc, out var sv) ? new List<SK>(sv) : new List<SK>();
                Il.MarkLabel(LevelLabel(pc, _open.Count));
                foreach (var r in _regions!.Where(r => r.Start == pc))
                {
                    Il.BeginExceptionBlock(); _open.Add(r);
                    Il.MarkLabel(LevelLabel(pc, _open.Count));
                    Il.Emit(OpCodes.Nop);   // .NET 10's JIT crashed on two nested try/filter blocks that start at the same instruction
                }
                if (_reach!.ContainsKey(pc)) LoopCopy(pc, starts);
                _cur = pc;
                if (_skipPc == pc || !_reach!.ContainsKey(pc)) { reachable = false; continue; }
                reachable = Op(pc);
            }
            while (_open.Count > 0) Close(false);
            foreach (var t in _rootTail) t();
            Il.Emit(OpCodes.Ldnull); Il.Emit(OpCodes.Throw);   // never reached; the end label of a last region needs an instruction
            if (_retUsed)
            {
                Il.MarkLabel(_retLabel);
                if (_retLoc is not null) Il.Emit(OpCodes.Ldloc, _retLoc);
                Il.Emit(OpCodes.Ret);
            }
        }

        void Close(bool reachable)
        {
            var r = _open[^1]; Label? after = null;
            if (reachable) { after = Il.DefineLabel(); Il.Emit(OpCodes.Leave, after.Value); }
            foreach (var t in r.Tail) t();
            _open.RemoveAt(_open.Count - 1);
            // entries of catch types that exist, up to the first one that catches everything
            var es = new List<(Type? T, Label H)>(); bool all = false;
            foreach (var e in r.Entries)
            {
                if (all) break;
                Type? ct = null;
                if (e.CatchType != 0)
                {
                    var ccn = Cf.ClassName(e.CatchType);
                    if (T._t.ContainsKey(ccn) is false && T.RuntimeType(ccn) is null) { T.Problem($"{Cf.Name}.{M}: catch type {ccn} unknown (handler never matches)"); continue; }
                    ct = T.MapClass(ccn); if (ct == typeof(java.lang.Throwable)) ct = null;
                }
                all = ct is null;
                // handler entry: placed in the innermost region that holds both the handler and this region
                var hl = Il.DefineLabel(); int hp = e.HandlerPc; var chain = Chain(hp); int k = Common(_open, chain);
                (k == 0 ? _rootTail : _open[k - 1].Tail).Add(() => { Il.MarkLabel(hl); Il.Emit(OpCodes.Ldloc, _exLoc!); Il.Emit(OpCodes.Br, LevelLabel(hp, k)); });
                es.Add((ct, hl));
            }
            if (!all)
            {
                Il.BeginExceptFilterBlock();
                Il.Emit(OpCodes.Call, typeof(Rt.Exc).GetMethod(nameof(Rt.Exc.Peek))!); Il.Emit(OpCodes.Stloc, _exLoc!);
                // straight-line code: (ex is A) | (ex is B) | ...
                for (int i = 0; i < es.Count; i++) { Il.Emit(OpCodes.Ldloc, _exLoc!); Il.Emit(OpCodes.Isinst, es[i].T!); Il.Emit(OpCodes.Ldnull); Il.Emit(OpCodes.Cgt_Un); if (i > 0) Il.Emit(OpCodes.Or); }
                if (es.Count == 0) Il.Emit(OpCodes.Ldc_I4_0);
                Il.BeginCatchBlock(null!);
            }
            else Il.BeginCatchBlock(typeof(object));
            Il.Emit(OpCodes.Call, typeof(Rt.Exc).GetMethod(nameof(Rt.Exc.J))!); Il.Emit(OpCodes.Stloc, _exLoc!);
            for (int i = 0; i < es.Count; i++)
            {
                if (es[i].T is { } ct && i < es.Count - 1 || es[i].T is not null && all)
                {
                    var no = Il.DefineLabel();
                    Il.Emit(OpCodes.Ldloc, _exLoc!); Il.Emit(OpCodes.Isinst, es[i].T!); Il.Emit(OpCodes.Brfalse, no);
                    Il.Emit(OpCodes.Leave, es[i].H); Il.MarkLabel(no);
                }
                else Il.Emit(OpCodes.Leave, es[i].H);
            }
            if (es.Count == 0) Il.Emit(OpCodes.Rethrow);
            Il.EndExceptionBlock();
            if (after is { } al) Il.MarkLabel(al);
        }
        int _skipPc = -1;
    }
}
