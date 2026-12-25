// JDK shim: java.util.concurrent (atomics, CompletableFuture, TimeUnit, exceptions). ConcurrentHashMap: ShimChm.cs.
using J2Net;
using java.util.function;

namespace java.util.concurrent
{
    public class ExecutionException : java.lang.Exception { public ExecutionException(string? m) : base(m) { } public ExecutionException(java.lang.Throwable? c) : base(c) { } public ExecutionException(string? m, java.lang.Throwable? c) : base(m, c) { } }
    public class CancellationException : java.lang.IllegalStateException { public CancellationException() { } public CancellationException(string? m) : base(m) { } }
    public class TimeoutException : java.lang.Exception { public TimeoutException() { } public TimeoutException(string? m) : base(m) { } }
    public class RejectedExecutionException : java.lang.RuntimeException { public RejectedExecutionException() { } public RejectedExecutionException(string? m) : base(m) { } public RejectedExecutionException(string? m, java.lang.Throwable? c) : base(m, c) { } }
    public class CompletionException : java.lang.RuntimeException { public CompletionException(string? m) : base(m) { } public CompletionException(java.lang.Throwable? c) : base(c) { } public CompletionException(string? m, java.lang.Throwable? c) : base(m, c) { } }
}

namespace java.util.concurrent.atomic
{
    public class AtomicInteger : java.io.Serializable
    {
        int _v;
        public AtomicInteger() { } public AtomicInteger(int v) { _v = v; }
        public int get() => Volatile.Read(ref _v);
        public void set(int v) => Interlocked.Exchange(ref _v, v);   // a volatile write of Java: with a full fence
        public void lazySet(int v) => Volatile.Write(ref _v, v);
        public int getPlain() => _v;
        public int getAndSet(int v) => Interlocked.Exchange(ref _v, v);
        public bool compareAndSet(int e, int v) => Interlocked.CompareExchange(ref _v, v, e) == e;
        public bool weakCompareAndSetPlain(int e, int v) => compareAndSet(e, v);
        public int getAndIncrement() => Interlocked.Increment(ref _v) - 1;
        public int getAndDecrement() => Interlocked.Decrement(ref _v) + 1;
        public int getAndAdd(int d) => Interlocked.Add(ref _v, d) - d;
        public int incrementAndGet() => Interlocked.Increment(ref _v);
        public int decrementAndGet() => Interlocked.Decrement(ref _v);
        public int addAndGet(int d) => Interlocked.Add(ref _v, d);
        public int getAndUpdate(IntUnaryOperator f) { int p, n; do { p = get(); n = f.applyAsInt(p); } while (!compareAndSet(p, n)); return p; }
        public int updateAndGet(IntUnaryOperator f) { int p, n; do { p = get(); n = f.applyAsInt(p); } while (!compareAndSet(p, n)); return n; }
        public int getAndAccumulate(int x, IntBinaryOperator f) { int p, n; do { p = get(); n = f.applyAsInt(p, x); } while (!compareAndSet(p, n)); return p; }
        public int accumulateAndGet(int x, IntBinaryOperator f) { int p, n; do { p = get(); n = f.applyAsInt(p, x); } while (!compareAndSet(p, n)); return n; }
        public int intValue() => get(); public long longValue() => get(); public double doubleValue() => get(); public float floatValue() => get();
        public override string ToString() => Rt.Str(get());
    }
    public class AtomicLong : java.io.Serializable
    {
        long _v;
        public AtomicLong() { } public AtomicLong(long v) { _v = v; }
        public long get() => Volatile.Read(ref _v);
        public void set(long v) => Interlocked.Exchange(ref _v, v);
        public void lazySet(long v) => Volatile.Write(ref _v, v);
        public long getAndSet(long v) => Interlocked.Exchange(ref _v, v);
        public bool compareAndSet(long e, long v) => Interlocked.CompareExchange(ref _v, v, e) == e;
        public long getAndIncrement() => Interlocked.Increment(ref _v) - 1;
        public long getAndDecrement() => Interlocked.Decrement(ref _v) + 1;
        public long getAndAdd(long d) => Interlocked.Add(ref _v, d) - d;
        public long incrementAndGet() => Interlocked.Increment(ref _v);
        public long decrementAndGet() => Interlocked.Decrement(ref _v);
        public long addAndGet(long d) => Interlocked.Add(ref _v, d);
        public long getAndUpdate(LongUnaryOperator f) { long p, n; do { p = get(); n = f.applyAsLong(p); } while (!compareAndSet(p, n)); return p; }
        public long updateAndGet(LongUnaryOperator f) { long p, n; do { p = get(); n = f.applyAsLong(p); } while (!compareAndSet(p, n)); return n; }
        public long accumulateAndGet(long x, LongBinaryOperator f) { long p, n; do { p = get(); n = f.applyAsLong(p, x); } while (!compareAndSet(p, n)); return n; }
        public int intValue() => (int)get(); public long longValue() => get(); public double doubleValue() => get();
        public override string ToString() => Rt.Str(get());
    }
    public class AtomicBoolean : java.io.Serializable
    {
        int _v;
        public AtomicBoolean() { } public AtomicBoolean(bool v) { _v = v ? 1 : 0; }
        public bool get() => Volatile.Read(ref _v) != 0;
        public void set(bool v) => Interlocked.Exchange(ref _v, v ? 1 : 0);
        public void lazySet(bool v) => set(v);
        public bool getAndSet(bool v) => Interlocked.Exchange(ref _v, v ? 1 : 0) != 0;
        public bool compareAndSet(bool e, bool v) => Interlocked.CompareExchange(ref _v, v ? 1 : 0, e ? 1 : 0) == (e ? 1 : 0);
        public override string ToString() => get() ? "true" : "false";
    }
    public class AtomicReference : java.io.Serializable
    {
        object? _v;
        public AtomicReference() { } public AtomicReference(object? v) { _v = v; }
        public object? get() => Volatile.Read(ref _v);
        public void set(object? v) => Interlocked.Exchange(ref _v, v);
        public void lazySet(object? v) => set(v);
        public object? getAndSet(object? v) => Interlocked.Exchange(ref _v, v);
        /// Java compareAndSet compares references (==), like Interlocked.CompareExchange
        public bool compareAndSet(object? e, object? v) => ReferenceEquals(Interlocked.CompareExchange(ref _v, v, e), e);
        public bool weakCompareAndSet(object? e, object? v) => compareAndSet(e, v);
        public object? getAndUpdate(UnaryOperator f) { object? p, n; do { p = get(); n = f.apply(p); } while (!compareAndSet(p, n)); return p; }
        public object? updateAndGet(UnaryOperator f) { object? p, n; do { p = get(); n = f.apply(p); } while (!compareAndSet(p, n)); return n; }
        public object? getAndAccumulate(object? x, BinaryOperator f) { object? p, n; do { p = get(); n = f.apply(p, x); } while (!compareAndSet(p, n)); return p; }
        public object? accumulateAndGet(object? x, BinaryOperator f) { object? p, n; do { p = get(); n = f.apply(p, x); } while (!compareAndSet(p, n)); return n; }
        public override string ToString() => Rt.Str(get());
    }
}

