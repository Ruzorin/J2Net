// jars: commons-csv-1.10.0
import org.apache.commons.csv.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsCsvSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        for (CSVRecord r : CSVParser.parse("a,b\n1,\"x, \"\"y\"\"\"\n2,z", CSVFormat.DEFAULT.builder().setHeader().setSkipHeaderRecord(true).build())) p(r.get("a") + "|" + r.get("b") + r.getRecordNumber()); var w = new StringWriter(); new CSVPrinter(w, CSVFormat.EXCEL).printRecord("a b", "c,d", null, 5); p(w.toString().trim());
    }
}
