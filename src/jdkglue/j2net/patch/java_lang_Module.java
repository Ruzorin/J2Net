package j2net.patch;
import java.io.*;
/** All classes share one unnamed module: its resources are those of the class path and the JDK. */
public final class java_lang_Module {
    public static InputStream getResourceAsStream(Module m, String n) { return ClassLoader.getSystemClassLoader().getResourceAsStream(n.startsWith("/") ? n.substring(1) : n); }
}