namespace java.util.concurrent
{
    public interface Callable { object? call(); }
    public interface Executor { void execute(java.lang.Runnable r); }
    public interface Future { bool cancel(bool mayInterrupt); bool isCancelled(); bool isDone(); object? get(); object? get(long timeout, TimeUnit unit); }
    public interface Delayed : java.lang.Comparable { long getDelay(TimeUnit unit); }
    public interface ScheduledFuture : Future, Delayed { }
    public interface RunnableFuture : java.lang.Runnable, Future { }
    public interface ExecutorService : Executor, java.lang.AutoCloseable
    {
        void shutdown(); java.util.List shutdownNow(); bool isShutdown(); bool isTerminated(); bool awaitTermination(long t, TimeUnit u);
        Future submit(java.lang.Runnable r); Future submit(Callable c); Future submit(java.lang.Runnable r, object? result);
        java.util.List invokeAll(java.util.Collection tasks);
    }
    public interface ScheduledExecutorService : ExecutorService
    {
        ScheduledFuture schedule(java.lang.Runnable r, long delay, TimeUnit unit);
        ScheduledFuture schedule(Callable c, long delay, TimeUnit unit);
        ScheduledFuture scheduleAtFixedRate(java.lang.Runnable r, long initialDelay, long period, TimeUnit unit);
        ScheduledFuture scheduleWithFixedDelay(java.lang.Runnable r, long initialDelay, long delay, TimeUnit unit);
    }

