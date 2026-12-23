package j2net.conformance;

import java.lang.reflect.*;
import java.util.*;

/** Reflection shim conformance: Class.forName, getMethod/getDeclaredMethod/getDeclaredField, Method.invoke, Field get/set,
 *  setAccessible, Constructor.newInstance over translated classes and JDK classes. */
public class ReflCheck {
    public static class Target {
        public static int sCount = 3;
        private static final String SECRET = "s3cr3t";
        public int x = 7;
        private String name = "t";
        protected long big = 1L << 40;
        public final double fin = 2.5;
        public Integer boxed = 1000;
        Target() {}
        public Target(int x) { this.x = x; }
        private Target(String name, int x) { this.name = name; this.x = x; }
        public int add(int a, int b) { return a + b + x; }
        public long widen(long v) { return v * 2; }
        public String greet(String who) { return "hi " + who + " from " + name; }
        private String hidden(int n) { return name.repeat(n); }
        public static String stat(String a, Object b) { return a + ":" + b; }
        public void boom(String m) { throw new IllegalStateException(m); }
        public Integer box(int v) { return v; }
        public boolean flag(char c) { return c == 'y'; }
        public int[] arr(int[] in) { return new int[] { in.length, in[0] }; }
        public void varargs(String... s) { sCount += s.length; }
        public String over(Object o) { return "obj"; }
        public String over(String s) { return "str"; }
        @Override public String toString() { return "Target[" + x + "," + name + "]"; }
    }
    public interface Shape { double area(); default String kind() { return "shape"; } }
    public static final class Sq implements Shape { final double s; public Sq(double s) { this.s = s; } public double area() { return s * s; } }
    public static class Sub extends Target { public Sub() { super(9); } @Override public int add(int a, int b) { return 100 + a + b; } }

    static String ex(Throwable t) { return t.getClass().getName() + ": " + t.getMessage(); }

