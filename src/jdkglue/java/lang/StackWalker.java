// J2Net's own StackWalker for full JDK mode, on the .NET stack trace (no line numbers, inlined methods are missing).
package java.lang;
import java.util.*;
import java.util.function.*;
import java.util.stream.Stream;
public final class StackWalker {
    public interface StackFrame {
        String getClassName(); String getMethodName(); Class<?> getDeclaringClass();
        default java.lang.invoke.MethodType getMethodType() { throw new UnsupportedOperationException(); }
        default String getDescriptor() { throw new UnsupportedOperationException(); }
        int getByteCodeIndex(); String getFileName(); int getLineNumber(); boolean isNativeMethod(); StackTraceElement toStackTraceElement();
    }
    public enum Option { RETAIN_CLASS_REFERENCE, DROP_METHOD_INFO, SHOW_REFLECT_FRAMES, SHOW_HIDDEN_FRAMES }
    private record Frame(StackTraceElement e, Class<?> c) implements StackFrame {
        public String getClassName() { return e.getClassName(); } public String getMethodName() { return e.getMethodName(); } public Class<?> getDeclaringClass() { return c; }
        public int getByteCodeIndex() { return -1; } public String getFileName() { return null; } public int getLineNumber() { return -1; } public boolean isNativeMethod() { return false; }
        public StackTraceElement toStackTraceElement() { return e; } @Override public String toString() { return e.toString(); }
    }
    private static final StackWalker I = new StackWalker();
    private StackWalker() { }
    public static StackWalker getInstance() { return I; }
    public static StackWalker getInstance(Option o) { return I; }
    public static StackWalker getInstance(Set<Option> o) { return I; }
    public static StackWalker getInstance(Set<Option> o, int depth) { return I; }
    private static native Object[] frames0();   // StackTraceElement, Class, ... of the callers of this class
    private static List<StackFrame> frames() { Object[] f = frames0(); List<StackFrame> l = new ArrayList<>(); for (int i = 0; i < f.length; i += 2) l.add(new Frame((StackTraceElement) f[i], (Class<?>) f[i + 1])); return l; }
    public <T> T walk(Function<? super Stream<StackFrame>, ? extends T> f) { return f.apply(frames().stream()); }
    public void forEach(Consumer<? super StackFrame> a) { frames().forEach(a); }
    public Class<?> getCallerClass() { List<StackFrame> l = frames(); if (l.size() < 2) throw new IllegalCallerException("no caller frame"); return l.get(1).getDeclaringClass(); }
}
