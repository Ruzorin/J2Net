// Default and static methods of the java.util.function interfaces (Javadoc contracts).
using J2Net;

namespace java.util.function
{
    public partial interface IntConsumer { IntConsumer andThen(IntConsumer after) { Rt.Nn(after); return new Rt.Fns.IntC(v => { accept(v); after.accept(v); }); } }
    public partial interface IntPredicate
    {
        IntPredicate and(IntPredicate other) { Rt.Nn(other); return new Rt.Fns.IntP(v => test(v) && other.test(v)); }
        IntPredicate or(IntPredicate other) { Rt.Nn(other); return new Rt.Fns.IntP(v => test(v) || other.test(v)); }
        IntPredicate negate() => new Rt.Fns.IntP(v => !test(v));
    }
    public partial interface IntUnaryOperator
    {
        IntUnaryOperator andThen(IntUnaryOperator after) { Rt.Nn(after); return new Rt.Fns.IntU(v => after.applyAsInt(applyAsInt(v))); }
        IntUnaryOperator compose(IntUnaryOperator before) { Rt.Nn(before); return new Rt.Fns.IntU(v => applyAsInt(before.applyAsInt(v))); }
        static IntUnaryOperator identity() => new Rt.Fns.IntU(v => v);
    }
    public partial interface LongConsumer { LongConsumer andThen(LongConsumer after) { Rt.Nn(after); return new Rt.Fns.LongC(v => { accept(v); after.accept(v); }); } }
    public partial interface LongPredicate
    {
        LongPredicate and(LongPredicate other) { Rt.Nn(other); return new Rt.Fns.LongP(v => test(v) && other.test(v)); }
        LongPredicate or(LongPredicate other) { Rt.Nn(other); return new Rt.Fns.LongP(v => test(v) || other.test(v)); }
        LongPredicate negate() => new Rt.Fns.LongP(v => !test(v));
    }
    public partial interface LongUnaryOperator
    {
        LongUnaryOperator andThen(LongUnaryOperator after) { Rt.Nn(after); return new Rt.Fns.LongU(v => after.applyAsLong(applyAsLong(v))); }
        LongUnaryOperator compose(LongUnaryOperator before) { Rt.Nn(before); return new Rt.Fns.LongU(v => applyAsLong(before.applyAsLong(v))); }
        static LongUnaryOperator identity() => new Rt.Fns.LongU(v => v);
    }
    public partial interface DoubleConsumer { DoubleConsumer andThen(DoubleConsumer after) { Rt.Nn(after); return new Rt.Fns.DoubleC(v => { accept(v); after.accept(v); }); } }
    public partial interface DoublePredicate
    {
        DoublePredicate and(DoublePredicate other) { Rt.Nn(other); return new Rt.Fns.DoubleP(v => test(v) && other.test(v)); }
        DoublePredicate or(DoublePredicate other) { Rt.Nn(other); return new Rt.Fns.DoubleP(v => test(v) || other.test(v)); }
        DoublePredicate negate() => new Rt.Fns.DoubleP(v => !test(v));
    }
    public partial interface DoubleUnaryOperator
    {
        DoubleUnaryOperator andThen(DoubleUnaryOperator after) { Rt.Nn(after); return new Rt.Fns.DoubleU(v => after.applyAsDouble(applyAsDouble(v))); }
        DoubleUnaryOperator compose(DoubleUnaryOperator before) { Rt.Nn(before); return new Rt.Fns.DoubleU(v => applyAsDouble(before.applyAsDouble(v))); }
        static DoubleUnaryOperator identity() => new Rt.Fns.DoubleU(v => v);
    }
    public partial interface BiConsumer { BiConsumer andThen(BiConsumer after) { Rt.Nn(after); return new Rt.Fns.BiC((a, b) => { accept(a, b); after.accept(a, b); }); } }
    public partial interface BiFunction { BiFunction andThen(Function after) { Rt.Nn(after); return new Rt.Fns.BiF((a, b) => after.apply(apply(a, b))); } }
    public partial interface BiPredicate
    {
        BiPredicate and(BiPredicate other) { Rt.Nn(other); return new Rt.Fns.BiP((a, b) => test(a, b) && other.test(a, b)); }
        BiPredicate or(BiPredicate other) { Rt.Nn(other); return new Rt.Fns.BiP((a, b) => test(a, b) || other.test(a, b)); }
        BiPredicate negate() => new Rt.Fns.BiP((a, b) => !test(a, b));
    }
    public partial interface BinaryOperator
    {
        static BinaryOperator minBy(java.util.Comparator c) { Rt.Nn(c); return new Rt.Fns.BiO((a, b) => c.compare(a, b) <= 0 ? a : b); }
        static BinaryOperator maxBy(java.util.Comparator c) { Rt.Nn(c); return new Rt.Fns.BiO((a, b) => c.compare(a, b) >= 0 ? a : b); }
    }
}

namespace J2Net
{
    using java.util.function;
    public static partial class Rt
    {
        /// functional interfaces on delegates
        public static class Fns
        {
            public sealed class IntC(Action<int> f) : IntConsumer { public void accept(int v) => f(v); }
            public sealed class IntP(Func<int, bool> f) : IntPredicate { public bool test(int v) => f(v); }
            public sealed class IntU(Func<int, int> f) : IntUnaryOperator { public int applyAsInt(int v) => f(v); }
            public sealed class LongC(Action<long> f) : LongConsumer { public void accept(long v) => f(v); }
            public sealed class LongP(Func<long, bool> f) : LongPredicate { public bool test(long v) => f(v); }
            public sealed class LongU(Func<long, long> f) : LongUnaryOperator { public long applyAsLong(long v) => f(v); }
            public sealed class DoubleC(Action<double> f) : DoubleConsumer { public void accept(double v) => f(v); }
            public sealed class DoubleP(Func<double, bool> f) : DoublePredicate { public bool test(double v) => f(v); }
            public sealed class DoubleU(Func<double, double> f) : DoubleUnaryOperator { public double applyAsDouble(double v) => f(v); }
            public sealed class BiC(Action<object?, object?> f) : BiConsumer { public void accept(object? a, object? b) => f(a, b); }
            public sealed class BiF(Func<object?, object?, object?> f) : BiFunction { public object? apply(object? a, object? b) => f(a, b); }
            public sealed class BiO(Func<object?, object?, object?> f) : BinaryOperator { public object? apply(object? a, object? b) => f(a, b); }
            public sealed class BiP(Func<object?, object?, bool> f) : BiPredicate { public bool test(object? a, object? b) => f(a, b); }
        }
    }
}