    /// JDK: java.util.concurrent.TimeUnit (enum: ordinal order NANOSECONDS..DAYS; saturating conversions)
    public sealed class TimeUnit : java.lang.Enum
    {
        readonly long _ns;
        TimeUnit(string n, int o, long ns) : base(n, o) { _ns = ns; }
        public static readonly TimeUnit NANOSECONDS = new("NANOSECONDS", 0, 1L), MICROSECONDS = new("MICROSECONDS", 1, 1000L), MILLISECONDS = new("MILLISECONDS", 2, 1000_000L),
            SECONDS = new("SECONDS", 3, 1000_000_000L), MINUTES = new("MINUTES", 4, 60_000_000_000L), HOURS = new("HOURS", 5, 3600_000_000_000L), DAYS = new("DAYS", 6, 86400_000_000_000L);
        static readonly TimeUnit[] All = { NANOSECONDS, MICROSECONDS, MILLISECONDS, SECONDS, MINUTES, HOURS, DAYS };
        public static TimeUnit[] values() => (TimeUnit[])All.Clone();
        public static TimeUnit valueOf(string n) => (TimeUnit)java.lang.Enum.valueOf(typeof(TimeUnit), n);
        static long Cvt(long d, long from, long to)
        {
            if (from == to) return d;
            if (from > to) { long r = from / to; long max = long.MaxValue / r; return d > max ? long.MaxValue : d < -max ? long.MinValue : d * r; }
            return d / (to / from);
        }
        public long convert(long d, TimeUnit src) => Cvt(d, src._ns, _ns);
        public long toNanos(long d) => Cvt(d, _ns, 1L);
        public long toMicros(long d) => Cvt(d, _ns, 1000L);
        public long toMillis(long d) => Cvt(d, _ns, 1000_000L);
        public long toSeconds(long d) => Cvt(d, _ns, 1000_000_000L);
        public long toMinutes(long d) => Cvt(d, _ns, 60_000_000_000L);
        public long toHours(long d) => Cvt(d, _ns, 3600_000_000_000L);
        public long toDays(long d) => Cvt(d, _ns, 86400_000_000_000L);
        public void sleep(long d) { if (d > 0) System.Threading.Thread.Sleep(TimeSpan.FromMilliseconds(Math.Max(1, toMillis(d)))); }
        internal TimeSpan Span(long d) => TimeSpan.FromTicks(Math.Clamp(Cvt(d, _ns, 100L), 0, TimeSpan.MaxValue.Ticks / 2));
    }

    /// Java Future over a .NET task: get() wraps failures in ExecutionException, cancel -> CancellationException
    public class FutureTask : RunnableFuture, ScheduledFuture
    {
        readonly Callable? _c; readonly java.lang.Runnable? _r; readonly object? _res;
        internal readonly TaskCompletionSource<object?> Tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal long DueTicks; internal long PeriodTicks; internal bool FixedRate;
        int _state;   // 0 new, 1 running, 2 done, 3 cancelled
        public FutureTask(Callable c) { _c = Rt.Nn(c) as Callable; }
        public FutureTask(java.lang.Runnable r, object? result) { _r = Rt.Nn(r) as java.lang.Runnable; _res = result; }
        public virtual void run()
        {
            if (Interlocked.CompareExchange(ref _state, 1, 0) != 0) return;
            try { var v = _c is not null ? _c.call() : RunR(); Interlocked.Exchange(ref _state, 2); Tcs.TrySetResult(v); }
            catch (Exception e) { Interlocked.Exchange(ref _state, 2); Tcs.TrySetException(Rt.Exc.J(e)); }
        }
        object? RunR() { _r!.run(); return _res; }
        /// periodic run: true when the task should be rescheduled (no exception, not cancelled)
        internal bool RunAndReset()
        {
            if (Interlocked.CompareExchange(ref _state, 1, 0) != 0) return false;
            try { if (_c is not null) _c.call(); else _r!.run(); return Interlocked.CompareExchange(ref _state, 0, 1) == 1; }
            catch (Exception e) { Interlocked.Exchange(ref _state, 2); Tcs.TrySetException(Rt.Exc.J(e)); return false; }
        }
        public bool cancel(bool mayInterrupt) { if (Interlocked.CompareExchange(ref _state, 3, 0) != 0 && !(PeriodTicks != 0 && Interlocked.CompareExchange(ref _state, 3, 1) == 1)) return false; Tcs.TrySetCanceled(); return true; }
        public bool isCancelled() => Volatile.Read(ref _state) == 3;
        public bool isDone() => Volatile.Read(ref _state) >= 2;
        public object? get() => Wait(Timeout.InfiniteTimeSpan);
        public object? get(long timeout, TimeUnit unit) => Wait(unit.Span(timeout));
        object? Wait(TimeSpan t)
        {
            try { if (!Tcs.Task.Wait(t)) throw new TimeoutException(); return Tcs.Task.Result; }
            catch (AggregateException ae) when (ae.InnerException is TaskCanceledException) { throw new CancellationException(); }
            catch (AggregateException ae) { throw new ExecutionException(Rt.Exc.J(ae.InnerException!)); }
        }
        public long getDelay(TimeUnit unit) => unit.convert((DueTicks - Environment.TickCount64 * 10_000L) * 100L, TimeUnit.NANOSECONDS);
        public int compareTo(object? o) => DueTicks.CompareTo(((FutureTask)o!).DueTicks);
    }

