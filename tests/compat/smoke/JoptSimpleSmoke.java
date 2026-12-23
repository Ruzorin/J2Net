// jars: jopt-simple-5.0.4
import joptsimple.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JoptSimpleSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var ps = new OptionParser(); var n = ps.accepts("n").withRequiredArg().ofType(Integer.class).defaultsTo(3); ps.accepts("v"); var o = ps.parse("-v", "-n", "7", "x"); p(o.has("v") + "" + o.valueOf(n) + o.nonOptionArguments()); try { ps.parse("--zz"); } catch (OptionException e) { p(e.getMessage()); }
    }
}
