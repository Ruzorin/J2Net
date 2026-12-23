package j2net.patch;
import j2net.glue.JLA;
import java.io.*;
import java.net.URL;
import java.util.*;
public final class jdk_internal_loader_BootLoader {
    private static final ClassLoader L = ClassLoader.getSystemClassLoader();
    public static Class<?> loadClassOrNull(String n) { return JLA.I.findBootstrapClassOrNull(n); }
    public static Class<?> loadClass(Module m, String n) { return loadClassOrNull(n); }
    public static URL findResource(String mn, String n) { return L.getResource(n); }
    public static URL findResource(String n) { return L.getResource(n); }
    public static InputStream findResourceAsStream(String mn, String n) { return L.getResourceAsStream(n); }
    public static Enumeration<URL> findResources(String n) throws IOException { return L.getResources(n); }
    public static boolean hasClassPath() { return false; }
    public static void loadLibrary(String n) { }
}