    /// JDK: ThreadPoolExecutor / ScheduledThreadPoolExecutor semantics on .NET: one worker thread per pool slot (a single-thread
    /// executor runs tasks in submission order); scheduled tasks ordered by due time then submission sequence
    public class ScheduledThreadPoolExecutor : ScheduledExecutorService
    {
        readonly SortedSet<(long Due, long Seq, FutureTask T)> _q = new();
        readonly List<System.Threading.Thread> _workers = new();
        long _seq; bool _shutdown; int _active;
        readonly string _name;
        static int _pools;
        public ScheduledThreadPoolExecutor(int core) : this(core, "pool-" + Interlocked.Increment(ref _pools)) { }
        internal ScheduledThreadPoolExecutor(int core, string name)
        {
            _name = name;
            for (int i = 0; i < Math.Max(1, core); i++)
            {
                var t = new System.Threading.Thread(Loop) { IsBackground = true, Name = name + "-thread-" + (i + 1) };
                _workers.Add(t); t.Start();
            }
        }
        static long Now => Environment.TickCount64 * 10_000L;
        void Enqueue(FutureTask t, long due) { lock (_q) { if (_shutdown) throw new RejectedExecutionException("Task rejected: executor shut down"); t.DueTicks = due; _q.Add((due, _seq++, t)); Monitor.PulseAll(_q); } }
        void Loop()
        {
            Rt.BgThread = true;
            for (;;)
            {
                FutureTask t;
                lock (_q)
                {
                    for (;;)
                    {
                        if (_q.Count == 0) { if (_shutdown) return; Monitor.Wait(_q); continue; }
                        var first = _q.Min; long wait = first.Due - Now;
                        if (wait > 0) { Monitor.Wait(_q, TimeSpan.FromTicks(Math.Min(wait, TimeSpan.TicksPerSecond))); continue; }
                        _q.Remove(first); t = first.T; _active++; break;
                    }
                }
                try
                {
                    if (t.isCancelled()) continue;
                    if (t.PeriodTicks == 0) t.run();
                    else if (t.RunAndReset() && !t.isCancelled())
                    {
                        long next = t.FixedRate ? t.DueTicks + t.PeriodTicks : Now + t.PeriodTicks;
                        lock (_q) if (!_shutdown) { t.DueTicks = next; _q.Add((next, _seq++, t)); Monitor.PulseAll(_q); }
                    }
                }
                catch (Exception) { }
                finally { lock (_q) { _active--; Monitor.PulseAll(_q); } }
            }
        }
        public void execute(java.lang.Runnable r) => Enqueue(new FutureTask(r, null), Now);
        public Future submit(java.lang.Runnable r) { var t = new FutureTask(r, null); Enqueue(t, Now); return t; }
        public Future submit(java.lang.Runnable r, object? res) { var t = new FutureTask(r, res); Enqueue(t, Now); return t; }
        public Future submit(Callable c) { var t = new FutureTask(c); Enqueue(t, Now); return t; }
        public java.util.List invokeAll(java.util.Collection tasks) { var l = new java.util.ArrayList(); var it = tasks.iterator(); while (it.hasNext()) l.add(submit((Callable)it.next()!)); for (int i = 0; i < l.size(); i++) try { ((Future)l.get(i)!).get(); } catch (java.lang.Throwable) { } return l; }
        public ScheduledFuture schedule(java.lang.Runnable r, long d, TimeUnit u) { var t = new FutureTask(r, null); Enqueue(t, Now + u.Span(d).Ticks); return t; }
        public ScheduledFuture schedule(Callable c, long d, TimeUnit u) { var t = new FutureTask(c); Enqueue(t, Now + u.Span(d).Ticks); return t; }
        public ScheduledFuture scheduleAtFixedRate(java.lang.Runnable r, long i, long p, TimeUnit u)
        { if (p <= 0) throw new java.lang.IllegalArgumentException(); var t = new FutureTask(r, null) { PeriodTicks = u.Span(p).Ticks, FixedRate = true }; Enqueue(t, Now + u.Span(i).Ticks); return t; }
        public ScheduledFuture scheduleWithFixedDelay(java.lang.Runnable r, long i, long d, TimeUnit u)
        { if (d <= 0) throw new java.lang.IllegalArgumentException(); var t = new FutureTask(r, null) { PeriodTicks = u.Span(d).Ticks }; Enqueue(t, Now + u.Span(i).Ticks); return t; }
        public void shutdown() { lock (_q) { _shutdown = true; foreach (var x in _q.Where(x => x.T.PeriodTicks != 0 || x.Due > Now).ToList()) { _q.Remove(x); x.T.cancel(false); } Monitor.PulseAll(_q); } }
        public java.util.List shutdownNow() { var l = new java.util.ArrayList(); lock (_q) { _shutdown = true; foreach (var x in _q) { l.add(x.T); x.T.cancel(false); } _q.Clear(); Monitor.PulseAll(_q); } return l; }
        public bool isShutdown() { lock (_q) return _shutdown; }
        public bool isTerminated() { lock (_q) return _shutdown && _q.Count == 0 && _active == 0; }
        public bool awaitTermination(long t, TimeUnit u)
        {
            var end = Now + u.Span(t).Ticks;
            lock (_q) { while (!(_shutdown && _q.Count == 0 && _active == 0)) { long w = end - Now; if (w <= 0) return false; Monitor.Wait(_q, TimeSpan.FromTicks(Math.Min(w, TimeSpan.TicksPerSecond))); } }
            return true;
        }
        public void close() { shutdown(); awaitTermination(1, TimeUnit.DAYS); }
        public void setRemoveOnCancelPolicy(bool b) { }
    }
    public class ThreadPoolExecutor : ScheduledThreadPoolExecutor { public ThreadPoolExecutor(int core) : base(core) { } }

