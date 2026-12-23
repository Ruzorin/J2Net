package j2net.conformance;

import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.*;
import java.util.concurrent.locks.ReentrantLock;

/** synchronized blocks/methods, volatile, atomics, ConcurrentHashMap order, executors, futures. */
public final class ConcCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    static int plain;
    static volatile boolean stop;
    static volatile long ticks;
    static synchronized void incStatic() { plain++; }

    static final class Counter {
        private int n;
        synchronized void inc() { n++; }
        synchronized int get() { return n; }
    }

    static String chmOrder() {
        ConcurrentHashMap<String, Integer> m = new ConcurrentHashMap<>();
        String[] words = { "zeta", "alpha", "beta", "gamma", "delta", "epsilon", "eta", "theta", "iota", "kappa", "lambda", "mu", "nu", "xi", "omicron", "pi", "rho", "sigma", "tau", "upsilon" };
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < words.length; i++) { m.put(words[i], i); if (i == 10 || i == 11 || i == 12) sb.append("grow").append(i).append(m).append('\n'); }
        sb.append("chm ").append(m).append('\n');
        m.remove("beta"); m.putIfAbsent("beta", 99); m.computeIfAbsent("new", k -> 1); m.merge("alpha", 10, Integer::sum); m.compute("pi", (k, v) -> null);
        sb.append("chm2 ").append(m).append(" keys ").append(m.keySet()).append(" size ").append(m.size()).append('\n');
        ConcurrentHashMap<Integer, Integer> im = new ConcurrentHashMap<>(4);
        for (int i = 0; i < 200; i++) im.put(i * 7919 % 1009 - 500, i);
        for (int i = 0; i < 200; i += 4) im.remove(i * 7919 % 1009 - 500);
        StringBuilder o = new StringBuilder(); for (int k : im.keySet()) o.append(k).append(','); sb.append("chm ints ").append(o.toString().hashCode()).append(' ').append(o.substring(0, 60)).append('\n');
        ConcurrentHashMap<String, Integer> col = new ConcurrentHashMap<>();
        for (int mask = 0; mask < 32; mask++) { StringBuilder k = new StringBuilder(); for (int b = 0; b < 5; b++) k.append((mask >> b & 1) == 0 ? "Aa" : "BB"); col.put(k.toString(), mask); }
        for (int i = 0; i < 70; i++) col.put("x" + i, i);
        for (int mask = 0; mask < 32; mask += 3) { StringBuilder k = new StringBuilder(); for (int b = 0; b < 5; b++) k.append((mask >> b & 1) == 0 ? "Aa" : "BB"); col.remove(k.toString()); }
        StringBuilder c = new StringBuilder(); col.forEach((k, v) -> c.append(k).append(' '));
        sb.append("chm tree ").append(c.toString().hashCode()).append(' ').append(c.substring(0, 120)).append('\n');
        Set<String> ks = ConcurrentHashMap.newKeySet(); for (String w : words) ks.add(w.substring(1));
        sb.append("newKeySet ").append(ks).append('\n');
        ConcurrentHashMap<String, Integer> copy = new ConcurrentHashMap<>(m);
        sb.append("chm copy ").append(copy.keySet()).append('\n');
        Map<String, Integer> conc = new ConcurrentHashMap<>();
        for (int r = 0; r < 300; r++) conc.merge("k" + (r * 37 % 50), 1, Integer::sum);
        sb.append("chm merge ").append(conc).append('\n');
        return sb.toString();
    }

    public static String run() throws Exception {
        // synchronized + atomics under real threads: totals are deterministic
        Counter c = new Counter();
        AtomicInteger ai = new AtomicInteger();
        AtomicLong al = new AtomicLong(100);
        Object lock = new Object();
        int[] box = new int[1];
        List<Thread> ts = new ArrayList<>();
        for (int t = 0; t < 4; t++) {
            Thread th = new Thread(() -> {
                for (int i = 0; i < 5000; i++) {
                    c.inc(); incStatic(); ai.incrementAndGet(); al.addAndGet(2);
                    synchronized (lock) { box[0]++; }
                }
            });
            ts.add(th); th.start();
        }
        for (Thread th : ts) th.join();
        line("threads " + c.get() + " " + plain + " " + ai.get() + " " + al.get() + " " + box[0]);
        line("atomic ops " + ai.getAndAdd(5) + " " + ai.compareAndSet(20005, 7) + " " + ai.get() + " " + ai.updateAndGet(x -> x * 3) + " " + ai.accumulateAndGet(4, Math::max) + " " + ai);
        AtomicReference<String> ar = new AtomicReference<>("a");
        line("atomic ref " + ar.compareAndSet("a", "b") + " " + ar.get() + " " + ar.getAndUpdate(s -> s + "c") + " " + ar.get() + " " + new AtomicBoolean(true).getAndSet(false));
        // volatile flag stops a spinning worker
        Thread spin = new Thread(() -> { while (!stop) ticks++; });
        spin.start(); Thread.sleep(20); stop = true; spin.join();
        line("volatile stopped " + (ticks > 0));
        line(chmOrder());
        // executors: single thread executor keeps submission order
        ExecutorService ex = Executors.newSingleThreadExecutor();
        List<String> order = Collections.synchronizedList(new ArrayList<>());
        List<Future<Integer>> fs = new ArrayList<>();
        for (int i = 0; i < 5; i++) { final int k = i; fs.add(ex.submit(() -> { order.add("t" + k); return k * k; })); }
        int sum = 0; for (Future<Integer> f : fs) sum += f.get();
        Future<?> bad = ex.submit(() -> { throw new IllegalStateException("task failed"); });
        try { bad.get(); } catch (ExecutionException e) { line("execution exception cause " + e.getCause()); }
        ex.shutdown(); line("awaitTermination " + ex.awaitTermination(5, TimeUnit.SECONDS) + " " + ex.isShutdown());
        line("single executor " + order + " sum " + sum);
        // scheduled executor: delays ordered
        ScheduledExecutorService ses = Executors.newScheduledThreadPool(2);
        CountDownLatch latch = new CountDownLatch(3);
        List<String> sched = Collections.synchronizedList(new ArrayList<>());
        ses.schedule(() -> { sched.add("late"); latch.countDown(); }, 120, TimeUnit.MILLISECONDS);
        ses.schedule(() -> { sched.add("early"); latch.countDown(); }, 10, TimeUnit.MILLISECONDS);
        ses.schedule(() -> { sched.add("mid"); latch.countDown(); }, 60, TimeUnit.MILLISECONDS);
        line("latch " + latch.await(5, TimeUnit.SECONDS) + " " + sched);
        AtomicInteger runs = new AtomicInteger();
        CountDownLatch three = new CountDownLatch(3);
        ScheduledFuture<?> rep = ses.scheduleAtFixedRate(() -> { runs.incrementAndGet(); three.countDown(); }, 0, 15, TimeUnit.MILLISECONDS);
        three.await(); rep.cancel(false);
        line("fixed rate cancelled " + rep.isCancelled() + " " + rep.isDone() + " ran>=3 " + (runs.get() >= 3));
        ScheduledFuture<String> sf = ses.schedule(() -> "callable result", 5, TimeUnit.MILLISECONDS);
        line("scheduled callable " + sf.get());
        ses.shutdownNow();
        // CompletableFuture chains
        CompletableFuture<Integer> cf = CompletableFuture.supplyAsync(() -> 20).thenApply(x -> x + 1).thenCompose(x -> CompletableFuture.completedFuture(x * 2));
        line("cf " + cf.get() + " " + cf.join() + " " + cf.isDone());
        CompletableFuture<Integer> failing = CompletableFuture.supplyAsync(() -> { if (true) throw new IllegalArgumentException("boom"); return 1; });
        try { failing.join(); } catch (CompletionException e) { line("join -> " + e.getClass().getSimpleName() + " cause " + e.getCause()); }
        try { failing.get(); } catch (ExecutionException e) { line("get -> cause " + e.getCause().getMessage()); }
        line("exceptionally " + failing.exceptionally(t -> -1).join() + " handle " + failing.handle((v, t) -> t == null ? "ok" : "err " + t.getClass().getSimpleName()).join());
        CompletableFuture<String> manual = new CompletableFuture<>();
        StringBuilder dep = new StringBuilder();
        manual.thenAccept(v -> dep.append("got ").append(v)).thenRun(() -> dep.append(" then"));
        manual.complete("x"); manual.complete("y");
        line("manual " + dep + " " + manual.getNow("none") + " " + CompletableFuture.allOf(cf, manual).isDone() + " " + CompletableFuture.completedFuture(5).thenCombine(CompletableFuture.completedFuture(6), Integer::sum).join());
        // locks
        ReentrantLock rl = new ReentrantLock();
        rl.lock(); try { line("lock held " + rl.isHeldByCurrentThread()); } finally { rl.unlock(); }
        try { rl.unlock(); } catch (IllegalMonitorStateException e) { line("unlock without lock -> IllegalMonitorStateException"); }
        line("timeunit " + TimeUnit.SECONDS.toMillis(3) + " " + TimeUnit.MILLISECONDS.convert(2, TimeUnit.MINUTES) + " " + TimeUnit.HOURS + " " + TimeUnit.valueOf("DAYS").ordinal() + " " + Arrays.toString(TimeUnit.values()) + " " + tu(TimeUnit.MINUTES) + tu(TimeUnit.NANOSECONDS));
        CopyOnWriteArrayList<Integer> cow = new CopyOnWriteArrayList<>(List.of(1, 2, 3));
        for (Integer i : cow) cow.add(i * 10);
        line("cow " + cow);
        return OUT.toString();
    }
    static String tu(TimeUnit u) { switch (u) { case SECONDS: return "s"; case MINUTES: return "m"; default: return "?"; } }

    public static void main(String[] args) throws Exception { System.out.print(run()); }
}
