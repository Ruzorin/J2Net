package j2net.glue;
import java.util.Comparator;
import java.util.function.BinaryOperator;
public final class java_util_function_BinaryOperator {
    public static <T> BinaryOperator<T> minBy(Comparator<? super T> c) { java.util.Objects.requireNonNull(c); return (a, b) -> c.compare(a, b) <= 0 ? a : b; }
    public static <T> BinaryOperator<T> maxBy(Comparator<? super T> c) { java.util.Objects.requireNonNull(c); return (a, b) -> c.compare(a, b) >= 0 ? a : b; }
}