    public static class Executors
    {
        public static ExecutorService newSingleThreadExecutor() => new ScheduledThreadPoolExecutor(1);
        public static ExecutorService newFixedThreadPool(int n) { if (n <= 0) throw new java.lang.IllegalArgumentException(); return new ScheduledThreadPoolExecutor(n); }
        public static ExecutorService newCachedThreadPool() => new ScheduledThreadPoolExecutor(Environment.ProcessorCount * 2);
        public static ExecutorService newVirtualThreadPerTaskExecutor() => new ScheduledThreadPoolExecutor(Environment.ProcessorCount * 2);
        public static ExecutorService newWorkStealingPool() => new ScheduledThreadPoolExecutor(Environment.ProcessorCount);
        public static ScheduledExecutorService newScheduledThreadPool(int n) => new ScheduledThreadPoolExecutor(n);
        public static ScheduledExecutorService newSingleThreadScheduledExecutor() => new ScheduledThreadPoolExecutor(1);
        public static Callable callable(java.lang.Runnable r, object? res) => new RunnableCallable(r, res);
        sealed class RunnableCallable(java.lang.Runnable r, object? res) : Callable { public object? call() { r.run(); return res; } }
    }

    public sealed class ForkJoinPool : Executor
    {
        static readonly ForkJoinPool Common = new();
        public static ForkJoinPool commonPool() => Common;
        public void execute(java.lang.Runnable r) => ThreadPool.UnsafeQueueUserWorkItem(_ => { Rt.BgThread = true; try { r.run(); } catch (Exception) { } finally { Rt.BgThread = false; } }, null);
    }

    /// java.util.concurrent.CompletionStage: interface calls delegate to the CompletableFuture behind the stage
    public interface CompletionStage
    {
        CompletableFuture toCompletableFuture();
        CompletionStage thenApply(java.util.function.Function fn) => toCompletableFuture().thenApply(fn);
        CompletionStage thenAccept(java.util.function.Consumer c) => toCompletableFuture().thenAccept(c);
        CompletionStage thenRun(java.lang.Runnable r) => toCompletableFuture().thenRun(r);
        CompletionStage thenCompose(java.util.function.Function fn) => toCompletableFuture().thenCompose(fn);
        CompletionStage thenCombine(CompletionStage o, java.util.function.BiFunction fn) => toCompletableFuture().thenCombine(o, fn);
        CompletionStage exceptionally(java.util.function.Function fn) => toCompletableFuture().exceptionally(fn);
        CompletionStage handle(java.util.function.BiFunction fn) => toCompletableFuture().handle(fn);
        CompletionStage whenComplete(java.util.function.BiConsumer c) => toCompletableFuture().whenComplete(c);
        CompletionStage thenApplyAsync(java.util.function.Function fn) => toCompletableFuture().thenApply(fn);
        CompletionStage thenAcceptAsync(java.util.function.Consumer c) => toCompletableFuture().thenAccept(c);
        CompletionStage thenRunAsync(java.lang.Runnable r) => toCompletableFuture().thenRun(r);
    }

