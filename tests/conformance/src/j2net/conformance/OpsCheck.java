package j2net.conformance;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.function.Function;
import java.util.function.Supplier;

/**
 * Basic semantics check: run() returns one line per case; the same class runs on the JVM (main) and through the
 * translator, and the outputs are compared byte for byte.
 */
public final class OpsCheck {
    static int counter = 7;
    static final String CONST = "k";
    static final List<String> LOG = new ArrayList<>();

    sealed interface Shape permits Circle, Square {}
    record Circle(double r) implements Shape {}
    record Square(int side) implements Shape {}

    interface Greeter { String name(); default String greet() { return "hi " + name(); } }
    static abstract class Base implements Greeter { abstract int weight(); public String toString() { return name() + "/" + weight(); } }
    static final class Impl extends Base { private final int w; Impl(int w) { this.w = w; } public String name() { return "impl"; } int weight() { return w * 2; } }

    private static String area(Shape s) {
        if (s instanceof Circle c) return "circle " + (c.r() * c.r());
        if (s instanceof Square q) return "square " + (q.side() * q.side());
        return "?";
    }

    private static String sw(String s) {
        switch (s) {
            case "alpha": return "A";
            case "beta": return "B";
            case "Aa": return "hash1";   // "Aa" and "BB" share a hashCode
            case "BB": return "hash2";
            default: return "-";
        }
    }

    public static String run() {
        StringBuilderLike out = new StringBuilderLike();
        int a = Integer.MAX_VALUE, b = -1;
        out.line("int overflow " + (a + 1) + " " + (Integer.MIN_VALUE / b) + " " + (Integer.MIN_VALUE % b) + " " + (-7 / 2) + " " + (-7 % 2));
        long l = Long.MAX_VALUE;
        out.line("long " + (l + 1) + " " + (l >>> 60) + " " + (-1L >>> 60) + " " + (1L << 65) + " " + (5L * -3L));
        out.line("shift " + (1 << 33) + " " + (-16 >> 2) + " " + (-16 >>> 28) + " " + (0x0F0F & 0xFF) + " " + (6 ^ 3) + " " + (6 | 9));
        double d = 3.99, nan = 0.0 / 0.0;
        out.line("conv " + (int) d + " " + (int) -d + " " + (int) 1e20 + " " + (long) -1e30 + " " + (int) nan + " " + (byte) 300 + " " + (short) 70000 + " " + (char) 66 + " " + (int) 'z');
        out.line("double " + 1.0 + " " + 0.1 + " " + (1.0 / 3) + " " + 100.0 + " " + 1e7 + " " + 1.5e-5 + " " + (float) 0.1 + " " + -0.0);
        out.line("cmp " + (1.0 < nan) + " " + (nan != nan) + " " + (3L > 2L) + " " + Long.compare(1L, 2L) + " " + ('a' < 'b'));
        int[] arr = new int[5];
        for (int i = 0; i < arr.length; i++) arr[i] = i * i;
        int sum = 0;
        for (int v : arr) sum += v;
        String[] names = { "x", "y", "z" };
        out.line("arrays " + sum + " " + names.length + " " + names[2] + " " + arr[4]);
        long[] big = new long[2]; big[1] = 1L << 40; boolean[] flags = new boolean[3]; flags[1] = true; char[] cs = { 'h', 'i' };
        out.line("prim arrays " + big[1] + " " + flags[0] + flags[1] + " " + cs[0] + cs[1] + " " + new String(cs));
        out.line("switch " + sw("alpha") + sw("beta") + sw("Aa") + sw("BB") + sw("gamma"));
        int k = 0, j = 10;
        while (j > 0) { j -= 3; k++; }
        do { k += 100; } while (k < 300);
        out.line("loops " + k + " " + j);
        counter += 5; counter *= 2;
        out.line("static " + counter + " " + CONST + " " + LOG.size());
        Supplier<String> sup = () -> "sup" + counter;
        int local = 42;
        Function<Integer, Integer> add = x -> x + local;
        Supplier<List<String>> mk = ArrayList::new;
        List<String> made = mk.get(); made.add("m1"); made.add("m2");
        out.line("lambdas " + sup.get() + " " + add.apply(8) + " " + made.size() + " " + made.get(1));
        Map<String, Integer> m = new HashMap<>();
        for (String s : new String[] { "a", "b", "a", "c", "a" }) m.merge(s, 1, Integer::sum);
        out.line("map " + m.get("a") + " " + m.get("b") + " " + m.getOrDefault("zz", -1) + " " + m.containsKey("c"));
        Base base = new Impl(21);
        Greeter g = base;
        out.line("virtual " + base + " " + g.greet() + " " + (g instanceof Base) + " " + (base instanceof Impl));
        Shape s1 = new Circle(1.5), s2 = new Square(4);
        out.line("sealed " + area(s1) + " " + area(s2) + " " + s2 + " " + s2.equals(new Square(4)) + " " + (s2.hashCode() == new Square(4).hashCode()));
        Object o = 5; Object str = "s";
        out.line("instanceof " + (o instanceof Integer) + " " + (str instanceof String) + " " + (o instanceof String) + " " + (null instanceof Object));
        char c = 'a'; c += 2; int ci = c + 1;
        out.line("char " + c + " " + ci + " " + (char) ci + " " + Character.valueOf('q'));
        long acc = 1; for (int i = 0; i < 20; i++) acc = acc * 3 + i;
        out.line("long loop " + acc + " " + (acc % 1000) + " " + (int) acc);
        int x = 5; int y = x++ + ++x; int z = x-- - --x;
        out.line("incdec " + x + " " + y + " " + z);
        boolean t = true, f = false;
        out.line("bool " + (t && !f) + " " + (t ^ f) + " " + (f || t) + " " + (t & f));
        return out.text();
    }

    /** helper with its own field (no StringBuilder shim needed) */
    static final class StringBuilderLike {
        private String acc = "";
        void line(String s) { acc = acc + s + "\n"; }
        String text() { return acc; }
    }

    public static void main(String[] args) { System.out.print(run()); }
}
