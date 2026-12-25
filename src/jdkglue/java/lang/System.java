// J2Net's own java.lang.System for full JDK mode (replaces the JDK's class; natives: src/J2Net.Runtime/Natives.cs).
package java.lang;

import java.io.*;
import java.util.*;

public final class System {
    private System() {}
    public static InputStream in;
    public static PrintStream out, err;
    private static Properties props;
    private static Map<String, String> env;
    private static SecurityManager none;

    public static native long currentTimeMillis();
    public static native long nanoTime();
    public static native void arraycopy(Object src, int srcPos, Object dest, int destPos, int length);
    public static native int identityHashCode(Object x);
    static native String prop0(String key);
    static native String[] env0();
    static native byte[] resource0(String module, String path);
    static native void write0(int fd, byte[] b, int off, int len);
    static native void flush0(int fd);
    static native void atExit0(Runnable r);

    static final class Std extends OutputStream {
        final int fd;
        Std(int fd) { this.fd = fd; }
        @Override public void write(int b) { write0(fd, new byte[] {(byte) b}, 0, 1); }
        @Override public void write(byte[] b, int off, int len) { write0(fd, b, off, len); }
        @Override public void flush() { flush0(fd); }
    }

    static {
        props = new Properties();
        for (String k : new String[] {"java.home", "java.version", "user.dir", "user.home", "user.name", "java.io.tmpdir", "file.separator", "path.separator", "line.separator", "os.name", "os.arch", "os.version"}) {
            String v = prop0(k);
            if (v != null) props.setProperty(k, v);
        }
        String ver = props.getProperty("java.version", "25");
        String spec = ver.contains(".") ? ver.substring(0, ver.indexOf('.')) : ver;
        String[] fixed = {"java.specification.version", spec, "java.vm.specification.version", spec, "java.class.version", (Integer.parseInt(spec) + 44) + ".0", "java.vendor", "J2Net", "java.vm.name", "J2Net", "java.vm.vendor", "J2Net",
            "java.vm.version", ver, "java.runtime.version", ver, "java.runtime.name", "J2Net", "java.specification.name", "Java Platform API Specification", "java.specification.vendor", "Oracle Corporation", "java.vm.specification.name", "Java Virtual Machine Specification",
            "java.vm.specification.vendor", "Oracle Corporation", "java.vendor.url", "https://github.com/Ruzorin/J2Net", "java.vendor.url.bug", "https://github.com/Ruzorin/J2Net/issues", "java.class.path", "", "java.library.path", "", "sun.boot.library.path", "",
            "native.encoding", "UTF-8", "file.encoding", "UTF-8", "stdout.encoding", "UTF-8", "stderr.encoding", "UTF-8", "stdin.encoding", "UTF-8", "sun.jnu.encoding", "UTF-8", "user.language", "en", "java.vm.info", "translated", "sun.misc.unsafe.memory.access", "allow", "java.vm.compressedOopsMode", "", "sun.arch.data.model", "64", "sun.cpu.endian", "little", "sun.io.unicode.encoding", "UnicodeLittle"};
        for (int i = 0; i < fixed.length; i += 2) props.setProperty(fixed[i], fixed[i + 1]);
        jdk.internal.misc.VM.saveProperties(props.isEmpty() ? Map.of() : asMap(props));
        out = newPrintStream(new Std(1));
        err = newPrintStream(new Std(2));
        in = new BufferedInputStream(new FileInputStream(FileDescriptor.in));
        jdk.internal.misc.VM.initLevel(4);
        atExit0(() -> { try { Shutdown.shutdown(); } finally { out.flush(); err.flush(); } });
    }
    private static Map<String, String> asMap(Properties p) { Map<String, String> m = new HashMap<>(); for (String k : p.stringPropertyNames()) m.put(k, p.getProperty(k)); return m; }
    private static PrintStream newPrintStream(OutputStream o) { return new PrintStream(new BufferedOutputStream(o, 8192), true, sun.nio.cs.UTF_8.INSTANCE) ; }