    /// JDK: java.util.CompletableFuture: completion stages run dependents in completion order (synchronously when already done)
    public class CompletableFuture : Future, CompletionStage
    {
        object? _v; java.lang.Throwable? _ex; volatile bool _done;
        readonly List<Action> _deps = new();
        public CompletableFuture() { }
        public static CompletableFuture completedFuture(object? v) { var f = new CompletableFuture(); f.complete(v); return f; }
        public static CompletableFuture failedFuture(java.lang.Throwable t) { var f = new CompletableFuture(); f.completeExceptionally(t); return f; }
        public static CompletableFuture supplyAsync(java.util.function.Supplier s) => supplyAsync(s, ForkJoinPool.commonPool());
        public static CompletableFuture supplyAsync(java.util.function.Supplier s, Executor e) { var f = new CompletableFuture(); e.execute(new Run(() => { try { f.complete(s.get()); } catch (Exception x) { f.completeExceptionally(Wrap(Rt.Exc.J(x))); } })); return f; }
        public static CompletableFuture runAsync(java.lang.Runnable r) => runAsync(r, ForkJoinPool.commonPool());
        /// JDK: CompletableFuture.delayedExecutor: run on 'executor' after the delay (Delayer daemon thread)
        public static Executor delayedExecutor(long delay, TimeUnit unit, Executor executor) => new Delayed(unit.toMillis(delay), Rt.Nn(executor, "executor") as Executor ?? throw new java.lang.NullPointerException());
        public static Executor delayedExecutor(long delay, TimeUnit unit) => new Delayed(unit.toMillis(delay), ForkJoinPool.commonPool());
        sealed class Delayed(long ms, Executor ex) : Executor
        {
            public void execute(java.lang.Runnable r)
            {
                Rt.Nn(r, "command");
                if (Rt.TraceTasks) Console.WriteLine($"[j2net-trace] {Environment.TickCount64 % 100000} delayedExecutor {ms} ms -> {ex.GetType().Name}");
                var t = new System.Threading.Timer(_ => { Rt.BgThread = true; try { ex.execute(r); } catch (Exception) { } finally { Rt.BgThread = false; } });
                lock (Live) Live.Add(t);
                t.Change(Math.Max(0, ms), System.Threading.Timeout.Infinite);
            }
        }
        static readonly HashSet<System.Threading.Timer> Live = new();   // keep timers alive until they fire
        public static CompletableFuture runAsync(java.lang.Runnable r, Executor e) { var f = new CompletableFuture(); e.execute(new Run(() => { try { r.run(); f.complete(null); } catch (Exception x) { f.completeExceptionally(Wrap(Rt.Exc.J(x))); } })); return f; }
        sealed class Run(Action a) : java.lang.Runnable { public void run() => a(); }
        static java.lang.Throwable Wrap(java.lang.Throwable t) => t is CompletionException ? t : new CompletionException(t);
        static java.lang.Throwable Cause(java.lang.Throwable t) => t is CompletionException c && c.getCause() is { } x ? x : t;

        bool Finish(object? v, java.lang.Throwable? ex)
        {
            List<Action> deps;
            lock (_deps) { if (_done) return false; _v = v; _ex = ex; _done = true; deps = _deps.ToList(); _deps.Clear(); Monitor.PulseAll(_deps); }
            foreach (var d in deps) d();
            return true;
        }
        void OnDone(Action a) { lock (_deps) { if (!_done) { _deps.Add(a); return; } } a(); }
        public bool complete(object? v) => Finish(v, null);
        public bool completeExceptionally(java.lang.Throwable t) => Finish(null, Rt.Nn(t) as java.lang.Throwable);
        public bool cancel(bool mayInterrupt) => Finish(null, new CancellationException()) || isCancelled();
        public bool isCancelled() => _done && _ex is CancellationException;
        public bool isDone() => _done;
        public bool isCompletedExceptionally() => _done && _ex is not null;
        void Await() { lock (_deps) while (!_done) Monitor.Wait(_deps); }
        public object? join() { Await(); if (_ex is null) return _v; if (_ex is CancellationException) throw _ex; throw Wrap(_ex); }
        public object? get() { Await(); if (_ex is null) return _v; if (_ex is CancellationException) throw _ex; throw new ExecutionException(Cause(_ex)); }
        public object? get(long t, TimeUnit u)
        {
            lock (_deps) { var end = DateTime.UtcNow + u.Span(t); while (!_done) { var w = end - DateTime.UtcNow; if (w <= TimeSpan.Zero) throw new TimeoutException(); Monitor.Wait(_deps, w); } }
            return get();
        }
        public object? getNow(object? d) { if (!_done) return d; return join(); }
        public object? resultNow() { if (!_done || _ex is not null) throw new java.lang.IllegalStateException(); return _v; }

