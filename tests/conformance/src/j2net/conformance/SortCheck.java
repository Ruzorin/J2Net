package j2net.conformance;

import java.util.*;

/** stable sorting, number parsing at the limits, large string switches, string hashes */
public class SortCheck {
    record P(int k, int n) { }
    static void parse(String s, int radix) {
        StringBuilder b = new StringBuilder(s + "/" + radix + ":");
        try { b.append(" int ").append(Integer.parseInt(s, radix)); } catch (NumberFormatException e) { b.append(" ").append(e.getMessage()); }
        try { b.append(" long ").append(Long.parseLong(s, radix)); } catch (NumberFormatException e) { b.append(" ").append(e.getMessage()); }
        System.out.println(b);
    }
    static int word(String s) {
        return switch (s) { case "alpha" -> 1; case "beta" -> 2; case "gamma" -> 3; case "delta" -> 4; case "epsilon" -> 5; case "zeta" -> 6; case "eta" -> 7; case "theta" -> 8; case "iota" -> 9; case "kappa" -> 10; case "Aa" -> 11; case "BB" -> 12; case "" -> 13; default -> -1; };
    }
    static int sparse(int x) { return switch (x) { case Integer.MIN_VALUE -> 1; case -70000 -> 2; case -5 -> 3; case 0 -> 4; case 9 -> 5; case 1000 -> 6; case 50000 -> 7; case 1 << 30 -> 8; case Integer.MAX_VALUE -> 9; default -> 0; }; }
    public static void main(String[] args) {
        Random r = new Random(11); long h = 0;
        for (int n = 0; n < 400; n++) {
            P[] a = new P[n]; for (int i = 0; i < n; i++) a[i] = new P(r.nextInt(1 + r.nextInt(40)), i);
            P[] b = a.clone(); int from = r.nextInt(n + 1), to = from + r.nextInt(n - from + 1);
            Arrays.sort(a, Comparator.comparingInt(P::k)); Arrays.sort(b, from, to, Comparator.comparingInt(P::k).reversed());
            for (P p : a) h = h * 31 + p.n(); for (P p : b) h = h * 31 + p.n();
            List<Integer> l = new ArrayList<>(); for (P p : b) l.add(p.k()); Collections.sort(l); h = h * 31 + l.hashCode(); l.sort(Comparator.reverseOrder()); h = h * 31 + l.hashCode();
        }
        System.out.println(h);
        String[] w = {"b", "a", "ab", "", "B", "é", "aa"}; Arrays.sort(w); System.out.println(Arrays.toString(w));
        try { Arrays.sort(new Integer[] {3, null, 1}); } catch (NullPointerException e) { System.out.println("NPE"); }
        try { Arrays.sort(w, (x, y) -> { throw new IllegalStateException("mine"); }); } catch (IllegalStateException e) { System.out.println(e.getMessage()); }
        for (String s : new String[] {"0", "-0", "+7", "2147483647", "2147483648", "-2147483648", "-2147483649", "9223372036854775807", "9223372036854775808", "-9223372036854775808", "-9223372036854775809", "99999999999999999999999", "18446744073709551616", "18446744073709551621", "1a", "", "-", "+", " 1", "1 ", "0000000000000000000000000012"}) parse(s, 10);
        for (String s : new String[] {"7f", "7fffffffffffffff", "8000000000000000", "-8000000000000000", "10000000000000000", "G"}) parse(s, 16);
        parse("1y2p0ij32e8e7", 36); parse("1y2p0ij32e8e8", 36); parse("zzzzzzzzzzzzzz", 36); parse("3w5e11264sgsf", 36); parse("102", 2); parse("-101", 2); parse("9", 8);
        System.out.println(Integer.parseUnsignedInt("4294967295") + " " + Integer.decode("-0x80000000") + " " + Long.decode("#7f") + " " + Integer.parseInt("\u0661\u0662"));
        int c = 0; for (String s : "alpha beta gamma delta epsilon zeta eta theta iota kappa Aa BB C# lambda".split(" ")) c = c * 7 + word(s); System.out.println(c + " " + word(""));
        for (int x : new int[] {Integer.MIN_VALUE, -70001, -70000, -5, -4, 0, 9, 10, 1000, 50000, 1 << 30, Integer.MAX_VALUE, Integer.MAX_VALUE - 1}) c = c * 11 + sparse(x); System.out.println(c);
        String t = ""; for (int i = 0; i < 40; i++) { c = c * 3 + t.hashCode(); t += (char) (i * 1777 + 40); } System.out.println(c);
        StringBuilder ws = new StringBuilder(); for (int i = 0; i < 65536; i++) if (Character.isWhitespace((char) i)) ws.append(Integer.toHexString(i)).append(' '); System.out.println(ws);
    }
}