    public static String run() {
        StringBuilder sb = new StringBuilder();
        try {
            Class<?> c = Class.forName("j2net.conformance.ReflCheck$Target");
            sb.append("forName ").append(c.getName()).append(' ').append(c.getSimpleName()).append(' ').append(c == Target.class).append('\n');
            sb.append("mods ").append(Modifier.toString(c.getModifiers())).append(" / ").append(Modifier.toString(Shape.class.getModifiers())).append(" / ").append(Modifier.toString(Sq.class.getModifiers())).append('\n');
            Target t = new Target(5);
            Method add = c.getMethod("add", int.class, int.class);
            sb.append("add ").append(add.invoke(t, 2, 3)).append(' ').append(add.getReturnType()).append(' ').append(add.getParameterCount()).append(' ').append(Modifier.toString(add.getModifiers())).append('\n');
            sb.append("add.toString ").append(add).append('\n');
            sb.append("widen ").append(c.getMethod("widen", long.class).invoke(t, 21)).append('\n');
            sb.append("greet ").append(c.getMethod("greet", String.class).invoke(t, "bob")).append('\n');
            sb.append("stat ").append(c.getMethod("stat", String.class, Object.class).invoke(null, "k", 42)).append('\n');
            Object b1 = c.getMethod("box", int.class).invoke(t, 100), b2 = c.getMethod("box", int.class).invoke(t, 100);
            sb.append("box ").append(b1).append(' ').append(b1 == b2).append(' ').append(b1.getClass().getName()).append('\n');
            sb.append("flag ").append(c.getMethod("flag", char.class).invoke(t, 'y')).append('\n');
            int[] ar = (int[]) c.getMethod("arr", int[].class).invoke(t, (Object) new int[] { 9, 8, 7 });
            sb.append("arr ").append(Arrays.toString(ar)).append('\n');
            c.getMethod("varargs", String[].class).invoke(t, (Object) new String[] { "a", "b" });
            sb.append("varargs sCount ").append(Target.sCount).append('\n');
            sb.append("over ").append(c.getMethod("over", Object.class).invoke(t, "x")).append(' ').append(c.getMethod("over", String.class).invoke(t, "x")).append('\n');
            // private method: getMethod fails, getDeclaredMethod works (same nest: no setAccessible needed)
            try { c.getMethod("hidden", int.class); sb.append("hidden via getMethod?!\n"); } catch (NoSuchMethodException e) { sb.append("getMethod hidden: ").append(ex(e)).append('\n'); }
            Method hid = c.getDeclaredMethod("hidden", int.class);
            hid.setAccessible(true);
            sb.append("hidden ").append(hid.invoke(t, 3)).append(' ').append(Modifier.toString(hid.getModifiers())).append('\n');
            try { c.getMethod("add", int.class); } catch (NoSuchMethodException e) { sb.append("nsme ").append(ex(e)).append('\n'); }
            try { c.getMethod("nope"); } catch (NoSuchMethodException e) { sb.append("nsme ").append(ex(e)).append('\n'); }
            // invocation errors
            try { c.getMethod("boom", String.class).invoke(t, "bad"); } catch (InvocationTargetException e) { sb.append("ite ").append(ex(e.getCause())).append(' ').append(e.getTargetException() == e.getCause()).append(' ').append(e.getMessage()).append('\n'); }
            try { add.invoke(t, 1); } catch (IllegalArgumentException e) { sb.append("args ").append(ex(e)).append('\n'); }
            try { add.invoke(t, "a", 2); } catch (IllegalArgumentException e) { sb.append("type ").append(ex(e)).append('\n'); }
            try { add.invoke(null, 1, 2); } catch (NullPointerException e) { sb.append("npe ").append(e.getClass().getName()).append('\n'); }
            try { add.invoke("str", 1, 2); } catch (IllegalArgumentException e) { sb.append("recv ").append(ex(e)).append('\n'); }
            // virtual dispatch through a base-class Method
            sb.append("virtual ").append(add.invoke(new Sub(), 1, 1)).append('\n');
            // interface methods + default
            Method area = Shape.class.getMethod("area"), kind = Shape.class.getMethod("kind");
            sb.append("iface ").append(area.invoke(new Sq(3))).append(' ').append(kind.invoke(new Sq(1))).append(' ').append(kind.isDefault()).append(' ').append(Sq.class.getMethod("kind").getDeclaringClass().getSimpleName()).append('\n');
            // constructors
            Constructor<?> k1 = c.getConstructor(int.class);
            sb.append("ctor ").append(k1.newInstance(11)).append(' ').append(k1.getParameterCount()).append(' ').append(k1).append('\n');
            Constructor<?> k2 = c.getDeclaredConstructor(String.class, int.class);
            k2.setAccessible(true);
            sb.append("ctor2 ").append(k2.newInstance("zz", 4)).append(' ').append(Modifier.toString(k2.getModifiers())).append('\n');
            try { c.getConstructor(String.class, int.class); } catch (NoSuchMethodException e) { sb.append("ctor nsme ").append(ex(e)).append('\n'); }
            sb.append("ctor0 ").append(c.getDeclaredConstructor().newInstance()).append('\n');
            // fields
            Field fx = c.getField("x");
            sb.append("field x ").append(fx.get(t)).append(' ').append(fx.getInt(t)).append(' ').append(fx.getType()).append(' ').append(fx).append('\n');
            fx.set(t, 99); fx.setInt(t, fx.getInt(t) + 1);
            sb.append("field x set ").append(t.x).append(' ').append(fx.getLong(t)).append(' ').append(fx.getDouble(t)).append('\n');
            Field fn = c.getDeclaredField("name");
            fn.setAccessible(true);
            fn.set(t, "renamed");
            sb.append("field name ").append(fn.get(t)).append(' ').append(t).append(' ').append(Modifier.toString(fn.getModifiers())).append('\n');
            Field fb = c.getDeclaredField("big");
            sb.append("field big ").append(fb.get(t)).append(' ').append(fb.getType().getName()).append('\n');
            Field fs = c.getField("sCount");
            fs.set(null, 40);
            sb.append("static ").append(fs.get(null)).append(' ').append(Target.sCount).append(' ').append(Modifier.isStatic(fs.getModifiers())).append('\n');
            Field sec = c.getDeclaredField("SECRET");
            sec.setAccessible(true);
            sb.append("secret ").append(sec.get(null)).append(' ').append(Modifier.toString(sec.getModifiers())).append('\n');
            try { sec.set(null, "x"); } catch (IllegalAccessException e) { sb.append("final static set: ").append(ex(e)).append('\n'); }
            Field ff = c.getField("fin");
            try { ff.set(t, 1.0); } catch (IllegalAccessException e) { sb.append("final set: ").append(ex(e)).append('\n'); }
            try { fx.set(t, "str"); } catch (IllegalArgumentException e) { sb.append("bad set: ").append(ex(e)).append('\n'); }
            Field fbx = c.getField("boxed");
            sb.append("boxed ").append(fbx.get(t)).append(' ').append(fbx.getType().getName()).append('\n');
            try { fbx.set(t, 5L); } catch (IllegalArgumentException e) { sb.append("boxed set long: ").append(ex(e)).append('\n'); }
            try { c.getField("name"); } catch (NoSuchFieldException e) { sb.append("nsfe ").append(ex(e)).append('\n'); }
            try { c.getDeclaredField("zzz"); } catch (NoSuchFieldException e) { sb.append("nsfe ").append(ex(e)).append('\n'); }
            // class objects
            sb.append("prims ").append(int.class.getName()).append(' ').append(int.class.isPrimitive()).append(' ').append(Integer.class.isPrimitive()).append(' ').append(int.class == Integer.TYPE).append(' ').append(Integer.class.getName()).append(' ').append(Integer.valueOf(3).getClass() == Integer.class).append(' ').append(int.class == Integer.class).append('\n');
            sb.append("arrays ").append(int[].class.getName()).append(' ').append(String[].class.getName()).append(' ').append(Class.forName("[I") == int[].class).append('\n');
            try { Class.forName("j2net.conformance.NoSuchThing"); } catch (ClassNotFoundException e) { sb.append("cnfe ").append(ex(e)).append('\n'); }
            try { Class.forName("java.util.NoSuchThing"); } catch (ClassNotFoundException e) { sb.append("cnfe ").append(ex(e)).append('\n'); }
            // a JDK (host-provided) class through reflection: static factory + instance method
            Class<?> alc = Class.forName("java.util.ArrayList");
            Object al = alc.getConstructor().newInstance();
            alc.getMethod("add", Object.class).invoke(al, "x");
            sb.append("host ").append(alc.getSimpleName()).append(' ').append(alc.getMethod("size").invoke(al)).append(' ').append(al).append(' ').append(Modifier.isStatic(alc.getMethod("size").getModifiers())).append('\n');
            // declared member listing (sorted: the JVM order is unspecified)
            List<String> names = new ArrayList<>();
            for (Method dm : c.getDeclaredMethods()) if (!dm.isSynthetic()) names.add(dm.getName() + "/" + dm.getParameterCount());
            Collections.sort(names);
            sb.append("declared ").append(names).append('\n');
            List<String> fns = new ArrayList<>();
            for (Field df : c.getDeclaredFields()) fns.add(df.getName() + ":" + df.getType().getSimpleName());
            Collections.sort(fns);
            sb.append("fields ").append(fns).append('\n');
            sb.append("ctors ").append(c.getDeclaredConstructors().length).append(' ').append(c.getConstructors().length).append('\n');
        } catch (Throwable e) {
            sb.append("UNEXPECTED ").append(ex(e)).append('\n');
        }
        return sb.toString();
    }

    public static void main(String[] a) { System.out.print(run()); }
}
