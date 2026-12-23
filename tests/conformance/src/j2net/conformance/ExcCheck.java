package j2net.conformance;

import java.util.ArrayList;
import java.util.List;

/** try/catch/finally, exception hierarchy, multi-catch, try-with-resources, faulting ops. */
public final class ExcCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    static class AppException extends Exception {
        final int code;
        AppException(String m, int code) { super(m); this.code = code; }
        AppException(String m, Throwable cause) { super(m, cause); this.code = -1; }
    }
    static final class FatalAppException extends RuntimeException {
        FatalAppException(String m) { super(m); }
        @Override public String getMessage() { return "fatal:" + super.getMessage(); }
    }

    static final class Res implements AutoCloseable {
        final String name; final boolean failClose;
        Res(String name, boolean failClose) { this.name = name; this.failClose = failClose; line("open " + name); }
        @Override public void close() throws Exception {
            line("close " + name);
            if (failClose) throw new IllegalStateException("close failed " + name);
        }
    }

    static String cls(Throwable t) { return t.getClass().getName(); }

    static int fault(int kind) {
        int[] arr = new int[3];
        Object o = "str";
        String s = null;
        switch (kind) {
            case 0: return 10 / (kind);                 // ArithmeticException
            case 1: return arr[kind + 4];               // AIOOBE
            case 2: return ((Integer) o);               // ClassCastException
            case 3: return s.length();                  // NPE
            case 4: return new int[kind - 10].length;   // NegativeArraySizeException
            case 5: return Integer.parseInt("12x");     // NumberFormatException
            case 6: { Object[] oa = new String[1]; oa[0] = 1; return 0; }   // ArrayStoreException
            case 7: return (int) (10L % (long) (kind - 7));   // long % 0
            case 8: throw new IllegalArgumentException("bad arg");
            case 9: throw new IllegalStateException();
            case 10: { int[] n = null; return n.length; }
            case 11: { int[] n = null; return n[0]; }
            case 12: { String[] sa = new String[2]; return sa[-1].length(); }
            case 13: { char c = "abc".charAt(5); return c; }
            case 14: return new ArrayList<String>().get(0).length();
            case 15: { Object x = null; return x.hashCode(); }
            default: return kind;
        }
    }

    static String probe(int kind) {
        try {
            return "ok " + fault(kind);
        } catch (ArithmeticException | ArrayIndexOutOfBoundsException e) {
            return "multi " + e;
        } catch (NullPointerException e) {
            return "npe " + cls(e);
        } catch (ClassCastException e) {
            return "cce " + cls(e);
        } catch (IllegalArgumentException e) {
            return "iae " + e + " isNFE=" + (e instanceof NumberFormatException);
        } catch (RuntimeException e) {
            return "rte " + cls(e) + " msg=" + e.getMessage();
        } finally {
            OUT.append("[f").append(kind).append(']');
        }
    }

    static int finallyOverride() {
        int x = 1;
        try { x = 2; return x; } finally { x = 3; line("finally sees " + x); }
    }

    @SuppressWarnings("finally")
    static int finallyReturn() {
        try { throw new RuntimeException("lost"); } finally { return 42; }
    }

    static String nested(int depth) {
        StringBuilder sb = new StringBuilder();
        try {
            sb.append("a");
            try {
                sb.append("b");
                if (depth == 1) throw new AppException("inner", 7);
                if (depth == 2) throw new FatalAppException("boom");
                sb.append("c");
            } catch (AppException e) {
                sb.append("[inner ").append(e.getMessage()).append(" code ").append(e.code).append(']');
                if (depth == 1) throw new RuntimeException("rethrown", e);
            } finally {
                sb.append("F1");
            }
            sb.append("d");
        } catch (RuntimeException e) {
            sb.append("[outer ").append(e.getMessage()).append(" cause ").append(e.getCause()).append(']');
        } finally {
            sb.append("F2");
        }
        return sb.toString();
    }

    static String twr(int mode) {
        StringBuilder sb = new StringBuilder();
        try (Res a = new Res("A" + mode, mode == 2); Res b = new Res("B" + mode, mode >= 1)) {
            line("body " + a.name + b.name);
            if (mode == 3) throw new AppException("body failed", 3);
            sb.append("done");
        } catch (Exception e) {
            sb.append("caught ").append(e);
            for (Throwable s : e.getSuppressed()) sb.append(" suppressed ").append(s);
        }
        return sb.toString();
    }

    static int loopWithCatch() {
        int ok = 0, bad = 0;
        String[] in = { "1", "x", "3", "", "-7", "2147483648", "0x10", "+5" };
        for (String s : in) {
            try { ok += Integer.parseInt(s); }
            catch (NumberFormatException e) { bad++; line("nfe " + e.getMessage()); }
        }
        return ok * 100 + bad;
    }

    static Object lock = new Object();
    static int syncCounter;
    static void syncThrow() {
        synchronized (lock) {
            syncCounter++;
            if (syncCounter == 2) throw new UnsupportedOperationException("in sync");
        }
    }

    static String throwableApi() {
        Throwable t = new Exception();
        Throwable u = new RuntimeException((String) null);
        Throwable v = new IllegalStateException("");
        Throwable w = new Exception(new ArithmeticException("root"));
        Throwable x = new Error("err");
        Throwable y = new RuntimeException("m", null);
        Throwable z = new Throwable("plain");
        z.initCause(new IllegalArgumentException("c"));
        return t + "|" + t.getMessage() + "|" + u + "|" + v + "|" + w + "|" + w.getMessage() + "|" + w.getCause() + "|" + x + "|" + y + "|" + y.getCause() + "|" + z + "|" + z.getCause()
            + "|" + t.getLocalizedMessage() + "|" + (x instanceof Exception) + "|" + (x instanceof Error) + "|" + new AssertionError("ae") + "|" + new FatalAppException("q");
    }

    static String stackDepth(int n) {
        try {
            if (n > 0) return stackDepth(n - 1);
            throw new AppException("deep", n);
        } catch (AppException e) {
            return "deep " + e.getMessage() + " " + e.code;
        }
    }

    static String catchInLambda() {
        List<String> res = new ArrayList<>();
        Runnable r = () -> {
            try { res.add("x" + (1 / (res.size() - res.size()))); }
            catch (ArithmeticException e) { res.add("lambda caught " + e.getMessage()); }
        };
        r.run();
        return res.toString();
    }

    static int depth;
    static void recurse() { depth++; recurse(); }

    static final String CONST_X = "q";
    static final class Bad { static final int V; static { V = Integer.parseInt("x" + CONST_X); } }

    static String loopFinally() {
        StringBuilder sb = new StringBuilder();
        outer:
        for (int i = 0; i < 6; i++) {
            try {
                if (i == 1) continue;
                if (i == 4) break outer;
                sb.append(i);
            } finally {
                sb.append('f');
            }
        }
        return sb.toString();
    }

    static final class Ctor {
        final String v;
        Ctor(String s) {
            String t;
            try { t = "len" + s.length(); } catch (NullPointerException e) { t = "null"; } finally { line("ctor finally " + s); }
            v = t;
        }
    }

    static String shimExceptions() {
        StringBuilder sb = new StringBuilder();
        try { new ArrayList<String>().iterator().next(); } catch (java.util.NoSuchElementException e) { sb.append("nse;"); }
        java.util.Map<String, Integer> m = new java.util.HashMap<>();
        m.put("a", 1); m.put("b", 2);
        try { for (String k : m.keySet()) m.put(k + "x", 3); } catch (java.util.ConcurrentModificationException e) { sb.append("cme ").append(e.getMessage()).append(';'); }
        try { List.of(1, 2).add(3); } catch (UnsupportedOperationException e) { sb.append("uoe ").append(e.getMessage()).append(';'); }
        try { java.util.Objects.requireNonNull(null, "must not be null"); } catch (NullPointerException e) { sb.append("npe ").append(e.getMessage()).append(';'); }
        try { "abc".substring(2, 1); } catch (StringIndexOutOfBoundsException e) { sb.append(e.getMessage()).append(';'); }
        try { Long.parseLong("9223372036854775808"); } catch (NumberFormatException e) { sb.append(e.getMessage()).append(';'); }
        try { Object o = List.of("x"); Integer i = (Integer) o; sb.append(i); } catch (ClassCastException e) { sb.append("cce;"); }
        try { throw new Error("custom error"); } catch (Throwable t) { sb.append(t).append(';'); }
        return sb.toString();
    }

    static String rethrowChain() {
        try {
            try { throw new IllegalStateException("first"); }
            finally { line("finally runs before outer catch"); }
        } catch (IllegalStateException e) {
            try { throw new RuntimeException("wrapped", e); }
            catch (RuntimeException r) { return r.getMessage() + " <- " + r.getCause().getMessage(); }
        }
    }

    public static String run() {
        for (int k = 0; k <= 16; k++) line("probe " + k + " " + probe(k));
        line("finallyOverride " + finallyOverride());
        line("finallyReturn " + finallyReturn());
        for (int d = 0; d <= 2; d++) line("nested " + d + " " + nested(d));
        for (int m = 0; m <= 3; m++) line("twr " + m + " " + twr(m));
        line("loopWithCatch " + loopWithCatch());
        for (int i = 0; i < 3; i++) {
            try { syncThrow(); line("sync ok " + syncCounter); }
            catch (UnsupportedOperationException e) { line("sync caught " + e.getMessage()); }
        }
        line("api " + throwableApi());
        line(stackDepth(50));
        line(catchInLambda());
        try { throw new FatalAppException("direct"); } catch (FatalAppException e) { line("custom " + e.getMessage() + " " + e); }
        try {
            try { Object o = null; o.toString(); }
            finally { line("finally before propagate"); }
        } catch (Throwable t) { line("propagated " + cls(t)); }
        try { recurse(); } catch (StackOverflowError e) { line("soe caught " + (depth > 500)); }
        try { line("bad " + Bad.V); } catch (ExceptionInInitializerError e) { line("eiie cause " + e.getCause() + " msg " + e.getMessage()); }
        line("loopFinally " + loopFinally());
        line("ctor " + new Ctor("abcd").v + " " + new Ctor(null).v);
        line("shim " + shimExceptions());
        line("rethrow " + rethrowChain());
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
