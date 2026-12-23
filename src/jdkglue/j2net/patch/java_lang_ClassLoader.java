package j2net.patch;
import java.io.InputStream;
import java.net.URL;
public final class java_lang_ClassLoader {
    public static boolean registerAsParallelCapable() { return true; }
    public static ClassLoader getSystemClassLoader() { return j2net.glue.java_lang_Class.appLoader(); }
    public static ClassLoader getPlatformClassLoader() { return null; }
    public static InputStream getSystemResourceAsStream(String n) { return getSystemClassLoader().getResourceAsStream(n); }
    public static URL getSystemResource(String n) { return getSystemClassLoader().getResource(n); }
}
