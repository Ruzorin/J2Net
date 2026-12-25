import java.lang.invoke.*;
import java.lang.reflect.*;
import java.util.*;

/** what needs code generation at run time: works with a JIT, names the reason under native AOT */
public class AotLimits {
    interface Greeter { String greet(String n); }
    static class Base { public String name() { return "base"; } }
    static class Derived extends Base { @Override public String name() { return "derived"; } static MethodHandle sup() throws Exception { return MethodHandles.lookup().findSpecial(Base.class, "name", MethodType.methodType(String.class), Derived.class); } }
    interface Step { void run() throws Throwable; }
    static void step(String what, Step s) { try { s.run(); } catch (Throwable t) { System.out.println(what + ": " + t); } }
    public static void main(String[] args) {
        step("proxy", () -> { Greeter g = (Greeter) Proxy.newProxyInstance(AotLimits.class.getClassLoader(), new Class<?>[] {Greeter.class}, (p, m, a) -> m.getName() + " " + a[0]); System.out.println(g.greet("Ada")); });
        step("super handle", () -> System.out.println((String) Derived.sup().invoke(new Derived())));
        step("reflection", () -> System.out.println(Derived.class.getMethod("name").invoke(new Derived())));
        step("missing class", () -> Class.forName("no.such.Plugin"));
        step("lambda", () -> { List<String> l = new ArrayList<>(List.of("b", "a")); l.sort(Comparator.naturalOrder()); System.out.println(l); });
    }
}