        CompletableFuture Then(Func<object?, java.lang.Throwable?, (object? v, java.lang.Throwable? ex, CompletableFuture? flat)> f)
        {
            var d = new CompletableFuture();
            OnDone(() =>
            {
                try
                {
                    var (v, ex, flat) = f(_v, _ex);
                    if (flat is not null) flat.OnDone(() => d.Finish(flat._v, flat._ex is null ? null : Wrap(flat._ex)));
                    else d.Finish(v, ex);
                }
                catch (Exception x) { d.Finish(null, Wrap(Rt.Exc.J(x))); }
            });
            return d;
        }
        public CompletableFuture thenApply(java.util.function.Function fn) => Then((v, ex) => ex is not null ? (null, Wrap(ex), null) : (fn.apply(v), null, null));
        public CompletableFuture thenAccept(java.util.function.Consumer c) => Then((v, ex) => { if (ex is not null) return (null, Wrap(ex), null); c.accept(v); return (null, null, null); });
        public CompletableFuture thenRun(java.lang.Runnable r) => Then((v, ex) => { if (ex is not null) return (null, Wrap(ex), null); r.run(); return (null, null, null); });
        public CompletableFuture thenCompose(java.util.function.Function fn) => Then((v, ex) => ex is not null ? (null, Wrap(ex), null) : (null, null, ((CompletionStage)fn.apply(v)!).toCompletableFuture()));
        public CompletableFuture thenCombine(CompletionStage other, java.util.function.BiFunction fn) => Then((v, ex) => ex is not null ? (null, Wrap(ex), null) : (null, null, other.toCompletableFuture().thenApply(new Fn1(o => fn.apply(v, o)))));
        public CompletableFuture thenApplyAsync(java.util.function.Function fn) => thenApply(fn);
        public CompletableFuture thenAcceptAsync(java.util.function.Consumer c) => thenAccept(c);
        public CompletableFuture thenRunAsync(java.lang.Runnable r) => thenRun(r);
        public CompletableFuture thenComposeAsync(java.util.function.Function fn) => thenCompose(fn);
        public CompletableFuture exceptionally(java.util.function.Function fn) => Then((v, ex) => ex is null ? (v, null, null) : (fn.apply(ex), null, null));
        public CompletableFuture handle(java.util.function.BiFunction fn) => Then((v, ex) => (fn.apply(v, ex), null, null));
        public CompletableFuture handleAsync(java.util.function.BiFunction fn) => handle(fn);
        public CompletableFuture whenComplete(java.util.function.BiConsumer c) => Then((v, ex) => { c.accept(v, ex); return (v, ex is null ? null : Wrap(ex), null); });
        public CompletableFuture whenCompleteAsync(java.util.function.BiConsumer c) => whenComplete(c);
        public CompletableFuture toCompletableFuture() => this;
        public CompletableFuture orTimeout(long t, TimeUnit u) { _ = Task.Delay(u.Span(t)).ContinueWith(_ => completeExceptionally(new TimeoutException())); return this; }
        public CompletableFuture completeOnTimeout(object? v, long t, TimeUnit u) { _ = Task.Delay(u.Span(t)).ContinueWith(_ => complete(v)); return this; }
        sealed class Fn1(Func<object?, object?> f) : java.util.function.Function { public object? apply(object? t) => f(t); }
        public static CompletableFuture allOf(CompletableFuture[] cfs)
        {
            var d = new CompletableFuture(); int left = cfs.Length;
            if (left == 0) { d.complete(null); return d; }
            foreach (var c in cfs) c.OnDone(() => { if (Interlocked.Decrement(ref left) == 0) { var bad = cfs.FirstOrDefault(x => x._ex is not null); d.Finish(null, bad is null ? null : Wrap(bad._ex!)); } });
            return d;
        }
        public static CompletableFuture anyOf(CompletableFuture[] cfs)
        {
            var d = new CompletableFuture();
            foreach (var c in cfs) c.OnDone(() => d.Finish(c._v, c._ex is null ? null : Wrap(c._ex)));
            return d;
        }
    }

    public class CountDownLatch
    {
        long _n;
        public CountDownLatch(int count) { if (count < 0) throw new java.lang.IllegalArgumentException("count < 0"); _n = count; }
        public void countDown() { lock (this) { if (_n > 0 && --_n == 0) Monitor.PulseAll(this); } }
        public long getCount() { lock (this) return _n; }
        public void await() { lock (this) while (_n > 0) Monitor.Wait(this); }
        public bool await(long t, TimeUnit u) { var end = DateTime.UtcNow + u.Span(t); lock (this) { while (_n > 0) { var w = end - DateTime.UtcNow; if (w <= TimeSpan.Zero) return false; Monitor.Wait(this, w); } } return true; }
        public override string ToString() => base.ToString() + "[Count = " + getCount() + "]";
    }
    public class Semaphore
    {
        readonly SemaphoreSlim _s;
        public Semaphore(int permits) { _s = new SemaphoreSlim(permits); }
        public Semaphore(int permits, bool fair) : this(permits) { }
        public void acquire() => _s.Wait();
        public bool tryAcquire() => _s.Wait(0);
        public bool tryAcquire(long t, TimeUnit u) => _s.Wait(u.Span(t));
        public void release() => _s.Release();
        public int availablePermits() => _s.CurrentCount;
    }

