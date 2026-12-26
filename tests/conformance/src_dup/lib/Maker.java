package j2net.dup.l0;
/** a library that looks up its own class by name, as service loaders and JSON libraries do */
public class Maker {
    public static String make() throws Exception {
        Class<?> c = Class.forName("j2net.dup.l0.Shape");
        return (c == Shape.class) + " " + ((Shape) c.getDeclaredConstructor().newInstance()).origin();
    }
}
