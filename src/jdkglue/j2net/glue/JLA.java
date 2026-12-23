// J2Net's implementation of the internal access interface to java.lang (full JDK mode).
package j2net.glue;

import java.nio.charset.*;

@SuppressWarnings({"unchecked", "rawtypes"})
public final class JLA extends JLABase {
    public static final JLA I = new JLA();
    static final java.util.Map<Object, Object> LOADER_VALUES = java.util.Collections.synchronizedMap(new java.util.WeakHashMap<>());
    static final java.util.concurrent.ConcurrentHashMap<?, ?> BOOT_VALUES = new java.util.concurrent.ConcurrentHashMap<>();

    @Override public <E extends Enum<E>> E[] getEnumConstantsShared(Class<E> c) { return c.getEnumConstants(); }
    @Override public void blockedOn(sun.nio.ch.Interruptible b) { }
    @Override public void registerShutdownHook(int slot, boolean reg, Runnable hook) { }
    @Override public java.util.concurrent.ConcurrentHashMap<?, ?> createOrGetClassLoaderValueMap(ClassLoader l) {
        return l == null ? BOOT_VALUES : (java.util.concurrent.ConcurrentHashMap<?, ?>) LOADER_VALUES.computeIfAbsent(l, k -> new java.util.concurrent.ConcurrentHashMap<>());
    }
    @Override public java.util.stream.Stream<ModuleLayer> layers(ModuleLayer l) { return java.util.stream.Stream.empty(); }
    @Override public java.util.stream.Stream<ModuleLayer> layers(ClassLoader l) { return java.util.stream.Stream.empty(); }
    @Override public int countNonZeroAscii(String s) { int i = 0; while (i < s.length() && s.charAt(i) > 0 && s.charAt(i) < 128) i++; return i; }
    @Override public int uncheckedCountPositives(byte[] b, int off, int len) { for (int i = 0; i < len; i++) if (b[off + i] < 0) return i; return len; }
    @Override public String newStringUTF8NoRepl(byte[] b, int off, int len) { return new String(b, off, len, StandardCharsets.UTF_8); }
    @Override public String uncheckedNewStringNoRepl(byte[] b, Charset cs) throws CharacterCodingException { return java_lang_String.decode(b, 0, b.length, cs, CodingErrorAction.REPORT); }
    @Override public byte[] uncheckedGetBytesNoRepl(String s, Charset cs) throws CharacterCodingException { return java_lang_String.encode(s, cs, CodingErrorAction.REPORT); }
    @Override public byte[] getBytesUTF8NoRepl(String s) { return s.getBytes(StandardCharsets.UTF_8); }
    @Override public void uncheckedInflateBytesToChars(byte[] src, int so, char[] dst, int d, int len) { for (int i = 0; i < len; i++) dst[d + i] = (char) (src[so + i] & 0xff); }
    @Override public int uncheckedDecodeASCII(byte[] src, int so, char[] dst, int d, int len) { int i = 0; for (; i < len && src[so + i] >= 0; i++) dst[d + i] = (char) src[so + i]; return i; }
    @Override public int uncheckedEncodeASCII(char[] src, int so, byte[] dst, int d, int len) { int i = 0; for (; i < len && src[so + i] < 0x80; i++) dst[d + i] = (byte) src[so + i]; return i; }
    // UTF-16 in byte arrays: little-endian, as on the JVM's little-endian platforms
    @Override public char uncheckedGetUTF16Char(byte[] b, int i) { return (char) ((b[2 * i] & 0xff) | (b[2 * i + 1] & 0xff) << 8); }
    @Override public void uncheckedPutCharUTF16(byte[] b, int i, int c) { b[2 * i] = (byte) c; b[2 * i + 1] = (byte) (c >> 8); }
    @Override public java.io.InputStream initialSystemIn() { return System.in; }
    @Override public java.io.PrintStream initialSystemErr() { return System.err; }
    @Override public void setCause(Throwable t, Throwable c) { t.initCause(c); }
    @Override public String join(String prefix, String suffix, String delim, String[] e, int n) {
        StringBuilder sb = new StringBuilder(prefix);
        for (int i = 0; i < n; i++) { if (i > 0) sb.append(delim); sb.append(e[i]); }
        return sb.append(suffix).toString();
    }
    @Override public String concat(String prefix, Object v, String suffix) { return prefix + v + suffix; }
    @Override public Thread currentCarrierThread() { return Thread.currentThread(); }
    @Override public <T> T getCarrierThreadLocal(jdk.internal.misc.CarrierThreadLocal<T> l) { return ((ThreadLocal<T>) l).get(); }
    @Override public <T> void setCarrierThreadLocal(jdk.internal.misc.CarrierThreadLocal<T> l, T v) { ((ThreadLocal<T>) l).set(v); }
    @Override public void removeCarrierThreadLocal(jdk.internal.misc.CarrierThreadLocal<?> l) { ((ThreadLocal<?>) l).remove(); }
    @Override public java.lang.reflect.Method findMethod(Class<?> c, boolean publicOnly, String n, Class<?>... p) {
        try { return publicOnly ? c.getMethod(n, p) : c.getDeclaredMethod(n, p); } catch (NoSuchMethodException e) { return null; }
    }
    // modules: everything lives in one unnamed module
    @Override public void addReads(java.lang.Module p0, java.lang.Module p1) {  }
    @Override public void addReadsAllUnnamed(java.lang.Module p0) {  }
    @Override public void addExports(java.lang.Module p0, java.lang.String p1) {  }
    @Override public void addExports(java.lang.Module p0, java.lang.String p1, java.lang.Module p2) {  }
    @Override public void addExportsToAllUnnamed(java.lang.Module p0, java.lang.String p1) {  }
    @Override public void addOpens(java.lang.Module p0, java.lang.String p1, java.lang.Module p2) {  }
    @Override public void addOpensToAllUnnamed(java.lang.Module p0, java.lang.String p1) {  }
    @Override public void addUses(java.lang.Module p0, java.lang.Class<?> p1) {  }
    @Override public void addEnableNativeAccessToAllUnnamed() {  }
    @Override public void ensureNativeAccess(java.lang.Module p0, java.lang.Class<?> p1, java.lang.String p2, java.lang.Class<?> p3, boolean p4) {  }
    @Override public void bindToLoader(java.lang.ModuleLayer p0, java.lang.ClassLoader p1) {  }
    @Override public java.lang.Module defineUnnamedModule(java.lang.ClassLoader p0) { return Boot.unnamed(); }
    @Override public java.lang.Class<?> findBootstrapClassOrNull(java.lang.String p0) { return Boot.find0(p0, false); }
    @Override public jdk.internal.module.ServicesCatalog getServicesCatalog(java.lang.ModuleLayer p0) { return null; }
    @Override public jdk.internal.vm.ThreadContainer threadContainer(java.lang.Thread p0) { return null; }
    @Override public void start(java.lang.Thread p0, jdk.internal.vm.ThreadContainer p1) { p0.start(); }
    @Override public Module addEnableNativeAccess(Module m) { return m; }
    @Override public boolean addEnableNativeAccess(ModuleLayer l, String n) { return true; }
}
