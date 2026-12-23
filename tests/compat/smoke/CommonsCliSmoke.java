// jars: commons-cli-1.5.0
import org.apache.commons.cli.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsCliSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        Options o = new Options();
        o.addOption("v", "verbose", false, "be loud");
        o.addOption(Option.builder("n").longOpt("num").hasArg().desc("a number").build());
        CommandLine c = new DefaultParser().parse(o, new String[] {"-v", "--num", "5", "rest"});
        p(c.hasOption("v") + c.getOptionValue("n") + c.getArgList());
        var w = new StringWriter(); new HelpFormatter().printHelp(new PrintWriter(w, true), 60, "app", "h", o, 2, 2, "f"); p(w); try { new DefaultParser().parse(o, new String[] {"-x"}); } catch (ParseException e) { p(e); }
    }
}
