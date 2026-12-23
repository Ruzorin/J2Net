package j2net.conformance;

/** A missing member of a class the shim maps statically (java/lang/Math) is a NoSuchMethodError /
 *  NoSuchFieldError at the call site, like the JVM, not NoClassDefFoundError: java/lang/Math. Compiled against a patched
 *  Math (src_miss/patch); the JVM and the translator both run it against the real Math. */
public final class MissCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }
    static String err(Throwable t) { return t.getClass().getName() + ": " + t.getMessage(); }
    public static void main(String[] a) { System.out.print(run()); }
    public static String run() {
        try { line("m " + Math.j2netGone(3)); } catch (LinkageError e) { line("m " + err(e)); }
        try { line("d " + Math.j2netGoneD(1.5, 2L)); } catch (LinkageError e) { line("d " + err(e)); }
        try { line("f " + Math.J2NET_GONE_FIELD); } catch (LinkageError e) { line("f " + err(e)); }
        boolean never = OUT.length() < 0;
        if (never) line("untaken " + Math.j2netGone(1));
        line("kept " + Math.max(2, 7) + " " + Math.abs(-4) + " " + Math.floorMod(-7, 3));
        return OUT.toString();
    }
}
