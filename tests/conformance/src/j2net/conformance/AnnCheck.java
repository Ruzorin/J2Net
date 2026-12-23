package j2net.conformance;

import java.lang.annotation.*;
import java.util.*;

/** Run-time annotations: defaults, all member types, inheritance, containers, equals/hashCode/toString; super.equals at Object. */
public class AnnCheck {
    enum Color { RED, GREEN }
    @Retention(RetentionPolicy.RUNTIME) @interface Inner { int value(); }
    @Retention(RetentionPolicy.RUNTIME) @interface All {
        int i() default 7; long l() default 5L; double d() default 1.5; float f() default 2f; char c() default '\''; byte b() default 1; short s() default 3; boolean z() default true;
        String str() default "a\"b\n"; Class<?> cls() default String.class; Color e() default Color.RED; Inner in() default @Inner(9);
        int[] is() default {1, 2}; String[] ss() default {}; Class<?>[] cs() default {int.class, int[].class, Map.class}; Color[] es() default {Color.GREEN}; Inner[] ins() default {@Inner(1), @Inner(2)};
    }
    @Retention(RetentionPolicy.RUNTIME) @interface Name { String value(); }
    @Retention(RetentionPolicy.CLASS) @interface Hidden { }
    @Name("base") @Hidden static class Base { }
    static class Sub extends Base { @Name("f") int x; @All(i = 1, ss = {"p", "q"}) public void m() { } @Deprecated public void old() { } }

    static class Id {
        @Override public boolean equals(Object o) { return super.equals(o); }
        @Override public int hashCode() { return super.hashCode() * 0 + 5; }
        @Override public String toString() { return "Id:" + super.toString(); }
    }

    public static String run() {
        StringBuilder sb = new StringBuilder();
        try {
            All a = Sub.class.getMethod("m").getAnnotation(All.class);
            for (Object o : new Object[] {a.i(), a.l(), a.d(), a.f(), a.c(), a.b(), a.s(), a.z(), a.str(), a.cls(), a.e(), a.in().value(), Arrays.toString(a.is()), Arrays.toString(a.ss()), Arrays.toString(a.cs()), Arrays.toString(a.es()), a.ins()[1]})
                sb.append(o).append('\n');
            sb.append(a.annotationType()).append(' ').append(a.in()).append('\n');
            Annotation n = Base.class.getAnnotations()[0];
            sb.append(Base.class.getAnnotations().length).append(n).append(n.hashCode()).append(n.equals(Base.class.getAnnotation(Name.class))).append('\n');
            sb.append(Sub.class.isAnnotationPresent(Name.class)).append(Sub.class.getDeclaredField("x").getAnnotation(Name.class).value()).append(Name.class.isAnnotation()).append('\n');
            sb.append(Sub.class.getMethod("old").isAnnotationPresent(Deprecated.class)).append(Sub.class.getMethod("m").getDeclaredAnnotations().length).append('\n');
            int[] arr = a.is(); arr[0] = 99; sb.append(a.is()[0]).append('\n');
        } catch (ReflectiveOperationException e) { sb.append(e).append('\n'); }
        Id x = new Id(), y = new Id();
        sb.append(x.equals(y)).append(x.equals(x)).append(x.equals(null)).append(x.hashCode()).append(x).append('\n');
        return sb.toString();
    }
    public static void main(String[] args) { System.out.print(run()); }
}
