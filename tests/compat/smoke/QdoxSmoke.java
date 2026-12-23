// jars: qdox-2.2.0
import com.thoughtworks.qdox.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class QdoxSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var b = new JavaProjectBuilder(); var c = b.addSource(new StringReader("package x; /** Doc. @since 1 */ public class A<T> extends B { private int f; public String m(int a) { return null; } }")).getClassByName("A"); p(c.getFullyQualifiedName() + c.getMethods() + c.getFields().size());
    }
}