    /// JDK: CopyOnWriteArrayList: snapshot iterators (no ConcurrentModificationException)
    public class CopyOnWriteArrayList : java.util.ArrayList
    {
        public CopyOnWriteArrayList() { }
        public CopyOnWriteArrayList(java.util.Collection c) : base(c) { }
        public override java.util.Iterator iterator() { lock (this) return new java.util.ArrayList(L.ToArray()).iterator(); }
        public override bool add(object? o) { lock (this) return base.add(o); }
        public override bool remove(object? o) { lock (this) return base.remove(o); }
        public bool addIfAbsent(object? o) { lock (this) { if (contains(o)) return false; return base.add(o); } }
        public override void forEach(java.util.function.Consumer a) { foreach (var x in L.ToArray()) a.accept(x); }
    }
    public class CopyOnWriteArraySet : java.util.LinkedHashSet { }
    public class ConcurrentLinkedQueue : java.util.ArrayDeque { public ConcurrentLinkedQueue() { } public ConcurrentLinkedQueue(java.util.Collection c) : base(c) { } }
    public class ConcurrentLinkedDeque : java.util.ArrayDeque { }
    public class LinkedBlockingQueue : java.util.ArrayDeque
    {
        public LinkedBlockingQueue() { } public LinkedBlockingQueue(int cap) { }
        public void put(object? e) { lock (this) { addLast(e); Monitor.PulseAll(this); } }
        public object? take() { lock (this) { while (isEmpty()) Monitor.Wait(this); return pollFirst(); } }
        public object? poll(long t, TimeUnit u) { var end = DateTime.UtcNow + u.Span(t); lock (this) { while (isEmpty()) { var w = end - DateTime.UtcNow; if (w <= TimeSpan.Zero) return null; Monitor.Wait(this, w); } return pollFirst(); } }
    }
}

namespace java.util.concurrent.locks
{
    public interface Lock { void @lock(); void unlock(); bool tryLock(); bool tryLock(long t, java.util.concurrent.TimeUnit u); void lockInterruptibly(); Condition newCondition(); }
    public interface Condition { void await(); void signal(); void signalAll(); }
    public interface ReadWriteLock { Lock readLock(); Lock writeLock(); }
    public class ReentrantLock : Lock
    {
        readonly object _m = new();
        public ReentrantLock() { } public ReentrantLock(bool fair) { }
        public void @lock() => Monitor.Enter(_m);
        public void lockInterruptibly() => Monitor.Enter(_m);
        public void unlock() { try { Monitor.Exit(_m); } catch (SynchronizationLockException) { throw new java.lang.IllegalMonitorStateException(); } }
        public bool tryLock() => Monitor.TryEnter(_m);
        public bool tryLock(long t, java.util.concurrent.TimeUnit u) => Monitor.TryEnter(_m, u.Span(t));
        public bool isLocked() { if (Monitor.TryEnter(_m)) { bool mine = Monitor.IsEntered(_m); Monitor.Exit(_m); return false; } return true; }
        public bool isHeldByCurrentThread() => Monitor.IsEntered(_m);
        public Condition newCondition() => new Cond(_m);
        sealed class Cond(object m) : Condition { public void await() => Monitor.Wait(m); public void signal() => Monitor.Pulse(m); public void signalAll() => Monitor.PulseAll(m); }
    }
    public class ReentrantReadWriteLock : ReadWriteLock
    {
        readonly ReaderWriterLockSlim _rw = new(LockRecursionPolicy.SupportsRecursion);
        readonly Lock _r, _w;
        public ReentrantReadWriteLock() { _r = new L(_rw, false); _w = new L(_rw, true); }
        public ReentrantReadWriteLock(bool fair) : this() { }
        public Lock readLock() => _r;
        public Lock writeLock() => _w;
        sealed class L(ReaderWriterLockSlim rw, bool write) : Lock
        {
            public void @lock() { if (write) rw.EnterWriteLock(); else rw.EnterReadLock(); }
            public void lockInterruptibly() => @lock();
            public void unlock() { try { if (write) rw.ExitWriteLock(); else rw.ExitReadLock(); } catch (SynchronizationLockException) { throw new java.lang.IllegalMonitorStateException(); } }
            public bool tryLock() => write ? rw.TryEnterWriteLock(0) : rw.TryEnterReadLock(0);
            public bool tryLock(long t, java.util.concurrent.TimeUnit u) => write ? rw.TryEnterWriteLock(u.Span(t)) : rw.TryEnterReadLock(u.Span(t));
            public Condition newCondition() => throw new java.lang.UnsupportedOperationException();
        }
    }
}
