package j2net.conformance;

import java.util.*;
import java.util.function.*;

/** Default and static methods of java.util.function: results, short-circuiting, order, null checks. */
public class FuncCheck {
    static final StringBuilder sb = new StringBuilder();
    static void p(Object o) { sb.append(o).append('\n'); }
    static boolean t(String n, boolean v) { sb.append(n); return v; }
    static void npe(Runnable r) { try { r.run(); p("no exception"); } catch (NullPointerException e) { p("NPE"); } }

    public static String run() {
        IntUnaryOperator a = x -> x + 3, b = x -> x * 2;
        p(a.andThen(b).applyAsInt(5) + " " + a.compose(b).applyAsInt(5) + " " + IntUnaryOperator.identity().applyAsInt(9));
        LongUnaryOperator la = x -> x + 3, lb = x -> x * 2; p(la.andThen(lb).applyAsLong(5) + " " + la.compose(lb).applyAsLong(5) + " " + LongUnaryOperator.identity().applyAsLong(9));
        DoubleUnaryOperator da = x -> x + .5, db = x -> x * 2; p(da.andThen(db).applyAsDouble(5) + " " + da.compose(db).applyAsDouble(5) + " " + DoubleUnaryOperator.identity().applyAsDouble(9));
        IntPredicate i1 = v -> t("1", v > 0), i2 = v -> t("2", v > 5); p(i1.and(i2).test(-1)); p(i1.or(i2).test(3)); p(i1.negate().or(i2).test(9));
        LongPredicate l1 = v -> t("1", v > 0), l2 = v -> t("2", v > 5); p(l1.and(l2).test(-1)); p(l1.or(l2).test(3)); p(l1.negate().or(l2).test(9));
        DoublePredicate d1 = v -> t("1", v > 0), d2 = v -> t("2", v > 5); p(d1.and(d2).test(-1)); p(d1.or(d2).test(3)); p(d1.negate().or(d2).test(9));
        BiPredicate<String, Integer> b1 = (s, n) -> t("1", s.length() > n), b2 = (s, n) -> t("2", n == 0); p(b1.and(b2).test("ab", 5)); p(b1.or(b2).test("ab", 1)); p(b1.negate().test("ab", 1));
        IntConsumer ic = v -> sb.append("c").append(v); ic.andThen(v -> sb.append("d").append(v)).accept(4);
        LongConsumer lc = v -> sb.append("c").append(v); lc.andThen(v -> sb.append("d").append(v)).accept(4);
        DoubleConsumer dc = v -> sb.append("c").append(v); dc.andThen(v -> sb.append("d").append(v)).accept(4);
        BiConsumer<String, String> bc = (x, y) -> sb.append(x + y); bc.andThen((x, y) -> sb.append(y + x)).accept("p", "q"); p("");
        BiFunction<Integer, Integer, Integer> bf = Integer::sum; p(bf.andThen(v -> "r" + v).apply(1, 2));
        BinaryOperator<String> mn = BinaryOperator.minBy(Comparator.comparing(String::length)), mx = BinaryOperator.maxBy(Comparator.comparing(String::length));
        p(mn.apply("aa", "bb") + mx.apply("aa", "bb") + mn.apply("aaa", "b") + mx.apply("aaa", "b") + mn.andThen(String::length).apply("aaa", "b"));
        npe(() -> a.andThen(null)); npe(() -> i1.and(null)); npe(() -> bc.andThen(null)); npe(() -> bf.andThen(null)); npe(() -> BinaryOperator.minBy(null)); npe(() -> dc.andThen(null)); npe(() -> b1.or(null));
        return sb.toString();
    }
    public static void main(String[] args) { System.out.print(run()); }
}
