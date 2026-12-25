// Which methods can be on the stack twice? Only those need a stack probe (Java's StackOverflowError is catchable, a .NET stack
// overflow ends the process). The answer errs on the safe side: a virtual call may reach every method of that name and descriptor,
// and a call that leaves this build (C# core, other libraries) may call back anything.
namespace J2Net;

public sealed partial class Translator
{
    HashSet<(ClassFile, MemberInfo)>? _cyclic;

    static readonly HashSet<string> NoCallback = new() { "java/lang/Math", "java/lang/StrictMath", "java/lang/Integer", "java/lang/Long", "java/lang/Double", "java/lang/Float",
        "java/lang/Short", "java/lang/Byte", "java/lang/Character", "java/lang/Boolean" };
    static bool Harmless(string owner, string name, string desc) => NoCallback.Contains(owner)
        || owner == "java/util/Objects" && name == "requireNonNull" && !desc.Contains("Supplier")
        || owner == "java/lang/System" && name is "arraycopy" or "nanoTime" or "currentTimeMillis" or "identityHashCode"
        || owner == "java/lang/Object" && name is "<init>" or "getClass" || owner is "java/lang/Record" or "java/lang/Enum" && name == "<init>"
        || owner is "java/lang/String" or "java/lang/StringBuilder" && !desc.Contains("Ljava/lang/Object;") && !desc.Contains("Ljava/lang/CharSequence;") && !desc.Contains("Ljava/lang/Iterable;")
        || name == "<init>" && owner.StartsWith("java/lang/") && (owner.EndsWith("Exception") || owner.EndsWith("Error"));

    bool MayRecurse(ClassFile cf, MemberInfo m)
    {
        if (_cyclic is null) FindCycles();
        return _cyclic!.Contains((cf, m));
    }

    void FindCycles()
    {
        var nodes = new List<(ClassFile C, MemberInfo M)>(); var bySig = new Dictionary<string, List<int>>(); var exact = new Dictionary<string, int>();
        foreach (var ti in _t.Values)
            foreach (var m in ti.Cf.Methods)
            {
                if (m.Code is null) continue;
                var sig = m.Name + m.Desc; (bySig.TryGetValue(sig, out var l) ? l : bySig[sig] = new()).Add(nodes.Count);
                exact[ti.Cf.Name + "." + sig] = nodes.Count; nodes.Add((ti.Cf, m));
            }
        // one extra node per signature (stands for every method that has it) and one for the code outside this build
        int host = nodes.Count, n = host + 1; var sigNode = new Dictionary<string, int>();
        foreach (var k in bySig.Keys) sigNode[k] = n++;
        var edges = new List<int>[n];
        foreach (var (k, l) in bySig) edges[sigNode[k]] = l;
        for (int i = 0; i < host; i++) edges[i] = new Body(this, _t[nodes[i].C.Name], nodes[i].M, null!).Callees(exact, sigNode, host);
        edges[host] = Enumerable.Range(0, host).ToList();
        // strongly connected components (Tarjan, with an explicit stack)
        var idx = new int[n]; var low = new int[n]; var on = new bool[n]; var st = new Stack<int>(); int next = 1; _cyclic = new();
        var work = new Stack<(int V, int E)>();
        for (int s = 0; s < n; s++)
        {
            if (idx[s] != 0) continue;
            work.Push((s, 0));
            while (work.Count > 0)
            {
                var (v, e) = work.Pop();
                if (e == 0) { idx[v] = low[v] = next++; st.Push(v); on[v] = true; }
                else low[v] = Math.Min(low[v], low[edges[v][e - 1]]);
                bool down = false;
                for (; e < edges[v].Count; e++)
                {
                    int w = edges[v][e];
                    if (idx[w] == 0) { work.Push((v, e + 1)); work.Push((w, 0)); down = true; break; }
                    if (on[w]) low[v] = Math.Min(low[v], idx[w]);
                }
                if (down || low[v] != idx[v]) continue;
                var comp = new List<int>(); int x; do { x = st.Pop(); on[x] = false; comp.Add(x); } while (x != v);
                if (comp.Count > 1 || edges[v].Contains(v)) foreach (var c in comp) if (c < host) _cyclic.Add(nodes[c]);
            }
        }
    }

    sealed partial class Body
    {
        /// call graph edges of this method (node numbers; host = code outside this build)
        public List<int> Callees(Dictionary<string, int> exact, Dictionary<string, int> sigNode, int host)
        {
            var r = new HashSet<int>();
            for (int pc = 0; pc < C.Length; pc += Len(pc))
            {
                int op = C[pc];
                if (op == 186)
                {
                    // creating a lambda calls nothing; string concatenation, record methods and other bootstraps call toString, equals, ...
                    var (bo, _, _, _) = Cf.MemberRef(Cf.Cp[Cf.Bootstraps[Cf.Cp[U2(pc + 1)]!.A].MethodRef]!.B);
                    var d = Cf.NameAndType(Cf.Cp[U2(pc + 1)]!.B).Desc;
                    if (bo == "java/lang/invoke/LambdaMetafactory" || bo == "java/lang/runtime/SwitchBootstraps") continue;
                    if (bo == "java/lang/invoke/StringConcatFactory" && !d.Replace("Ljava/lang/String;", "")[..^1].Contains('L') && !d.Contains('[')) continue;
                    r.Add(host); continue;
                }
                if (op is < 182 or > 185) continue;
                var (o, n, desc, _) = Cf.MemberRef(U2(pc + 1));
                if (!T._t.ContainsKey(o)) { if (!Harmless(o, n, desc)) r.Add(host); continue; }
                if (op is 183 or 184)
                {
                    // static binding: the class itself or the nearest superclass; anything else (interfaces, host superclasses) goes by name
                    int f = -1;
                    for (var c = o; c is not null && T._t.TryGetValue(c, out var ti); c = ti.Cf.SuperName) if (exact.TryGetValue(c + "." + n + desc, out f)) break; else f = -1;
                    if (f >= 0) r.Add(f); else { r.Add(host); if (sigNode.TryGetValue(n + desc, out var l1)) r.Add(l1); }
                    continue;
                }
                if (sigNode.TryGetValue(n + desc, out var l)) r.Add(l);
                // an open class or method may be overridden outside this build
                if (op == 185 || !exact.TryGetValue(o + "." + n + desc, out _) || (T._t[o].Cf.Access & 0x0010) == 0 && (T._t[o].Cf.Methods.First(m => m.Name == n && m.Desc == desc).Access & 0x0012) == 0) r.Add(host);
            }
            return r.ToList();
        }
    }
}
