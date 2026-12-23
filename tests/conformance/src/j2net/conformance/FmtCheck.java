package j2net.conformance;

import java.util.*;

/** multi-dimensional arrays, String.format (Locale.ROOT), Double/Float.toString, StringBuilder/String edge cases. */
public final class FmtCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    static String arrays() {
        int[][] grid = new int[3][4];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) grid[i][j] = i * 10 + j;
        long[][][] cube = new long[2][3][2];
        cube[1][2][1] = 7L;
        String[][] names = new String[2][];
        names[0] = new String[] { "a", "b" }; names[1] = new String[3];
        double[][] partial = new double[2][];
        char[][] cs = { { 'x', 'y' }, { 'z' } };
        int[][] jag = { { 1 }, { 2, 3 }, {} };
        Object[][] objs = new Object[2][2]; objs[0][1] = grid[2];
        boolean[][] bs = new boolean[2][3]; bs[1][2] = true;
        StringBuilder sb = new StringBuilder();
        sb.append(Arrays.deepToString(grid)).append(' ').append(cube[1][2][1]).append(cube.length).append(cube[0].length).append(cube[0][0].length)
          .append(' ').append(Arrays.deepToString(names)).append(' ').append(partial[1] == null).append(' ').append(cs[0][1]).append(cs[1].length)
          .append(' ').append(Arrays.deepToString(jag)).append(' ').append(jag[2].length).append(' ').append(Arrays.toString((int[]) objs[0][1])).append(' ').append(bs[1][2]).append(bs[0].length);
        int[][] copy = grid.clone(); copy[0] = new int[] { 99 };
        sb.append(" clone ").append(grid[0][0]).append(' ').append(copy[1] == grid[1]);
        try { int[][] neg = new int[2][-1]; sb.append(neg.length); } catch (NegativeArraySizeException e) { sb.append(" nase ").append(e.getMessage()); }
        try { grid[1][9] = 1; } catch (ArrayIndexOutOfBoundsException e) { sb.append(" aioobe ").append(e.getMessage()); }
        int[][][] deep = new int[2][2][2]; int total = 0;
        for (int[][] plane : deep) for (int[] row : plane) for (int v : row) total += v + 1;
        sb.append(" total ").append(total).append(' ').append(deep.getClass().getName()).append(' ').append(names.getClass().getSimpleName());
        return sb.toString();
    }

    public static String run() {
        line("arrays " + arrays());
        Locale R = Locale.ROOT;
        double[] ds = { 0, -0.0, 1, -1, 0.5, 1.005, 2.675, 0.125, 0.375, 1.5, 2.5, -2.5, 123456.789, 1e-5, 9.995, 99.995, 0.0005, 1e20, 1.23456789e-7, Math.PI, Math.E, 1.0 / 3, 2.0 / 3, 1e7, 1e-3, 0.1 + 0.2, 100, 1234567.0, Double.MAX_VALUE, Double.MIN_VALUE, Double.NaN, Double.POSITIVE_INFINITY, Double.NEGATIVE_INFINITY, 4.35, 0.045, 1e23, 9.999999999999999e22, 5e-324 };
        for (double d : ds) {
            line(String.format(R, "%s|%f|%.2f|%.0f|%.3e|%e|%g|%.3g|%10.2f|%-10.1f|%+.1f|%(.2f|%,.2f|%010.3f|%.10f", d, d, d, d, d, d, d, d, d, d, d, d, d, d, d)
                + " " + Double.toString(d) + " " + (float) d + " " + String.valueOf(d * 3));
        }
        float[] fs = { 0.1f, 1.1f, 3.4028235e38f, 1.4e-45f, 100.0f, 1e7f, 1e-3f, 0.3f, 16777216f, 1.0f / 3, 2.5f, 123.456f };
        for (float f : fs) line(String.format(R, "%s %.3f %e", f, f, f) + " " + Float.toString(f) + " " + (double) f + " " + (f * 2));
        int[] is = { 0, 1, -1, 42, -42, 255, Integer.MAX_VALUE, Integer.MIN_VALUE, 1234567 };
        for (int i : is) line(String.format(R, "%d|%5d|%-5d|%05d|%x|%X|%o|%#x|%#o|%,d|%+d|% d|%(d|%08X|%c", i, i, i, i, i, i, i, i, i, i, i, i, i, i, (i & 0x7f) + 32));
        long[] ls = { 0L, -1L, Long.MAX_VALUE, Long.MIN_VALUE, 1L << 40 };
        for (long l : ls) line(String.format(R, "%d %x %o %,d %20d", l, l, l, l, l));
        line(String.format(R, "%s %S %10s|%-10s|%.2s %b %B %b %b %h %c %C %% %n", "str", "up", "right", "left", "trunc", true, false, null, "x", "hi", 'q', 'w').replace("\n", "<nl>"));
        line(String.format(R, "%2$s %1$s %<s %s %s", "a", "b"));
        line(String.format(R, "%s %s %s", (byte) -5, (short) 300, 'c') + " " + String.format(R, "%x %x %d", (byte) -1, (short) -1, (byte) -128));
        try { String.format("%d", "notanint"); } catch (IllegalFormatException e) { line("bad format " + e.getClass().getSimpleName() + " " + e.getMessage()); }
        try { String.format("%s %s", "only one"); } catch (MissingFormatArgumentException e) { line("missing " + e.getMessage()); }
        try { String.format("%q", 1); } catch (UnknownFormatConversionException e) { line("unknown " + e.getMessage()); }
        line("formatted " + "%d-%s".formatted(5, "x") + " " + String.format("%.1f%%", 12.345));
        Random r = new Random(77);
        StringBuilder rb = new StringBuilder();
        for (int i = 0; i < 400; i++) {
            double d = switch (i % 4) {
                case 0 -> r.nextDouble() * Math.pow(10, r.nextInt(16) - 8);
                case 1 -> Double.longBitsToDouble(r.nextLong() & 0x7fefffffffffffffL);
                case 2 -> r.nextInt(100000) / 1000.0;
                default -> (r.nextInt(2000) - 1000) / 8.0 + r.nextInt(10) * 0.005;
            };
            rb.append(Double.toString(d)).append(' ').append(String.format(R, "%.3f %.1e %g %.0f", d, d, d, d)).append(' ').append((float) d).append('\n');
        }
        line("random doubles " + rb.toString().hashCode());
        OUT.append(rb);
        // StringBuilder / String edge cases
        StringBuilder sb = new StringBuilder("hello");
        sb.insert(0, 12).insert(2, '-').append(3.0f).append(1e10).append((Object) null).append(new char[] { 'x' }).append(true).append(-7L);
        line("sb " + sb + " len " + sb.length() + " idx " + sb.indexOf("llo") + " " + sb.lastIndexOf("l") + " char " + sb.charAt(3));
        sb.setLength(5); sb.reverse(); sb.deleteCharAt(0); sb.replace(1, 2, "ZZ"); sb.setCharAt(0, 'Q');
        line("sb2 " + sb + " " + new StringBuilder("a\uD83D\uDE00b").reverse() + " " + new StringBuilder().append("abc", 1, 3) + " " + sb.compareTo(new StringBuilder("Q")));
        try { sb.insert(99, "x"); } catch (StringIndexOutOfBoundsException e) { line("sb insert oob " + e.getMessage()); }
        try { sb.deleteCharAt(42); } catch (StringIndexOutOfBoundsException e) { line("sb delete oob " + e.getMessage()); }
        line("split " + Arrays.toString("a,b,,c,,".split(",")) + Arrays.toString("a,b,,c,,".split(",", -1)) + Arrays.toString("a,b,c".split(",", 2)) + Arrays.toString("".split(",")) + Arrays.toString("abc".split("")) + Arrays.toString(" x  y ".trim().split("\\s+")) + Arrays.toString("a1b22c333".split("\\d+")) + Arrays.toString("a.b.c".split("\\.")));
        line("regex " + "Hello World".replaceAll("o", "0") + " " + "a-b_c".replaceAll("[-_]", "") + " " + "x1y2".replaceFirst("\\d", "#") + " " + "2024-12-20".matches("\\d{4}-\\d{2}-\\d{2}") + " " + "a$b".replaceAll("\\$", "\\\\\\$") + " " + "abc".replaceAll("(b)", "[$1]"));
        line("strings " + "  pad ".strip() + "|" + "ab".repeat(3) + "|" + "Ab".compareTo("ab") + "|" + "b".compareToIgnoreCase("A") + "|" + "x".isBlank() + " ".isBlank() + "|" + String.join("/", List.of("p", "q")) + "|" + "hello".chars().sum() + "|" + "abc".contains("bc") + "|" + "Mississippi".lastIndexOf("ss") + "|" + "Mississippi".indexOf('s', 4) + "|" + "TeSt".toLowerCase() + "TeSt".toUpperCase() + "|" + "a\tb".trim() + "|" + String.valueOf(new char[] { 'h', 'i' }) + "|" + "abc".substring(1) + "abc".substring(3));
        line("numbers " + Integer.toHexString(-1) + " " + Integer.toBinaryString(10) + " " + Integer.toOctalString(8) + " " + Long.toHexString(-2L) + " " + Integer.toString(255, 16) + " " + Integer.toString(-255, 36) + " " + Long.toString(Long.MIN_VALUE, 2).length() + " " + Integer.parseInt("-ff", 16) + " " + Integer.parseInt("+12") + " " + Long.parseLong("123456789012") + " " + Integer.valueOf(77).hashCode() + " " + Double.valueOf("1e3") + " " + Double.parseDouble("  -2.5f ") + " " + Integer.MAX_VALUE / -1 + " " + Integer.reverse(1) + " " + Integer.bitCount(255) + " " + Long.numberOfTrailingZeros(64) + " " + Integer.highestOneBit(100) + " " + Integer.compare(3, 7) + " " + Character.getNumericValue('z') + " " + Character.isLetterOrDigit('_') + " " + (int) Character.toUpperCase('ß'));
        line("math " + Math.round(2.5) + " " + Math.round(-2.5) + " " + Math.round(0.49999999999999994) + " " + Math.round(-0.5) + " " + Math.round(2.5f) + " " + Math.floorDiv(-7, 2) + " " + Math.floorMod(-7, 2) + " " + Math.abs(Integer.MIN_VALUE) + " " + Math.max(-0.0, 0.0) + " " + Math.min(-0.0, 0.0) + " " + Math.signum(-3.0) + " " + Math.ceil(-0.5) + " " + Math.sqrt(2) + " " + Math.pow(2, 0.5) + " " + Math.hypot(3, 4) + " " + Math.rint(2.5) + " " + Math.cbrt(27) + " " + Math.toDegrees(Math.PI) + " " + Math.clamp(15L, 0, 10));
        try { Math.addExact(Integer.MAX_VALUE, 1); } catch (ArithmeticException e) { line("exact " + e.getMessage()); }
        line("concat " + 1 + 2 + 'c' + 1.0f + 2.0 + null + true + (char) 65 + (byte) -1 + (short) 2 + 10L + new int[0].length + Double.MIN_VALUE + Float.MAX_VALUE);
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
