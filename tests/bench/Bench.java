// Small throughput benchmarks: each task runs for a warm-up, then REPS timed rounds; prints median, minimum and maximum in ms per
// round and a checksum (so that no work is optimised away and both runtimes prove the same result).
import com.google.gson.*;
import java.util.*;
import java.util.function.*;
import java.util.stream.*;

public class Bench {
    static final int REPS = 9;
    interface Task { long run(); }
    static String only = "";   // optional first argument: run only the tasks whose name contains it (several: a|b)
    static boolean cpu;       // optional second argument "cpu": processor time of the whole process (Linux), for machines that are not quiet
    static double cpuMs() {
        try { String s = java.nio.file.Files.readString(java.nio.file.Path.of("/proc/self/stat")); String[] f = s.substring(s.lastIndexOf(')') + 2).split(" "); return (Long.parseLong(f[11]) + Long.parseLong(f[12])) * 10.0; } catch (java.io.IOException e) { throw new RuntimeException(e); }
    }
    /** at least 2 s of processor time as warm-up, then the mean over at least 0.8 s */
    static void cpuBench(String name, Task t) {
        double s = cpuMs(); long sum = 0; int n = 0;
        while (cpuMs() - s < 2000) sum = t.run();
        s = cpuMs(); double e; do { if (t.run() != sum) throw new IllegalStateException(name + ": unstable result"); n++; } while ((e = cpuMs()) - s < 800);
        String ms = Double.toString(Math.round((e - s) / n * 1000) / 1000.0); System.out.println(name + "\t" + ms + "\t" + ms + "\t" + ms + "\t" + sum);
    }
    static void bench(String name, Task t) {
        if (!only.isEmpty() && Arrays.stream(only.split("\\|")).noneMatch(name::contains)) return;
        if (cpu) { cpuBench(name, t); return; }
        long end = System.nanoTime() + 3_000_000_000L; long sum = 0; int n = 0;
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
    interface Op { int apply(int x); }
    static final class Add implements Op { final int k; Add(int k) { this.k = k; } public int apply(int x) { return x + k; } }
    static final class Mul implements Op { final int k; Mul(int k) { this.k = k; } public int apply(int x) { return x * k; } }
    static final class Xor implements Op { final int k; Xor(int k) { this.k = k; } public int apply(int x) { return x ^ k; } }
    static final class Rot implements Op { final int k; Rot(int k) { this.k = k; } public int apply(int x) { return Integer.rotateLeft(x, k); } }
    enum Tok { NUM, PLUS, TIMES, OPEN, CLOSE }
    static Tok tok(char c) { return switch (c) { case '+' -> Tok.PLUS; case '*' -> Tok.TIMES; case '(' -> Tok.OPEN; case ')' -> Tok.CLOSE; default -> Tok.NUM; }; }
    /** a small JSON reader, the way people write one by hand */
    static final class Json {
        final String s; int p; Json(String s) { this.s = s; }
        void ws() { while (p < s.length() && Character.isWhitespace(s.charAt(p))) p++; }
        Object value() {
            ws(); char c = s.charAt(p);
            switch (c) {
                case '{': { p++; Map<String, Object> m = new LinkedHashMap<>(); ws(); if (s.charAt(p) == '}') { p++; return m; } while (true) { ws(); String k = string(); ws(); expect(':'); m.put(k, value()); ws(); if (s.charAt(p) == ',') { p++; continue; } expect('}'); return m; } }
                case '[': { p++; List<Object> l = new ArrayList<>(); ws(); if (s.charAt(p) == ']') { p++; return l; } while (true) { l.add(value()); ws(); if (s.charAt(p) == ',') { p++; continue; } expect(']'); return l; } }
                case '"': return string();
                case 't': p += 4; return Boolean.TRUE; case 'f': p += 5; return Boolean.FALSE; case 'n': p += 4; return null;
                default: { int b = p; while (p < s.length() && "+-.eE0123456789".indexOf(s.charAt(p)) >= 0) p++; return Double.parseDouble(s.substring(b, p)); }
            }
        }
        void expect(char c) { if (s.charAt(p) != c) throw new IllegalStateException("expected " + c + " at " + p); p++; }
        String string() { expect('"'); StringBuilder b = new StringBuilder(); char c; while ((c = s.charAt(p++)) != '"') b.append(c == '\\' ? s.charAt(p++) : c); return b.toString(); }
        static long sum(Object o) { long h = 0; if (o instanceof Map<?, ?> m) { for (var e : m.entrySet()) h += e.getKey().hashCode() + sum(e.getValue()); } else if (o instanceof List<?> l) { for (Object x : l) h = h * 3 + sum(x); } else if (o instanceof Double d) h = d.longValue(); else if (o != null) h = o.hashCode(); return h; }
    }
    static int distance(String a, String b) {
        int[] prev = new int[b.length() + 1], cur = new int[b.length() + 1];
        for (int j = 0; j <= b.length(); j++) prev[j] = j;
        for (int i = 1; i <= a.length(); i++) { cur[0] = i; for (int j = 1; j <= b.length(); j++) cur[j] = Math.min(Math.min(cur[j - 1], prev[j]) + 1, prev[j - 1] + (a.charAt(i - 1) == b.charAt(j - 1) ? 0 : 1)); int[] t = prev; prev = cur; cur = t; }
        return prev[b.length()];
    }
    static String text(int words) { var r = new Random(7); var sb = new StringBuilder(); for (int i = 0; i < words; i++) { int n = 1 + r.nextInt(3); for (int k = 0; k < n; k++) sb.append((char) ('a' + r.nextInt(12))); sb.append(i % 11 == 10 ? '\n' : ' '); } return sb.toString(); }
    static long files(String text) {
        try {
            var f = java.nio.file.Files.createTempFile("bench", ".txt"); long h = 0;
            try (var w = java.nio.file.Files.newBufferedWriter(f)) { for (String l : text.split("\n")) { w.write(l); w.newLine(); } }
            try (var r = java.nio.file.Files.newBufferedReader(f)) { String l; while ((l = r.readLine()) != null) h = h * 31 + l.hashCode(); }
            java.nio.file.Files.delete(f); return h;
        } catch (java.io.IOException e) { throw new RuntimeException(e); }
    }
    static int depth(int n) { if (n == 0) throw new IllegalArgumentException("deep"); return depth(n - 1) + 1; }

    public static void main(String[] args) {
        if (args.length > 0 && !args[0].equals("all")) only = args[0];
        cpu = args.length > 1 && args[1].equals("cpu");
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
        bench("JSON reader by hand", () -> { var sb = new StringBuilder("["); for (int i = 0; i < 3_000; i++) sb.append(i > 0 ? ", " : "").append("{\"id\": ").append(i).append(", \"name\": \"n").append(i).append("\", \"v\": [1.5, true, null]}"); return Json.sum(new Json(sb.append("]").toString()).value()); });
        final String text = text(60_000);
        bench("word count", () -> { var m = new HashMap<String, Integer>(); var st = new StringTokenizer(text); while (st.hasMoreTokens()) m.merge(st.nextToken(), 1, Integer::sum); var l = new ArrayList<>(m.entrySet()); l.sort(Map.Entry.<String, Integer>comparingByValue().reversed().thenComparing(Map.Entry.comparingByKey())); return l.get(0).getKey().hashCode() * 31L + l.get(3).getValue(); });
        String a1 = text.substring(0, 1500), b1 = text.substring(700, 2200);
        bench("edit distance", () -> distance(a1, b1));
        bench("interface calls, 4 classes", () -> { Op[] ops = new Op[1024]; for (int i = 0; i < ops.length; i++) ops[i] = switch (i * 7 % 4) { case 0 -> new Add(i); case 1 -> new Mul(i | 1); case 2 -> new Xor(i); default -> new Rot(i & 31); }; int x = 1; for (int k = 0; k < 4_000; k++) for (Op o : ops) x = o.apply(x); return x; });
        bench("enum switch and EnumMap", () -> { var m = new EnumMap<Tok, Integer>(Tok.class); String e = "(1+2)*3+(4*5)+6"; int d = 0; for (int k = 0; k < 20_000; k++) for (int i = 0; i < e.length(); i++) { Tok t = tok(e.charAt(i)); switch (t) { case OPEN -> d++; case CLOSE -> d--; case PLUS, TIMES -> m.merge(t, 1, Integer::sum); default -> { } } } return m.get(Tok.PLUS) * 100L + d; });
        bench("parse and print numbers", () -> { long h = 0; for (int i = 0; i < 100_000; i++) { h += Integer.parseInt(Integer.toString(i * 37)); if (i % 10 == 0) h += (long) Double.parseDouble(Double.toString(i / 8.0)) + Long.toHexString(h).length(); } return h; });
        bench("caught runtime errors", () -> { int[] a = new int[4]; Object s = "x"; String nul = null; long n = 0; for (int i = 0; i < 60_000; i++) { try { a[i % 8]++; } catch (ArrayIndexOutOfBoundsException e) { n++; } try { n += ((Integer) (i % 2 == 0 ? s : (Object) i)) & 1; } catch (ClassCastException e) { n += 2; } try { if (i % 3 == 0) n += nul.length(); } catch (NullPointerException e) { n += 3; } } return n; });
        bench("write and read a text file", () -> files(text));
        System.exit(0);
    }
}
