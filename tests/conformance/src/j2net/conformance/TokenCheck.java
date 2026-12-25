package j2net.conformance;

import java.util.*;

/** StringTokenizer and Enumeration */
public class TokenCheck {
    static String esc(Object o) { StringBuilder b = new StringBuilder(); for (char c : String.valueOf(o).toCharArray()) b.append(c >= 32 && c < 127 ? "" + c : "<" + Integer.toHexString(c) + ">"); return b.toString(); }
    static void all(String name, StringTokenizer t) {
        StringBuilder b = new StringBuilder(name + ": " + t.countTokens());
        while (t.hasMoreTokens()) { b.append(" [").append(esc(t.nextToken())).append("] ").append(t.countTokens()); if (b.length() > 400) break; }
        System.out.println(b);
        try { t.nextToken(); } catch (NoSuchElementException e) { System.out.println("  end: " + e.getMessage()); }
    }
    static class Count implements Enumeration<Integer> { int n; public boolean hasMoreElements() { return n < 4; } public Integer nextElement() { return n++; } }
    public static void main(String[] args) {
        all("plain", new StringTokenizer(" a bc\td\n\ne\ff\rg "));
        all("empty", new StringTokenizer(""));
        all("only delimiters", new StringTokenizer(" \t "));
        all("comma", new StringTokenizer("a,b,,c", ","));
        all("returned", new StringTokenizer("a+b*(c-12)", "+-*()", true));
        all("returned empty", new StringTokenizer(",,", ",", true));
        all("no delimiter", new StringTokenizer("a b", ""));
        all("surrogates", new StringTokenizer("x\uD83D\uDE00y\uD83D\uDE01z\uD83Dq", "\uD83D\uDE00", true));
        all("half", new StringTokenizer("x\uD83D\uDE00y\uDE00z", "\uDE00", true));
        StringTokenizer t = new StringTokenizer("k=v;w=x y");
        System.out.println(t.nextToken("=") + "|" + t.nextToken(";") + "|" + t.nextToken("= ") + "|" + t.nextToken() + "|" + t.nextToken());
        for (String[] p : new String[][] {{null, ","}, {"a", null}})
            try { StringTokenizer n = new StringTokenizer(p[0], p[1]); System.out.println("made"); n.hasMoreTokens(); } catch (NullPointerException e) { System.out.println("NPE"); }
        Enumeration<Object> e = new StringTokenizer("one two"); while (e.hasMoreElements()) System.out.println(e.nextElement());
        Iterator<Integer> it = new Count().asIterator(); int s = 0; while (it.hasNext()) s = s * 10 + it.next(); System.out.println(s);
        try { it.remove(); } catch (UnsupportedOperationException x) { System.out.println(x.getMessage()); }
        Random r = new Random(5); long h = 0;
        for (int i = 0; i < 20000; i++) {
            StringBuilder b = new StringBuilder(); int n = r.nextInt(12); for (int k = 0; k < n; k++) b.append("ab,; ".charAt(r.nextInt(5)));
            StringTokenizer q = new StringTokenizer(b.toString(), ",; ".substring(r.nextInt(3)), r.nextBoolean());
            h = h * 31 + q.countTokens(); try { while (q.hasMoreTokens()) h = h * 31 + (r.nextInt(5) == 0 ? q.nextToken(",") : q.nextToken()).hashCode(); } catch (NoSuchElementException x) { h++; }
        }
        System.out.println(h);
    }
}
