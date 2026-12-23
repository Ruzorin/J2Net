// jars: freemarker-2.3.34
import freemarker.template.*; import java.io.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class FreemarkerSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var c = new Configuration(Configuration.VERSION_2_3_34);
        var w = new StringWriter();
        new Template("t", new StringReader("<#list xs as x>${x?upper_case}<#sep>, </#list> ${n?string('0.00')} <#if n gt 1>big</#if>"), c).process(Map.of("xs", List.of("a", "b"), "n", 1.239), w);
        p(w);
    }
}
