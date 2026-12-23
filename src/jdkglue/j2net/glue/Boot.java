// class loading and resources for full JDK mode: one unnamed module, one application class loader.
package j2net.glue;
import java.io.*;
import java.net.*;
import java.util.*;
public final class Boot {
    static native byte[] resource0(String path);
    static native Class<?> find0(String name, boolean init);
    static native boolean isJdk(Class<?> c);
    private static final class M { static final Module UNNAMED = J2NetAccess.unnamedModule(loader()); }
    static Module unnamed() { return M.UNNAMED; }
    static native String[] providers0(String service);
    public static String[] providers(String service) { return providers0(service); }
    static byte[] resource(String path) { return resource0(path); }
    static <T extends Throwable> T sneaky(Throwable t) throws T { throw (T) t; }
    static Class<?> load(String n, boolean init, ClassLoader l) throws ClassNotFoundException {
        Class<?> c = find0(n, init);
        if (c != null) return c;
        if (l != null && !(l instanceof App)) return l.loadClass(n);
        throw new ClassNotFoundException(n);
    }
    static URL url(String path) {
        byte[] b = resource0(path);
        if (b == null) return null;
        try {
            return URL.of(URI.create("j2net:/" + path.replace(" ", "%20").replace("$", "%24")), new URLStreamHandler() {
                protected URLConnection openConnection(URL u) {
                    return new URLConnection(u) { public void connect() { } public InputStream getInputStream() { return new ByteArrayInputStream(b); } @Override public int getContentLength() { return b.length; } @Override public long getContentLengthLong() { return b.length; } };
                }
            });
        } catch (MalformedURLException e) { return null; }
    }
    /** the class loader that application classes report */
    static final class App extends ClassLoader {
        App() { super(null); }
        @Override public Class<?> loadClass(String n) throws ClassNotFoundException { Class<?> c = find0(n, false); if (c == null) throw new ClassNotFoundException(n); return c; }
        @Override public URL getResource(String n) { return url(n); }
        @Override public Enumeration<URL> getResources(String n) { URL u = url(n); return u == null ? Collections.emptyEnumeration() : Collections.enumeration(List.of(u)); }
        @Override public InputStream getResourceAsStream(String n) { byte[] b = resource0(n); return b == null ? null : new ByteArrayInputStream(b); }
        @Override public String toString() { return "app"; }
    }
    private static ClassLoader app;
    static synchronized ClassLoader loader() { if (app == null) app = new App(); return app; }
}
