// jars: commons-beanutils-1.9.4 commons-logging-1.1.1 commons-collections-3.2.2
import org.apache.commons.beanutils.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsBeanutilsSmoke {
    static void p(Object o) { System.out.println(o); }
    public static class Bean { private int a = 1; private String s = "x"; public int getA() { return a; } public void setA(int v) { a = v; } public String getS() { return s; } public void setS(String v) { s = v; } }
    public static void main(String[] args) throws Exception {
        var b = new Bean();
        BeanUtils.setProperty(b, "a", "42");
        p(BeanUtils.getProperty(b, "a") + new TreeMap<>(BeanUtils.describe(b)).get("s"));
        p(ConvertUtils.convert("17", Integer.class));
    }
}
