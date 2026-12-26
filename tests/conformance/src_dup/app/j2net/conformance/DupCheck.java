package j2net.conformance;

/** The application's jar has its own copies of classes that libraries also have (a "fat" jar). A library that looks up its own class by
 *  name must get its own one, as with a class loader that asks its parent first; the class cast in the library fails otherwise. */
public final class DupCheck {
    public static void main(String[] args) throws Exception {
        for (int i = 0; i < 8; i++) {
            String r;
            try { r = (String) Class.forName("j2net.dup.l" + i + ".Maker").getMethod("make").invoke(null); }
            catch (java.lang.reflect.InvocationTargetException e) { r = e.getCause().getClass().getName(); }
            System.out.println("library " + i + ": " + r);
        }
    }
}
