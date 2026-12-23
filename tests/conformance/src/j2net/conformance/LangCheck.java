package j2net.conformance;

import java.util.*;
import java.util.function.*;

/** Language features real code uses everywhere (inner/anonymous/local classes, init order, varargs,
 *  boxing caches, interface static/private/default methods, generic bridges, iterators, Comparable, clone, equals/hashCode). */
public final class LangCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    static int initCounter;
    static final String ORDER;
    static { ORDER = "static-init"; initCounter = 1; }

    interface Shape {
        double area();
        default String describe() { return name() + " " + fmt(area()); }
        String name();
        private static String fmtImpl(double d) { return String.format(Locale.ROOT, "%.2f", d); }
        static String fmt(double d) { return fmtImpl(d); }
    }

    static abstract class Base implements Shape, Comparable<Base> {
        static final List<String> LOG = new ArrayList<>();
        protected final String id;
        { LOG.add("base-instance-init"); }
        Base(String id) { this.id = id; LOG.add("base-ctor " + id + " " + name()); }
        public int compareTo(Base o) { return Double.compare(area(), o.area()); }
        @Override public boolean equals(Object o) { return o instanceof Base b && b.id.equals(id); }
        @Override public int hashCode() { return id.hashCode(); }
        @Override public String toString() { return getClass().getSimpleName() + "(" + id + ")"; }
    }
    static final class Sq extends Base implements Cloneable {
        final double side; int edits;
        { LOG.add("sq-instance-init"); }
        Sq(String id, double side) { super(id); this.side = side; LOG.add("sq-ctor"); }
        public double area() { return side * side; }
        public String name() { return "square"; }
        @Override public Sq clone() { try { return (Sq) super.clone(); } catch (CloneNotSupportedException e) { throw new AssertionError(e); } }
    }

    class Inner { int v() { return initCounter * 100 + outerField; } }
    int outerField = 7;

    static int sum(int... xs) { int s = 0; for (int x : xs) s += x; return s; }
    static String join(String sep, Object... parts) { StringBuilder sb = new StringBuilder(); for (Object p : parts) { if (sb.length() > 0) sb.append(sep); sb.append(p); } return sb.toString(); }

    static <T extends Comparable<T>> T maxOf(List<T> xs) { T best = xs.get(0); for (T x : xs) if (x.compareTo(best) > 0) best = x; return best; }

    static final class Range implements Iterable<Integer> {
        final int lo, hi;
        Range(int lo, int hi) { this.lo = lo; this.hi = hi; }
        public Iterator<Integer> iterator() {
            return new Iterator<>() {
                int cur = lo;
                public boolean hasNext() { return cur < hi; }
                public Integer next() { if (!hasNext()) throw new NoSuchElementException(); return cur++; }
            };
        }
    }

    public static String run() {
        line("static " + ORDER + " " + initCounter);
        Sq a = new Sq("a", 3), b = new Sq("b", 2);
        line("init order " + Base.LOG);
        line("shapes " + a.describe() + " | " + b.describe() + " | " + a.compareTo(b) + " " + maxOf(List.of(a, b)) + " " + a.equals(new Sq("a", 9)) + " " + (a.hashCode() == "a".hashCode()));
        Sq c = a.clone(); c.edits++;
        line("clone " + c + " " + (c != a) + " " + c.side + " " + a.edits + c.edits);
        LangCheck outer = new LangCheck(); outer.outerField = 9;
        LangCheck.Inner in = outer.new Inner();
        line("inner " + in.v());
        int base = 5;
        class Local { int twice() { return base * 2; } }
        Comparator<String> byLen = new Comparator<>() { public int compare(String x, String y) { return Integer.compare(x.length(), y.length()); } };
        List<String> words = new ArrayList<>(List.of("ccc", "a", "bb", "dddd", "ee"));
        words.sort(byLen.thenComparing(Comparator.reverseOrder()));
        line("local/anon " + new Local().twice() + " " + words);
        line("varargs " + sum() + " " + sum(1) + " " + sum(1, 2, 3) + " " + sum(new int[] { 4, 5 }) + " " + join("-", "x", 1, 2.5, 'c', null));
        Integer i1 = 127, i2 = 127, i3 = 128, i4 = 128; Long l1 = 5L, l2 = 5L; Character c1 = 'a', c2 = 'a'; Boolean b1 = true, b2 = Boolean.valueOf("TRUE");
        line("box cache " + (i1 == i2) + " " + (i3 == i4) + " " + i3.equals(i4) + " " + (l1 == l2) + " " + (c1 == c2) + " " + (b1 == b2) + " " + (Integer.valueOf(-128) == Integer.valueOf(-128)) + " " + (Short.valueOf((short) 9) == Short.valueOf((short) 9)));
        int sumIt = 0; for (int x : new Range(3, 7)) sumIt += x;
        Iterator<Integer> it = new Range(0, 1).iterator(); it.next();
        try { it.next(); } catch (NoSuchElementException e) { line("iterable " + sumIt + " exhausted"); }
        try { it.remove(); } catch (UnsupportedOperationException e) { line("default remove " + e.getMessage()); }
        byte bt = (byte) 200; short sh = (short) 40000; char ch = 'z'; ch += 3; bt += 100; sh *= 2;
        int compound = 10; compound /= 3; compound <<= 4; compound %= 7; compound ^= 0xff;
        line("narrowing " + bt + " " + sh + " " + (int) ch + " " + compound + " " + (byte) (bt >> 1) + " " + (bt >>> 1) + " " + (char) (ch - 30));
        long big = Long.MAX_VALUE; big++; int iv = Integer.MIN_VALUE; iv--;
        line("overflow " + big + " " + iv + " " + (-Integer.MIN_VALUE) + " " + Math.abs(Long.MIN_VALUE) + " " + (Integer.MIN_VALUE / -1) + " " + (7 / -2) + " " + (7 % -2) + " " + (-7.5 % 2) + " " + (5.0 / 0) + " " + (0.0 == -0.0) + " " + Double.compare(0.0, -0.0) + " " + (Double.NaN == Double.NaN) + " " + Double.valueOf(Double.NaN).equals(Double.NaN));
        Object o = true ? 1 : "s"; Object o2 = false ? 1 : 2.0; long tern = true ? 1 : 2L;
        line("ternary " + o + " " + o2 + " " + tern + " " + (true ? (Integer) null : 0 == 0 ? "z" : "y"));
        outer:
        for (int x = 0; x < 4; x++) { for (int y = 0; y < 4; y++) { if (y == 2) continue outer; if (x == 3) break outer; OUT.append(x).append(y).append(' '); } }
        line("labels");
        Supplier<List<String>> sup = ArrayList::new; Function<String, Integer> len = String::length; BiFunction<String, Integer, Character> at = String::charAt;
        UnaryOperator<String> up = String::toUpperCase; Function<Integer, int[]> mk = int[]::new; BinaryOperator<Integer> add = Integer::sum;
        line("method refs " + sup.get().size() + len.apply("four") + at.apply("hey", 1) + up.apply("q") + mk.apply(3).length + add.apply(2, 3) + Function.<Integer>identity().andThen(x -> x * 2).apply(21));
        Object arr = new String[] { "s" };
        line("arrays " + (arr instanceof Object[]) + " " + (arr instanceof String[])  + " " + ((Object[]) arr).length + " " + new int[2][3].getClass().getSimpleName() + " " + int[].class.getName() + " " + String[].class.getName() + " " + Base.class.getName() + " " + Sq.class.getSimpleName() + " " + Shape.class.isInterface());
        StringBuilder sw = new StringBuilder();
        for (String s : new String[] { "FB", "Ea", "x", "" }) switch (s) { case "FB" -> sw.append(1); case "Ea" -> sw.append(2); case "" -> sw.append(3); default -> sw.append(0); }
        char grade = 'B';
        switch (grade) { case 'A': sw.append('a'); case 'B': sw.append('b'); case 'C': sw.append('c'); break; default: sw.append('d'); }
        line("switches " + sw);
        Map<Base, String> bm = new HashMap<>(); bm.put(a, "A"); bm.put(new Sq("a", 1), "A2"); bm.put(b, "B");
        line("custom equals keys " + bm.size() + " " + bm.get(new Sq("b", 0)) + " " + new TreeSet<>(List.of(a, b)));
        Object[] objs = { 1, 1L, 1.0, 1.0f, 'c', (short) 1, (byte) 1, true, "s", null };
        StringBuilder types = new StringBuilder();
        for (Object x : objs) types.append(x == null ? "null" : x.getClass().getSimpleName()).append(x instanceof Number ? "#" : "").append(x instanceof Comparable ? "c" : "").append(' ');
        line("types " + types);
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
