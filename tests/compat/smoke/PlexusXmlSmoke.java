// jars: plexus-xml-3.0.1
import org.codehaus.plexus.util.xml.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class PlexusXmlSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var d = Xpp3DomBuilder.build(new StringReader("<a><b c='1'>t</b></a>")); p(d.getChild("b").getAttribute("c") + d.getChild("b").getValue() + d);
    }
}
