// Short-lived records: "var p = new Point(a, b); ... p.x() ... p.y()". When a new object of a small class of this build is only
// ever read through its fields or plain accessors, and never handed to anyone, its fields live in local variables and no object is
// made. (The JVM's compiler does this at run time; the .NET one does not do it inside loops.)
using System.Reflection;
using System.Reflection.Emit;

namespace J2Net;

public sealed partial class Translator
{
    /// a class whose constructor only stores its parameters in fields; field index per constructor parameter
    sealed class PlainCtor { public List<(string Name, string Desc)> Fields = new(); public List<int> ParamField = new(); }
    readonly Dictionary<string, PlainCtor?> _plainCtors = new();

    PlainCtor? PlainConstructor(string cls, string desc)
    {
        var key = cls + desc; if (_plainCtors.TryGetValue(key, out var r)) return r;
        return _plainCtors[key] = Look();
        PlainCtor? Look()
        {
            if (!_t.TryGetValue(cls, out var ti) || ti.Cf.IsInterface || ti.Cf.SuperName is not ("java/lang/Object" or "java/lang/Record")) return null;
            var cf = ti.Cf; if (cf.Methods.Any(m => m.Name is "<clinit>" or "finalize")) return null;
            if (cf.Methods.FirstOrDefault(m => m.Name == "<init>" && m.Desc == desc)?.Code is not { Exceptions.Count: 0 } ca) return null;
            var p = new PlainCtor(); foreach (var f in cf.Fields) if (!f.IsStatic) p.Fields.Add((f.Name, f.Desc));
            if (p.Fields.Count is 0 or > 8 || cf.Fields.Any(f => !f.IsStatic && (f.Access & 0x0040) != 0)) return null;   // volatile
            var kinds = ParamKinds(desc); var slots = new Dictionary<int, int>(); int s = 1;
            for (int i = 0; i < kinds.Count; i++) { slots[s] = i; s += kinds[i] is 'J' or 'D' ? 2 : 1; p.ParamField.Add(-1); }
            var c = ca.Code; int pc = 0; int U2(int x) => (c[x] << 8) | c[x + 1];
            if (c.Length < 5 || c[0] != 42 || c[1] != 183 || cf.MemberRef(U2(2)) is not { Name: "<init>", Desc: "()V" } sup || sup.Owner != cf.SuperName) return null;
            pc = 4;
            while (pc < c.Length)
            {
                if (c[pc] == 177) return pc == c.Length - 1 ? p : null;
                if (c[pc++] != 42 || pc >= c.Length) return null;
                int slot, op = c[pc];
                if (op is >= 26 and <= 45) { slot = (op - 26) % 4; pc++; } else if (op is >= 21 and <= 25) { slot = c[pc + 1]; pc += 2; } else return null;
                if (pc + 2 >= c.Length || c[pc] != 181 || !slots.TryGetValue(slot, out var param)) return null;
                var (o, n, d, _) = cf.MemberRef(U2(pc + 1)); int fi = p.Fields.FindIndex(f => f.Name == n && f.Desc == d);
                if (o != cls || fi < 0 || p.ParamField[param] >= 0) return null;
                p.ParamField[param] = fi; pc += 3;
            }
            return null;
        }
    }

    /// field that a method of the class returns unchanged ("return this.x;"), else null
    string? Accessor(string cls, string name, string desc)
    {
        if (!desc.StartsWith("()") || !_t.TryGetValue(cls, out var ti)) return null;
        var m = ti.Cf.Methods.FirstOrDefault(x => x.Name == name && x.Desc == desc);
        if (m?.Code is not { Exceptions.Count: 0 } ca || m.IsStatic || (m.Access & 0x0020) != 0) return null;
        // the object is exactly of this class, so the method cannot be overridden
        var c = ca.Code; if (c.Length != 5 || c[0] != 42 || c[1] != 180 || c[4] is < 172 or > 176) return null;
        var (o, n, d, _) = ti.Cf.MemberRef((c[2] << 8) | c[3]);
        return o == cls && d == desc[2..] ? n : null;
    }

    sealed partial class Body
    {
        sealed class Scalar { public string Cls = ""; public PlainCtor Ctor = null!; public LocalBuilder[]? Locals; }
        Dictionary<int, Scalar>? _scalarInit;              // pc of invokespecial <init>
        Dictionary<int, (Scalar S, string Field)>? _scalarRead;   // pc of aload

