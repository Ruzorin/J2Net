// jars: xercesImpl-2.12.2 xml-apis-1.4.01
import org.apache.xerces.parsers.*; import org.xml.sax.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class XercesSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var d = new DOMParser(); d.parse(new InputSource(new StringReader("<!DOCTYPE r [<!ENTITY e 'ent'>]><r a='1'><b>&e;</b></r>"))); p(d.getDocument().getDocumentElement().getTextContent() + d.getDocument().getDocumentElement().getAttribute("a")); try { d.setErrorHandler(null); d.parse(new InputSource(new StringReader("<a><b></a>"))); } catch (SAXParseException e) { p(e.getLineNumber()); }
    }
}
