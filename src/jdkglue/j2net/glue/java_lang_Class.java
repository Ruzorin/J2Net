package j2net.glue;
import java.io.*;
import java.util.*;
@SuppressWarnings({"unchecked", "rawtypes"})
public final class java_lang_Class {
    static final Module UNNAMED = module();
    private static Module module() { return Boot.unnamed(); }
    public static Module getModule(Class c) { return UNNAMED; }
    public static ClassLoader appLoader() { return Boot.loader(); }
    public static Map enumConstantDirectory(Class c) { Map m = new HashMap(); for (Object o : c.getEnumConstants()) m.put(((Enum) o).name(), o); return m; }
    public static java.security.ProtectionDomain getProtectionDomain(Class c) { return null; }
    public static Package getPackage(Class c) { return null; }
    public static Class forName(Module m, String n) { try { return Class.forName(n); } catch (ClassNotFoundException e) { return null; } }
    public static Class forName(String n, boolean init, ClassLoader l) throws ClassNotFoundException { return Boot.load(n, init, l); }
    public static ClassLoader getClassLoader(Class c) { return Boot.isJdk(c) ? null : Boot.loader(); }
    public static ClassLoader getClassLoader0(Class c) { return getClassLoader(c); }
    private static String abs(Class c, String n) { if (n.startsWith("/")) return n.substring(1); while (c.isArray()) c = c.getComponentType(); String p = c.getPackageName(); return p.isEmpty() ? n : p.replace('.', '/') + "/" + n; }
    public static InputStream getResourceAsStream(Class c, String n) { byte[] b = Boot.resource(abs(c, n)); return b == null ? null : new ByteArrayInputStream(b); }
    public static java.net.URL getResource(Class c, String n) { return Boot.url(abs(c, n)); }
    public static Object newInstance(Class c) throws InstantiationException, IllegalAccessException {
        try { return c.getDeclaredConstructor().newInstance(); } catch (NoSuchMethodException e) { throw new InstantiationException(c.getName()); }
        catch (java.lang.reflect.InvocationTargetException e) { throw Boot.<RuntimeException>sneaky(e.getCause()); }
    }
    public static Map getDeclaredAnnotationMap(Class c) { return new HashMap(); }
    public static Optional describeConstable(Class c) { return Optional.empty(); }
}
