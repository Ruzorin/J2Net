// jars: fastdoubleparser-2.0.1
import ch.randelshofer.fastdoubleparser.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class FastDoubleParserSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(JavaDoubleParser.parseDouble("1.7976931348623157e308") + "," + JavaDoubleParser.parseDouble("0x1.8p3") + "," + JavaFloatParser.parseFloat("3.4028235e38") + "," + JavaBigDecimalParser.parseBigDecimal("123.4560")); try { JavaDoubleParser.parseDouble("1e"); } catch (NumberFormatException e) { p(e.getMessage()); }
    }
}
