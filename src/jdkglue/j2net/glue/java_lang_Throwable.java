package j2net.glue;
import java.io.*;
import java.util.*;
public final class java_lang_Throwable {
    public static void printStackTrace(Throwable t) { print(t, System.err::println); }
    public static void printStackTrace(Throwable t, PrintStream s) { print(t, s::println); }
    public static void printStackTrace(Throwable t, PrintWriter s) { print(t, s::println); }
    static void print(Throwable t, java.util.function.Consumer<Object> o) {
        Set<Throwable> seen = Collections.newSetFromMap(new IdentityHashMap<>()); seen.add(t);
        o.accept(t); for (StackTraceElement e : t.getStackTrace()) o.accept("\tat " + e);
        for (Throwable x : t.getSuppressed()) o.accept("\tSuppressed: " + x);
        for (Throwable c = t.getCause(); c != null && seen.add(c); c = c.getCause()) { o.accept("Caused by: " + c); for (StackTraceElement e : c.getStackTrace()) o.accept("\tat " + e); }
    }
}
