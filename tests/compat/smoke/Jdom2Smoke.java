// jars: jdom2-2.0.6.1
import org.jdom2.*; import org.jdom2.input.*; import org.jdom2.output.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class Jdom2Smoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var d = new SAXBuilder().build(new StringReader("<a x='1'><b>t</b><b/></a>"));
        p(d.getRootElement().getChildren("b").size() + d.getRootElement().getAttributeValue("x"));
        d.getRootElement().addContent(new Element("c").setText("<&>"));
        p(new XMLOutputter(Format.getPrettyFormat()).outputString(d));
    }
}
