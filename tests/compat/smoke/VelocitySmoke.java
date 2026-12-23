// jars: velocity-engine-core-2.4 commons-lang3-3.20.0 slf4j-api-1.7.36
import org.apache.velocity.*; import org.apache.velocity.app.*; import java.io.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class VelocitySmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var e = new VelocityEngine();
        e.init();
        var x = new VelocityContext();
        x.put("l", List.of(1, 2, 3));
        x.put("n", "Bob");
        var w = new StringWriter();
        e.evaluate(x, w, "t", "Hi $n #foreach($i in $l)$i#if($foreach.hasNext),#end#end #set($q = 3 * 4)$q ${n.length()}");
        p(w);
    }
}