        void FindScalars(List<int> starts)
        {
            if (!starts.Any(pc => C[pc] == 187)) return;
            var next = new Dictionary<int, int>(); for (int i = 0; i + 1 < starts.Count; i++) next[starts[i]] = starts[i + 1];
            var handlers = M.Code!.Exceptions;
            // match every "new X; dup" with its constructor call
            var open = new Stack<(int Pc, string Cls)>();
            foreach (var pc in starts)
            {
                if (C[pc] == 187) { open.Push((pc, Cf.ClassName(U2(pc + 1)))); continue; }
                if (C[pc] != 183) continue;
                var (o, n, d, _) = Cf.MemberRef(U2(pc + 1));
                if (n != "<init>" || open.Count == 0 || open.Peek().Cls != o) continue;
                var (npc, _) = open.Pop();
                if (T.PlainConstructor(o, d) is not { } ctor || C[npc + 3] != 89 || _labels.ContainsKey(npc + 3)) continue;
                int st = pc + 3; if (!next.ContainsKey(st) || _labels.ContainsKey(st)) continue;
                int slot = StoreSlot(st); if (slot < 0) continue;
                // no jump between new and the constructor call (conditional arguments): keeps the pairing trivial
                bool plain = true; for (int p = npc; p < pc; p = next[p]) if (p > npc && _labels.ContainsKey(p) || C[p] is >= 153 and <= 171 or >= 198 and <= 200) plain = false;
                if (!plain) continue;
                var reads = Reads(st, slot, o, next, handlers); if (reads is null) continue;
                var s = new Scalar { Cls = o, Ctor = ctor };
                (_scalarInit ??= new())[pc] = s; _scalarRead ??= new();
                foreach (var (rp, f) in reads) _scalarRead[rp] = (s, f);
                T.Feat("object kept in locals");
            }
        }
        int StoreSlot(int pc) => C[pc] == 58 ? U1(pc + 1) : C[pc] is >= 75 and <= 78 ? C[pc] - 75 : C[pc] == 196 && C[pc + 1] == 58 ? U2(pc + 2) : -1;
        int LoadSlot(int pc) => C[pc] == 25 ? U1(pc + 1) : C[pc] is >= 42 and <= 45 ? C[pc] - 42 : C[pc] == 196 && C[pc + 1] == 25 ? U2(pc + 2) : -1;
        /// the slots an instruction writes (any kind)
        bool Writes(int pc, int slot)
        {
            int op = C[pc]; int s = -1; bool wide = false;
            if (op is >= 54 and <= 58) { s = U1(pc + 1); wide = op is 55 or 57; }
            else if (op is >= 59 and <= 78) { s = (op - 59) % 4; wide = (op - 59) / 4 is 1 or 3; }
            else if (op == 132) s = U1(pc + 1);
            else if (op == 196) { int w = C[pc + 1]; if (w is >= 54 and <= 58 or 132) { s = U2(pc + 2); wide = w is 55 or 57; } }
            return s == slot || wide && s + 1 == slot;
        }

        /// all loads the store at pc can reach, if each reads a field and none can see another value of the slot; else null
        List<(int, string)>? Reads(int store, int slot, string cls, Dictionary<int, int> next, List<ExceptionEntry> handlers)
        {
            const int Mine = 1, Other = 2;
            var state = new Dictionary<int, int>(); var work = new Stack<int>();
            void Flow(int pc, int s) { int old = state.GetValueOrDefault(pc); if ((old | s) == old) return; state[pc] = old | s; work.Push(pc); }
            Flow(0, Other);
            while (work.Count > 0)
            {
                int pc = work.Pop(), s = state[pc], after = pc == store ? Mine : Writes(pc, slot) ? Other : s;
                foreach (var h in handlers) if (h.StartPc <= pc && pc < h.EndPc) Flow(h.HandlerPc, s | after);
                foreach (var t in Successors(pc)) { if (t >= C.Length) return null; Flow(t, after); }
            }
            var reads = new List<(int, string)>();
            foreach (var (pc, s) in state)
            {
                if ((s & Mine) == 0 || LoadSlot(pc) != slot) continue;
                if (s != Mine || !next.TryGetValue(pc, out var use) || _labels.ContainsKey(use)) return null;
                string? f = null;
                if (C[use] == 180) { var (o, n, _, _) = Cf.MemberRef(U2(use + 1)); if (o == cls) f = n; }
                else if (C[use] == 182) { var (o, n, d, _) = Cf.MemberRef(U2(use + 1)); if (o == cls) f = T.Accessor(cls, n, d); }
                if (f is null) return null;
                reads.Add((pc, f));
            }
            return reads;
        }

        /// emits an instruction that belongs to such an object; true if handled (next instruction included: _pairPc)
        int _pairPc = -1;
        bool ScalarOp(int pc)
        {
            if (pc == _pairPc) { _pairPc = -1; return true; }
            if (_scalarRead is null) return false;
            if (_scalarRead.TryGetValue(pc, out var r))
            {
                int i = r.S.Ctor.Fields.FindIndex(f => f.Name == r.Field);
                Il.Emit(OpCodes.Ldloc, Locals(r.S)[i]); Push(KindOfDesc(r.S.Ctor.Fields[i].Desc)); _pairPc = pc + Len(pc); return true;
            }
            if (!_scalarInit!.TryGetValue(pc, out var s)) return false;
            var ls = Locals(s); var pf = s.Ctor.ParamField;
            for (int k = pf.Count - 1; k >= 0; k--)
            {
                Pop(); if (pf[k] < 0) { Il.Emit(OpCodes.Pop); continue; }
                switch (s.Ctor.Fields[pf[k]].Desc) { case "B": Il.Emit(OpCodes.Conv_I1); break; case "S": Il.Emit(OpCodes.Conv_I2); break; case "C": Il.Emit(OpCodes.Conv_U2); break; }
                Il.Emit(OpCodes.Stloc, ls[pf[k]]);
            }
            for (int i = 0; i < ls.Length; i++)
                if (!pf.Contains(i))
                {
                    var t = ls[i].LocalType;
                    if (t == typeof(long)) Il.Emit(OpCodes.Ldc_I8, 0L); else if (t == typeof(float)) Il.Emit(OpCodes.Ldc_R4, 0f); else if (t == typeof(double)) Il.Emit(OpCodes.Ldc_R8, 0d); else if (t.IsValueType) Il.Emit(OpCodes.Ldc_I4_0); else Il.Emit(OpCodes.Ldnull);
                    Il.Emit(OpCodes.Stloc, ls[i]);
                }
            Pop(); Pop(); _pairPc = pc + 3;   // both copies of the reference; the store that follows has nothing to do
            return true;
        }
        LocalBuilder[] Locals(Scalar s) => s.Locals ??= s.Ctor.Fields.Select(f => Il.DeclareLocal(KType(KindOfDesc(f.Desc)))).ToArray();
    }
}
