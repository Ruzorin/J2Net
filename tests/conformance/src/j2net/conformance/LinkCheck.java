package j2net.conformance;

import java.util.function.Supplier;

/** Lazy linking: members/classes missing at run time throw LinkageErrors at the call site only, as on the JVM. */
public final class LinkCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    static String probe(int k) {
        try {
            switch (k) {
                case 0: return "kept " + Gone.keptStatic();
                case 1: return "static " + Gone.removedStatic();
                case 2: return "field " + new Gone().removedField;
                case 3: return "virtual " + new Gone().removedVirtual(1, "x");
                case 4: return "ctor " + new Gone(5L);
                case 5: return "class " + GoneClass.f();
                case 6: { Supplier<String> s = new Gone()::toString; Supplier<Integer> r = Gone::removedStatic; return "lambda " + r.get(); }
                case 7: { Object o = "s"; return "cast " + (o instanceof GoneClass); }
                default: return "unreached branch " + (k > 100 ? Gone.removedStatic() : 0);
            }
        } catch (LinkageError e) {
            return e.getClass().getSimpleName() + ": " + e.getMessage();
        }
    }

    public static String run() {
        for (int k = 0; k <= 8; k++) line(k + " " + probe(k));
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
