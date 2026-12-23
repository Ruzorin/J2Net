// Small throughput benchmarks: each task runs for a warm-up, then REPS timed rounds; prints median, minimum and maximum in ms per
// round and a checksum (so that no work is optimised away and both runtimes prove the same result).
import com.google.gson.*;
import java.util.*;
import java.util.function.*;
import java.util.stream.*;

public class Bench {
    static final int REPS = 9;
    interface Task { long run(); }
    static void bench(String name, Task t) {
        long end = System.nanoTime() + 1_500_000_000L; long sum = 0; int n = 0;
        while (n < 5 || System.nanoTime() < end) { sum = t.run(); n++; }
        double[] ms = new double[REPS];
        for (int i = 0; i < REPS; i++) { long s = System.nanoTime(); long r = t.run(); ms[i] = (System.nanoTime() - s) / 1e6; if (r != sum) throw new IllegalStateException(name + ": unstable result"); }
        Arrays.sort(ms);
        System.out.println(name + "\t" + Math.round(ms[REPS / 2] * 1000) / 1000.0 + "\t" + Math.round(ms[0] * 1000) / 1000.0 + "\t" + Math.round(ms[REPS - 1] * 1000) / 1000.0 + "\t" + sum);
    }
    record Point(int x, int y) { }
    sealed interface Shape permits Circle, Square { }
    record Circle(double r) implements Shape { }
    record Square(double a) implements Shape { }
    static double area(Shape s) { return switch (s) { case Circle c -> 3 * c.r() * c.r(); case Square q -> q.a() * q.a(); }; }
    static int depth(int n) { if (n == 0) throw new IllegalArgumentException("deep"); return depth(n - 1) + 1; }

    public static void main(String[] args) {
        bench("int loop (sieve)", () -> { boolean[] c = new boolean[2_000_000]; int p = 0; for (int i = 2; i < c.length; i++) if (!c[i]) { p++; for (long j = (long) i * i; j < c.length; j += i) c[(int) j] = true; } return p; });
        bench("double loop (n-body like)", () -> { double x = 0.1, y = 0.2, v = 0; for (int i = 0; i < 3_000_000; i++) { double d = Math.sqrt(x * x + y * y + 0.01); v += x / d; x = x * 0.999 + 0.001 * v; y += 1e-7; } return Double.doubleToLongBits(v); });
        bench("matrix multiply 160", () -> { int n = 160; double[][] a = new double[n][n], b = new double[n][n], c = new double[n][n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { a[i][j] = i + j; b[i][j] = i - j; } for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) { double t = a[i][k]; for (int j = 0; j < n; j++) c[i][j] += t * b[k][j]; } return (long) c[17][31]; });
        bench("long hash mixing", () -> { long h = 1; for (int i = 0; i < 20_000_000; i++) { h = (h ^ i) * 0x5DEECE66DL; h ^= h >>> 17; } return h; });
        bench("ArrayList<Integer> fill+sum", () -> { var l = new ArrayList<Integer>(); for (int i = 0; i < 500_000; i++) l.add(i); long s = 0; for (int i = 0; i < l.size(); i++) s += l.get(i); for (int v : l) s += v; return s; });
        bench("HashMap put/get", () -> { var m = new HashMap<Integer, Integer>(); for (int i = 0; i < 200_000; i++) m.put(i * 31, i); long s = 0; for (int i = 0; i < 200_000; i++) s += m.get(i * 31); return s; });
        bench("HashMap<String> merge", () -> { var m = new HashMap<String, Integer>(); for (int i = 0; i < 200_000; i++) m.merge("k" + i % 5000, 1, Integer::sum); return m.size() + m.get("k77"); });
        bench("TreeMap put/navigate", () -> { var m = new TreeMap<Integer, Integer>(); for (int i = 0; i < 20_000; i++) m.put(i * 7919 % 100_003, i); long s = 0; for (int i = 0; i < 20_000; i++) { var e = m.ceilingEntry(i * 5); if (e != null) s += e.getValue(); } return s; });
        bench("sort 200k objects", () -> { var r = new Random(1); var l = new ArrayList<Point>(); for (int i = 0; i < 200_000; i++) l.add(new Point(r.nextInt(1000), i)); l.sort(Comparator.comparingInt(Point::x).thenComparing(Point::y, Comparator.reverseOrder())); return l.get(100).y(); });
        bench("StringBuilder append", () -> { var sb = new StringBuilder(); for (int i = 0; i < 300_000; i++) sb.append(i).append(',').append("x"); return sb.length(); });
        bench("StringBuilder charAt scan", () -> { var sb = new StringBuilder(); for (int i = 0; i < 60_000; i++) sb.append("abc").append(i); long h = 0; for (int i = 0; i < sb.length(); i++) h = h * 31 + sb.charAt(i); return h; });
        bench("String concat+hash+split", () -> { long h = 0; for (int i = 0; i < 60_000; i++) { String s = "a" + i + ",b" + (i * 2) + ",c"; h += s.hashCode(); h += s.split(",").length; } return h; });
        bench("String.format", () -> { long h = 0; for (int i = 0; i < 20_000; i++) h += String.format("%05d|%s|%.2f", i, "x", i / 3.0).hashCode(); return h; });
        bench("lambda calls", () -> { IntUnaryOperator f = a -> a * 3 + 1; IntUnaryOperator g = f.andThen(a -> a ^ 5); int x = 1; for (int i = 0; i < 20_000_000; i++) x = g.applyAsInt(x); return x; });
        bench("stream filter/map/sum", () -> IntStream.range(0, 1_000_000).filter(i -> i % 3 == 0).mapToLong(i -> (long) i * i).sum());
        bench("stream groupingBy", () -> IntStream.range(0, 200_000).boxed().collect(Collectors.groupingBy(i -> i % 100, Collectors.summingInt(i -> i))).get(7));
        bench("throw/catch depth 10", () -> { long n = 0; for (int i = 0; i < 2_000; i++) try { n += depth(10); } catch (IllegalArgumentException e) { n += e.getMessage().length(); } return n; });
        bench("try region without throw", () -> { long n = 0; for (int i = 0; i < 20_000_000; i++) { try { n += i ^ 3; } finally { n++; } } return n; });
        bench("allocate small records", () -> { long s = 0; for (int i = 0; i < 10_000_000; i++) { var p = new Point(i, i + 1); s += p.x() + p.y(); } return s; });
        bench("linked nodes (GC)", () -> { long s = 0; for (int k = 0; k < 10; k++) { var l = new ArrayDeque<Point>(); for (int i = 0; i < 100_000; i++) l.addLast(new Point(i, k)); while (!l.isEmpty()) s += l.pollFirst().x(); } return s; });
        bench("pattern switch", () -> { Shape[] sh = new Shape[1000]; for (int i = 0; i < 1000; i++) sh[i] = i % 3 == 0 ? new Circle(i) : new Square(i); double a = 0; for (int k = 0; k < 2_000; k++) for (Shape x : sh) a += area(x); return (long) a; });
        bench("Gson parse+write", () -> { var sb = new StringBuilder("["); for (int i = 0; i < 3_000; i++) sb.append(i > 0 ? "," : "").append("{\"id\":").append(i).append(",\"name\":\"n").append(i).append("\",\"v\":[1.5,true,null]}"); sb.append("]"); return new Gson().toJson(JsonParser.parseString(sb.toString())).hashCode(); });
        System.exit(0);
    }
}
