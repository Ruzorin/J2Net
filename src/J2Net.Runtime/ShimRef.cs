// java.lang.ref on the .NET garbage collector: weak and phantom references use GC handles; a sentinel per referent (kept alive by the
// referent through a ConditionalWeakTable) is finalized after the referent died and puts the references on their queue.
using System.Runtime.CompilerServices;

namespace java.lang.@ref
{
    public abstract class Reference
    {
        object? _strong; WeakReference<object>? _weak; internal ReferenceQueue? Queue; internal volatile bool Enqueued;
        sealed class Sentinel { public readonly System.Collections.Generic.List<WeakReference<Reference>> Refs = new(); ~Sentinel() { foreach (var w in Refs) if (w.TryGetTarget(out var r)) r.enqueue(); } }
        static readonly ConditionalWeakTable<object, Sentinel> Sentinels = new();
        // a reference with a queue must live until it is enqueued if the program holds it; the program's own handle does that
        internal Reference(object? referent, ReferenceQueue? q, bool strong)
        {
            Queue = q;
            if (referent is null) return;
            if (strong) { _strong = referent; return; }
            _weak = new(referent);
            if (q is not null) lock (Sentinels) { var s = Sentinels.GetOrCreateValue(referent); lock (s.Refs) s.Refs.Add(new(this)); }
        }
        protected object? Target => _strong ?? (_weak is not null && _weak.TryGetTarget(out var t) ? t : null);
        public virtual object? get() => Target;
        public bool refersTo(object? o) => ReferenceEquals(Target, o);
        public virtual void clear() { _strong = null; _weak = null; }
        internal void clear0() => clear();
        public bool isEnqueued() => Enqueued;
        public virtual bool enqueue() { clear(); var q = Queue; Queue = null; return q is not null && q.enqueue(this); }
        public static void reachabilityFence(object? o) => GC.KeepAlive(o);
        public virtual object clone() => throw new java.lang.CloneNotSupportedException();
    }
    public class WeakReference : Reference { public WeakReference(object? r) : base(r, null, false) { } public WeakReference(object? r, ReferenceQueue? q) : base(r, q, false) { } }
    /// kept strongly: the JVM clears soft references only under memory pressure
    public class SoftReference : Reference { public SoftReference(object? r) : base(r, null, true) { } public SoftReference(object? r, ReferenceQueue? q) : base(r, q, true) { } }
    public class PhantomReference : Reference { public PhantomReference(object? r, ReferenceQueue? q) : base(r, q, false) { } public override object? get() => null; }

    public class ReferenceQueue
    {
        readonly System.Collections.Generic.Queue<Reference> _q = new();
        internal protected virtual bool enqueue(Reference r) { lock (_q) { if (r.Enqueued) return false; r.Enqueued = true; _q.Enqueue(r); System.Threading.Monitor.PulseAll(_q); return true; } }
        public virtual Reference? poll() { lock (_q) { if (!_q.TryDequeue(out var r)) return null; r.Enqueued = false; return r; } }
        public Reference? remove() => remove(0);
        public Reference? remove(long ms)
        {
            if (ms < 0) throw new java.lang.IllegalArgumentException("Negative timeout value");
            var end = System.Environment.TickCount64 + ms;
            lock (_q)
                while (true)
                {
                    if (poll() is { } r) return r;
                    long left = ms == 0 ? 60_000 : end - System.Environment.TickCount64;
                    if (left <= 0) return null;
                    try { System.Threading.Monitor.Wait(_q, (int)Math.Min(left, int.MaxValue)); } catch (ThreadInterruptedException) { throw new java.lang.InterruptedException(); }
                }
        }
    }
}
