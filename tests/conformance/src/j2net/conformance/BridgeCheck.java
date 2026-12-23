package j2net.conformance;

import java.util.*;
import java.util.concurrent.Callable;
import java.util.function.*;

/** Bridge methods, interface defaults and reflection with application parameter types.
 *  (a) bridge methods whose erased .NET signature equals the real method's (boxed covariant returns, generic bases).
 *  (b) default/interface methods overridden in a subclass of the implementing class. */
public final class BridgeCheck {
    // ---- (a)
    public abstract static class Maker<T> { protected abstract T make(); public T get() { return make(); } public List<T> two() { return List.of(make(), make()); } }
    static final class IntMaker extends Maker<Integer> { int n; @Override protected Integer make() { return ++n; } }
    static final class StrMaker extends Maker<String> { @Override protected String make() { return "s"; } }
    static class Wrap<T> { T v; Wrap(T v) { this.v = v; } T value() { return v; } }
    static class IntWrap extends Wrap<Integer> { IntWrap(int v) { super(v); } @Override Integer value() { return super.value() * 10; } }
    static class IntWrap2 extends IntWrap { IntWrap2(int v) { super(v); } @Override Integer value() { return super.value() + 1; } }
    interface Source<T> { T next(); default T twice() { next(); return next(); } }
    static final class Counter implements Source<Long> { long c; public Long next() { return c += 3; } }
    static ClassValue<Boolean> cv() { return new ClassValue<>() { @Override protected Boolean computeValue(Class<?> c) { return c == String.class; } }; }
    abstract static class Cmp<T> implements Comparator<T> { abstract int key(T t); public int compare(T a, T b) { return Integer.compare(key(a), key(b)); } }

    // ---- (b)
    public interface Port { default String phase(String s) { return "default " + s; } String id(); }
    public static class Fake implements Port { public String id() { return "fake"; } }
    public static class Phase extends Fake { @Override public String phase(String s) { return "override " + s; } }
    public static class Phase2 extends Phase { @Override public String id() { return "p2"; } }
    public static class NoOv extends Fake { }
    interface Named { String name(); }
    interface Greeter extends Named { default String greet() { return "hi " + name(); } }
    static abstract class AbsGreeter implements Greeter { public String name() { return "abs"; } }
    static class LoudGreeter extends AbsGreeter { @Override public String greet() { return "HI " + name().toUpperCase(); } }
    static class Quiet extends LoudGreeter { @Override public String name() { return "quiet"; } }
    static class MyRunnable implements Runnable { String log = ""; public void run() { log += "base;"; } }
    static class MyRunnable2 extends MyRunnable { @Override public void run() { log += "sub;"; } }
    static class Iter implements Iterable<Integer> { public Iterator<Integer> iterator() { return List.of(1, 2).iterator(); } }
    static class Iter2 extends Iter { @Override public Iterator<Integer> iterator() { return List.of(7, 8, 9).iterator(); } }

