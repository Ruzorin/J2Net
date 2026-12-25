import java.io.*;
import java.nio.file.*;
import java.util.*;

/** Generates random Java programs for differential testing of the translator: nested try/catch/finally, synchronized, switch, labelled
 *  loops, counting loops over (possibly too short, null or jagged) arrays, small records, string concatenation, recursion.
 *  java Gen.java <seed> <methods> <file>; the class prints one line per method and argument. Every loop is bounded. */
public class Gen {
    static Random r; static StringBuilder o; static int ind, vars, budget;
    static int ri(int n) { return r.nextInt(n); }
    static void line(String s) { o.append("    ".repeat(ind)).append(s).append('\n'); }
    static String pick(String... s) { return s[ri(s.length)]; }
    static String iv() { return pick("a", "b", "c", "d"); }
    static String expr(int d) {
        if (d <= 0) return switch (ri(6)) { case 0 -> "" + (ri(21) - 5); case 1 -> "" + pick("0x7fffffff", "-1", "(1 << 20)", "100"); default -> iv(); };
        return switch (ri(22)) {
            case 0, 1, 2 -> "(" + expr(d - 1) + pick(" + ", " - ", " * ", " ^ ", " & ", " | ") + expr(d - 1) + ")";
            case 3 -> "(" + expr(d - 1) + pick(" / ", " % ") + expr(d - 1) + ")";
            case 4 -> "(" + expr(d - 1) + pick(" >> ", " >>> ", " << ") + expr(d - 1) + ")";
            case 5 -> "xs[" + index() + "]";
            case 6 -> "m[" + index() + "][" + index() + "]";
            case 7 -> "(" + cond(d - 1) + " ? " + expr(d - 1) + " : " + expr(d - 1) + ")";
            case 8 -> "(int) (" + expr(d - 1) + " * 1.5)";
            case 9 -> "(int) (ls[" + index() + "] >>> 3)";
            case 10 -> "new P(" + expr(d - 1) + ", " + expr(d - 1) + ").sum()";
            case 11 -> "(\"q\" + " + expr(d - 1) + " + 'c' + " + iv() + ").length()";
            case 12 -> "f(" + expr(d - 1) + ")";
            case 13 -> "(byte) " + expr(d - 1);
            case 14 -> "area(shape(" + expr(d - 1) + "))";
            case 15 -> "(int) ds[" + index() + "]";
            default -> expr(d - 1);
        };
    }
    static String index() { return switch (ri(7)) { case 0 -> iv(); case 1 -> "" + ri(12); default -> "(" + iv() + " & 7)"; }; }
    static String cond(int d) {
        return switch (ri(6)) { case 0 -> "(" + iv() + " & " + (1 + ri(7)) + ") == " + ri(4); case 1 -> cond2(d) + pick(" && ", " || ") + cond2(d); default -> cond2(d); };
    }
    static String cond2(int d) { return expr(d - 1) + pick(" < ", " > ", " == ", " != ", " <= ", " >= ") + expr(d - 1); }
    static void block(int d, int n) { ind++; for (int i = 0; i < n; i++) stmt(d); ind--; }
    static void arrayLoop() {
        String j = "j" + (++vars); String lim = pick("xs.length", "8", "n", "(b & 15)", "ds.length", "10"); String step = pick("++", "++", "++", " += 2", " += 3");
        String start = pick("0", "0", "0", "1", "-1", "c"); String i = pick("i0", "i0", "a");
        line("for (int " + j + " = " + start + "; " + j + " < " + lim + "; " + j + step + ") {"); ind++;
        if (start.equals("c") || ri(4) == 0) line("if (--fuel < 0) throw new Error(\"fuel\");");
        for (int k = 1 + ri(3); k > 0; k--)
            line(switch (ri(12)) {
                case 0 -> "xs[" + j + "] += " + expr(1) + ";"; case 1 -> "m[" + i + "][" + j + "] += xs[" + j + "] * " + iv() + ";"; case 2 -> "ds[" + j + "] += 0.5 * ds[" + j + "] + " + j + ";";
                case 3 -> iv() + " += m[" + i + "][" + j + "];"; case 4 -> "ls[" + j + "] ^= xs[" + j + "] + 31L * " + j + ";"; case 5 -> "if (" + cond2(1) + ") c++;";
                case 6 -> "bs[" + j + "] = (byte) (xs[" + j + "] >> 2);"; case 7 -> "xs[" + j + "] = bs[" + j + "] + cs[" + j + "];"; case 8 -> "m[" + i + "][" + j + "] = m[" + pick("i0", "b & 3") + "][" + j + "] + 1;";
                case 9 -> "cs[" + j + "]++;"; case 10 -> "if (" + j + " == " + ri(9) + ") m[" + i + "] = new int[" + ri(9) + "];"; default -> iv() + " = " + iv() + " * 31 + xs[" + j + "];";
            });
        if (ri(4) == 0) line("if (" + cond2(1) + ") " + pick("continue", "break") + ";");
        ind--; line("}");
    }
    static void stmt(int d) {
        if (--budget < 0) { line(iv() + "++;"); return; }
        switch (ri(d > 0 ? 24 : 9)) {
            case 0, 1, 2 -> line(iv() + pick(" = ", " += ", " -= ", " ^= ") + expr(2) + ";");
            case 3 -> line("xs[" + index() + "] = " + expr(2) + ";");
            case 4 -> line("log(" + expr(1) + ");");
            case 5 -> { String p = "p" + (++vars); line("var " + p + " = new P(" + expr(1) + ", " + expr(1) + "); " + iv() + " += " + p + ".x() - " + p + ".y();"); if (ri(3) == 0) line(iv() + " ^= " + p + "." + pick("sum()", "hashCode()", "toString().length()", "x()") + ";"); }
            case 6 -> line("if (" + cond(1) + ") throw new " + pick("IllegalStateException(\"s\" + a)", "IllegalArgumentException(\"g\")", "ArithmeticException()", "UnsupportedOperationException(\"u\" + b)") + ";");
            case 7 -> line("if (" + cond(1) + ") return " + expr(1) + ";");
            case 8 -> line("s = s + " + pick("a", "'x'", "\"-\"", "(long) b", "c + \"|\"", "a * 1.5f", "o") + pick(";", " + d;", " + \"y\" + b;"));
            case 9, 10, 11, 12 -> {
                line("try {"); block(d - 1, 1 + ri(3)); boolean any = false;
                var cs = List.of("ArithmeticException", "ArrayIndexOutOfBoundsException", "NullPointerException", "IllegalStateException", "IllegalArgumentException | UnsupportedOperationException", "RuntimeException");
                for (String c : cs) if (ri(4) == 0) { any = true; line("} catch (" + c + " e" + (++vars) + ") {"); ind++; line("log(e" + vars + "); " + iv() + "++;"); ind--; if (ri(2) == 0) block(d - 1, 1); }
                if (!any || ri(3) == 0) { line("} finally {"); block(ri(2) == 0 ? 0 : d - 1, 1 + ri(2)); }
                line("}");
            }
            case 13, 14 -> { line("if (" + cond(2) + ") {"); block(d - 1, 1 + ri(2)); if (ri(2) == 0) { line("} else {"); block(d - 1, 1 + ri(2)); } line("}"); }
            case 15, 16 -> {
                String l = "l" + (++vars), i = "k" + vars; line(l + ": for (int " + i + " = 0; " + i + " < " + (1 + ri(5)) + "; " + i + "++) {"); block(d - 1, 1 + ri(2));
                ind++; line("if (" + cond(1) + ") " + pick("break ", "continue ") + l + ";"); if (ri(2) == 0) stmt(d - 1); ind--; line("}");
            }
            case 17 -> { line("synchronized (LOCK) {"); block(d - 1, 1 + ri(2)); line("}"); }
            case 18 -> { line("switch (" + expr(1) + " & 3) {"); ind++; for (int i = 0; i < 3; i++) { line("case " + i + ": {"); block(d - 1, 1); line(ri(3) > 0 ? "    if (d != 77) break; }" : "}"); } line("default: " + iv() + "--;"); ind--; line("}"); }
            case 19, 20, 21 -> arrayLoop();
            case 22 -> { String q = "q" + (++vars); line("for (int " + q + " = 0; " + q + " < m.length; " + q + "++) {"); ind++; line("i0 = " + q + ";"); arrayLoop(); ind--; line("}"); }
            default -> { line("try (var t" + (++vars) + " = new R(" + iv() + ")) {"); block(d - 1, 1 + ri(2)); line("}"); }
        }
    }
    public static void main(String[] a) throws IOException {
        r = new Random(Long.parseLong(a[0])); int n = Integer.parseInt(a[1]); Path f = Path.of(a[2]); String cls = f.getFileName().toString().replace(".java", ""); o = new StringBuilder();
        o.append("import java.util.*;\npublic class ").append(cls).append(" {\n").append("""
                record P(int x, int y) { int sum() { return x + y; } }
                sealed interface S permits A, B, C { } record A(int v) implements S { } record B(P p, int k) implements S { } enum C implements S { X, Y }
                static S shape(int v) { return switch (v & 3) { case 0 -> new A(v); case 1 -> new B(new P(v, 3), v >> 1); case 2 -> C.X; default -> C.Y; }; }
                static int area(S s) { return switch (s) { case A q when q.v() > 40 -> q.v() - 40; case A q -> q.v(); case B(P(int x, int y), int k) -> x * y + k; case C c -> c.ordinal() + 7; }; }
                record R(int n) implements AutoCloseable { public void close() { log(n); if ((n & 15) == 5) throw new IllegalStateException("close"); } }
                static final Object LOCK = new Object(); static int h, fuel;
                static void log(int v) { h = h * 31 + v; if (--fuel < 0) throw new Error("fuel"); }
                static void log(Throwable t) { h = h * 31 + (t.getClass().getName() + (t instanceof NullPointerException ? "" : t.getMessage()) + t.getSuppressed().length).hashCode(); if (--fuel < 0) throw new Error("fuel"); }
                static int f(int v) { if (--fuel < 0) throw new Error("fuel"); return v > 90 && v < 100 ? 1 + f(v + 1) : v ^ 5; }
                static int sum(int[] xs, int[][] m, double[] ds, long[] ls, byte[] bs, char[] cs) { return Arrays.hashCode(xs) + 3 * Arrays.deepHashCode(m) + 5 * Arrays.hashCode(ds) + 7 * Arrays.hashCode(ls) + 11 * Arrays.hashCode(bs) + 13 * Arrays.hashCode(cs); }
            """);
        for (int i = 0; i < n; i++) {
            vars = 0; budget = 26; ind = 1;
            line("static int m" + i + "(int a, int b, int[] xs, int[][] m, double[] ds, long[] ls, byte[] bs, char[] cs, Object o) {"); ind = 2;
            line("int c = a ^ b, d = 3, i0 = a & 3, n = xs == null ? 4 : xs.length; String s = \"\";");
            for (int k = 2 + ri(4); k > 0; k--) { line("if (d != 78) {"); block(3, 1); line("}"); }
            line("return a * 31 + b * 17 + c * 7 + d + s.hashCode() + n;"); ind = 1; line("}");
        }
        o.append("    static void run(int i, int a, int b) {\n        int[] xs = (a & 31) == 9 ? null : new int[a % 7 == 0 ? 5 : 10]; int[][] m = new int[4][]; for (int k = 0; k < 4; k++) m[k] = (b & 7) == k ? null : new int[10 - (a & 3) * k];\n")
         .append("        double[] ds = new double[10]; long[] ls = new long[9 + (a & 1)]; byte[] bs = new byte[10]; char[] cs = new char[10]; Object o = (a & 1) == 0 ? (Object) b : \"s\"; h = 0; fuel = 20000; String res;\n")
         .append("        try { res = \"\" + switch (i) {\n");
        for (int i = 0; i < n; i++) o.append("            case " + i + " -> m" + i + "(a, b, xs, m, ds, ls, bs, cs, o);\n");
        o.append("            default -> 0; }; } catch (NullPointerException t) { res = \"NPE\"; } catch (Throwable t) { res = t.toString(); }\n        System.out.println(i + \" \" + a + \" \" + b + \" \" + res + \" \" + h + \" \" + sum(xs, m, ds, ls, bs, cs));\n    }\n")
         .append("    public static void main(String[] a) { int[] v = {0, 1, 2, 3, 5, 7, 9, 12, -1, -8, 100, 0x7fffffff}; for (int i = 0; i < " + n + "; i++) for (int x : v) for (int y : new int[] {0, 1, 3, 6, 9, -2}) run(i, x, y); }\n}\n");
        Files.writeString(f, o.toString());
    }
}