    public static void setIn(InputStream s) { in = s; }
    public static void setOut(PrintStream s) { out = s; }
    public static void setErr(PrintStream s) { err = s; }
    public static Console console() { return null; }
    public static java.nio.channels.Channel inheritedChannel() { return null; }
    public static void setSecurityManager(SecurityManager sm) { throw new UnsupportedOperationException("Setting a Security Manager is not supported"); }
    public static SecurityManager getSecurityManager() { return null; }
    public static Properties getProperties() { return props; }
    public static String lineSeparator() { return "\n".equals(prop0("line.separator")) ? "\n" : prop0("line.separator"); }
    public static void setProperties(Properties p) { props = p != null ? p : new Properties(); }
    private static void check(String key) { if (key == null) throw new NullPointerException("key can't be null"); if (key.isEmpty()) throw new IllegalArgumentException("key can't be empty"); }
    public static String getProperty(String key) { check(key); return props.getProperty(key); }
    public static String getProperty(String key, String def) { check(key); return props.getProperty(key, def); }
    public static String setProperty(String key, String value) { check(key); return (String) props.setProperty(key, value); }
    public static String clearProperty(String key) { check(key); return (String) props.remove(key); }
    public static Map<String, String> getenv() {
        if (env == null) { Map<String, String> m = new HashMap<>(); String[] e = env0(); for (int i = 0; i < e.length; i += 2) m.put(e[i], e[i + 1]); env = Collections.unmodifiableMap(m); }
        return env;
    }
    public static String getenv(String name) { return getenv().get(Objects.requireNonNull(name)); }
    public static void exit(int status) { out.flush(); err.flush(); Runtime.getRuntime().exit(status); }
    public static void gc() { Runtime.getRuntime().gc(); }
    public static void runFinalization() { gc(); }
    public static void load(String f) { throw new UnsatisfiedLinkError("native libraries are not supported: " + f); }
    // libraries of the JDK whose native methods exist in C#
    public static void loadLibrary(String n) { if (n.equals("extnet") || n.equals("net") || n.equals("nio")) return; throw new UnsatisfiedLinkError("no " + n + " in java.library.path: "); }
    public static String mapLibraryName(String n) { return "lib" + n + ".so"; }

    public interface Logger {
        enum Level { ALL(Integer.MIN_VALUE), TRACE(400), DEBUG(500), INFO(800), WARNING(900), ERROR(1000), OFF(Integer.MAX_VALUE);
            private final int severity; Level(int s) { severity = s; } public final String getName() { return name(); } public final int getSeverity() { return severity; } }
        String getName();
        boolean isLoggable(Level level);
        default void log(Level level, String msg) { log(level, (ResourceBundle) null, msg, (Object[]) null); }
        default void log(Level level, java.util.function.Supplier<String> s) { Objects.requireNonNull(s); if (isLoggable(Objects.requireNonNull(level))) log(level, (ResourceBundle) null, s.get(), (Throwable) null); }
        default void log(Level level, Object obj) { Objects.requireNonNull(obj); if (isLoggable(Objects.requireNonNull(level))) log(level, (ResourceBundle) null, obj.toString(), (Object[]) null); }
        default void log(Level level, String msg, Throwable t) { log(level, null, msg, t); }
        default void log(Level level, java.util.function.Supplier<String> s, Throwable t) { Objects.requireNonNull(s); if (isLoggable(Objects.requireNonNull(level))) log(level, null, s.get(), t); }
        default void log(Level level, String format, Object... params) { log(level, null, format, params); }
        void log(Level level, ResourceBundle bundle, String msg, Throwable thrown);
        void log(Level level, ResourceBundle bundle, String format, Object... params);
    }
    public abstract static class LoggerFinder {
        protected LoggerFinder() {}
        public abstract Logger getLogger(String name, Module module);
        public Logger getLocalizedLogger(String name, ResourceBundle bundle, Module module) { return getLogger(name, module); }
        public static LoggerFinder getLoggerFinder() { return new LoggerFinder() { public Logger getLogger(String n, Module m) { return System.getLogger(n); } }; }
    }
    public static Logger getLogger(String name) {
        Objects.requireNonNull(name);
        return new Logger() {
            public String getName() { return name; }
            public boolean isLoggable(Level l) { return l != Level.OFF && l.getSeverity() >= Level.INFO.getSeverity(); }
            public void log(Level l, ResourceBundle b, String m, Throwable t) { if (isLoggable(l)) { err.println(l + ": " + m); if (t != null) t.printStackTrace(); } }
            public void log(Level l, ResourceBundle b, String f, Object... p) { if (isLoggable(l)) err.println(l + ": " + (p == null || p.length == 0 ? f : java.text.MessageFormat.format(f, p))); }
        };
    }
    public static Logger getLogger(String name, ResourceBundle bundle) { return getLogger(name); }
}