    // ---- reflection with application parameter types
    public interface U { }
    public static class UImpl implements U { }
    public static class GBase { public String see(U u) { return "base"; } public String see(String s) { return "str"; } public String pair(U a, int[] b) { return "pair" + b.length; } }
    public static final class GSub extends GBase { public GSub() { } @Override public String see(U u) { return "sub"; } public String arr(U[] us) { return "arr" + us.length; } }

    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }
    public static void main(String[] a) throws Exception { System.out.print(run()); }
    public static String run() throws Exception {
        IntMaker im = new IntMaker(); Maker<Integer> m = im;
        line("f5 maker " + m.get() + " " + im.make() + " " + m.two() + " " + new StrMaker().get());
        Wrap<Integer> w = new IntWrap2(4); IntWrap iw = new IntWrap(2);
        line("f5 wrap " + w.value() + " " + iw.value() + " " + ((Wrap<Integer>) iw).value());
        Source<Long> s = new Counter();
        line("f5 source " + s.twice() + " " + s.next());
        line("f5 classvalue " + cv().get(String.class) + " " + cv().get(Integer.class));
        Callable<Integer> c = new Callable<>() { public Integer call() { return 42; } };
        Supplier<Boolean> sb = new Supplier<>() { public Boolean get() { return true; } };
        Function<String, Integer> f = new Function<>() { public Integer apply(String x) { return x.length(); } };
        line("f5 anon " + c.call() + " " + sb.get() + " " + f.apply("four") + " " + f.andThen(x -> x * 2).apply("ab"));
        List<String> l = new ArrayList<>(List.of("ccc", "a", "bb"));
        l.sort(new Cmp<String>() { int key(String t) { return t.length(); } });
        line("f5 comparator " + l);

        Port p = new Phase();
        line("f6 " + p.phase("x") + " " + p.id() + " | " + ((Port) new Phase2()).phase("y") + " " + ((Port) new Phase2()).id()
            + " | " + ((Port) new NoOv()).phase("z") + " | " + ((Port) new Fake()).phase("w"));
        Greeter g = new LoudGreeter(); Greeter q = new Quiet(); Named n = new Quiet();
        line("f6 greet " + g.greet() + " " + q.greet() + " " + n.name());
        MyRunnable r = new MyRunnable2(); Runnable rr = r; rr.run(); r.run();
        line("f6 runnable " + r.log);
        StringBuilder sbuf = new StringBuilder(); for (int i : new Iter2()) sbuf.append(i); Iterable<Integer> it = new Iter2(); it.forEach(sbuf::append);
        line("f6 iterable " + sbuf);

        GSub gs = new GSub();
        var ms = GSub.class.getMethod("see", U.class);
        line("refl getMethod " + ms.getDeclaringClass().getSimpleName() + " " + ms.invoke(gs, new UImpl()) + " "
            + GBase.class.getMethod("see", U.class).getDeclaringClass().getSimpleName() + " " + GSub.class.getMethod("see", String.class).invoke(gs, "q"));
        line("refl pair " + GSub.class.getMethod("pair", U.class, int[].class).invoke(gs, null, new int[3])
            + " " + GSub.class.getMethod("arr", U[].class).invoke(gs, (Object) new U[2]) + " " + GSub.class.getDeclaredMethod("arr", U[].class).getName());
        try { GSub.class.getMethod("see", UImpl.class); line("refl exact found"); }
        catch (NoSuchMethodException e) { line("refl exact NSME " + e.getMessage()); }
        line("refl ctor " + GSub.class.getConstructor().newInstance().see(new UImpl()));
        // IdentityHashMap: reference keys/values; output independent of the (identity-hash) iteration order
        String k1 = new String("key"), k2 = new String("key");
        IdentityHashMap<Object, Object> ih = new IdentityHashMap<>();
        ih.put(k1, 1); ih.put(k2, 2); ih.put(null, 3); ih.put(k1, 4);
        Integer big1 = 1000, big2 = Integer.valueOf(1000);
        ih.put("v", big1);
        line("ihm " + ih.size() + " " + ih.get(k1) + " " + ih.get(k2) + " " + ih.get("key") + " " + ih.get(null) + " " + ih.containsKey(new String("key"))
            + " " + ih.containsValue(big1) + " " + ih.containsValue(big2 == big1 ? big1 : new Object()) + " " + ih.remove(k2) + " " + ih.size());
        int sum = 0; for (Map.Entry<Object, Object> e : ih.entrySet()) sum += (Integer) e.getValue();
        Iterator<Object> kit = ih.keySet().iterator(); while (kit.hasNext()) if (kit.next() == null) kit.remove();
        Map<Object, Object> hm = new HashMap<>(ih);
        line("ihm2 " + sum + " " + ih.size() + " " + ih.containsKey(null) + " " + hm.size() + " " + ih.equals(new IdentityHashMap<>(ih)) + " " + new TreeMap<>(Map.of("a", new IdentityHashMap<>(Map.of(1, 2)).size())));
        // WeakHashMap: JDK table/order with strongly referenced keys
        WeakHashMap<Object, Object> wh = new WeakHashMap<>();
        for (int i = 0; i < 40; i += 3) wh.put(i * 37, "v" + i);
        for (String ws : new String[] { "alpha", "beta", "gamma", "delta", "Aa", "BB" }) wh.put(ws, ws.length());
        wh.remove(9 * 37); wh.put(3 * 37, "again");
        line("whm " + wh.size() + " " + wh + " " + wh.get("Aa") + " " + wh.containsKey(0) + " " + wh.containsValue("again"));
        Iterator<Map.Entry<Object, Object>> wit = wh.entrySet().iterator(); while (wit.hasNext()) if (wit.next().getKey() instanceof String) wit.remove();
        WeakHashMap<Object, Object> wh2 = new WeakHashMap<>(4, 0.5f); wh2.putAll(wh); wh2.put("x", 1);
        Map<String, Integer> src = new LinkedHashMap<>(); for (int i = 0; i < 30; i++) src.put("k" + i, i);
        line("whm2 " + wh.size() + " " + wh.keySet() + " " + wh2.values() + " " + new WeakHashMap<>(src) + " " + wh.equals(new HashMap<>(wh)) + " " + (wh.hashCode() == new HashMap<>(wh).hashCode()));
        return OUT.toString();
    }
}
