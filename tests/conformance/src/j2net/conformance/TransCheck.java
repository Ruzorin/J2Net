package j2net.conformance;

import java.util.*;
import java.util.function.*;

/** Translator regressions found on real-world jars:
 *  1. overloads that differ only in classes missing at run time (abstract + final pair, override in a subclass, interface
 *     method + lambda, covariant bridge) used to collide in one .NET signature (TypeLoadException for the whole jar);
 *  2. a method whose body failed to translate half-way (ByteArrayOutputStream-style toString(String) on a missing class,
 *     inside try/catch) left labels unmarked: the persisted image failed to save ("Label N has not been marked");
 *  3. a subclass of a JDK class overriding a method the shim had non-virtual (AbstractMap.SimpleEntry.setValue). */
public class TransCheck {
    // 1. overloads over missing classes
    static abstract class OvBase {
        public abstract String m(GoneTypeA a, int k);
        public final String m(GoneTypeB b, int k) { return "base-final(B," + k + ")->" + m((GoneTypeA) null, k + 1); }
        public String n(GoneTypeA a) { return "base-n(A)"; }
        public String n(GoneTypeB b) { return "base-n(B)"; }
    }
    static final class OvImpl extends OvBase {
        public String m(GoneTypeA a, int k) { return "impl(A," + k + "," + (a == null) + ")"; }
        @Override public String n(GoneTypeB b) { return "impl-n(B)/" + super.n(b); }
    }
    interface Sink { String take(GoneTypeA a, String s); default String take(GoneTypeB b, String s) { return "default(B)" + s; } }
    static final class SinkImpl implements Sink { public String take(GoneTypeA a, String s) { return "sink(A)" + s; } }
    interface Maker<T> { T make(GoneTypeA a); }
    static final class StrMaker implements Maker<String> { public String make(GoneTypeA a) { return "made:" + (a == null); } }   // bridge make(GoneTypeA)Object

    // 2. emit failure on a missing class inside a handler region
    static String gone(GoneTypeA a, String cs) {
        try { return a.toString(cs); }
        catch (IllegalStateException e) { return "ise"; }
    }
    static String goneLoop(GoneTypeA a, int n) {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < n; i++) {
            try { if (i == 2) sb.append(a.toString("x")); else sb.append(i); }
            catch (RuntimeException e) { sb.append("R"); }
            finally { sb.append(';'); }
        }
        return sb.toString();
    }

    // 3. JDK base class with an overridable method
    static final class UpEntry extends AbstractMap.SimpleEntry<String, String> {
        UpEntry(String k, String v) { super(k, v); }
        @Override public String setValue(String v) { return "old=" + super.setValue(v.toUpperCase()); }
        @Override public String getValue() { return "<" + super.getValue() + ">"; }
    }

    public static String run() {
        StringBuilder sb = new StringBuilder();
        OvBase o = new OvImpl();
        sb.append("1a ").append(o.m((GoneTypeA) null, 1)).append('\n');
        sb.append("1b ").append(o.m((GoneTypeB) null, 5)).append('\n');
        sb.append("1c ").append(o.n((GoneTypeA) null)).append(' ').append(o.n((GoneTypeB) null)).append('\n');
        Sink s = new SinkImpl();
        sb.append("1d ").append(s.take((GoneTypeA) null, "x")).append(' ').append(s.take((GoneTypeB) null, "y")).append('\n');
        Sink anon = new Sink() { public String take(GoneTypeA a, String t) { return "anon(A)" + t; } };   // (a lambda would need the missing class for its MethodType on the JVM)
        sb.append("1e ").append(anon.take((GoneTypeA) null, "z")).append(' ').append(anon.take((GoneTypeB) null, "w")).append('\n');
        Maker<String> mk = new StrMaker();
        Maker<Integer> ml = new Maker<>() { public Integer make(GoneTypeA a) { return 42; } };
        sb.append("1f ").append(mk.make(null)).append(' ').append(ml.make(null)).append('\n');
        BiFunction<OvBase, Integer, String> f = (b, k) -> b.m((GoneTypeA) null, k);
        sb.append("1g ").append(f.apply(o, 9)).append('\n');
        try { sb.append("2a ").append(gone(null, "UTF-8")).append('\n'); }
        catch (Throwable t) { sb.append("2a ").append(t.getClass().getName()).append(": ").append(t.getMessage()).append('\n'); }
        try { sb.append("2b ").append(goneLoop(null, 2)).append('\n'); }
        catch (Throwable t) { sb.append("2b ").append(t.getClass().getName()).append('\n'); }
        try { sb.append("2c ").append(goneLoop(null, 4)).append('\n'); }
        catch (Throwable t) { sb.append("2c ").append(t.getClass().getName()).append(": ").append(t.getMessage()).append('\n'); }
        UpEntry e = new UpEntry("k", "v");
        Map.Entry<String, String> me = e;
        sb.append("3a ").append(e.setValue("abc")).append(' ').append(me.setValue("def")).append(' ').append(me.getValue()).append(' ').append(e.getKey()).append('\n');
        Map<String, String> hm = new HashMap<>(); hm.put("a", "1");
        Map.Entry<String, String> se = new AbstractMap.SimpleEntry<>(hm.entrySet().iterator().next());
        sb.append("3b ").append(se.setValue("2")).append(' ').append(se).append(' ').append(se.equals(Map.entry("a", "2"))).append('\n');
        return sb.toString();
    }
    public static void main(String[] a) { System.out.print(run()); }
}
