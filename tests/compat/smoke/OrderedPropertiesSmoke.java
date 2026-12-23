// jars: java-ordered-properties-1.0.4
import nu.studer.java.util.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class OrderedPropertiesSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var o = new OrderedProperties(); o.load(new StringReader("z=1\na=2")); p(o.stringPropertyNames() + o.getProperty("a"));
    }
}
