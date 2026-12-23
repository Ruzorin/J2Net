// jars: poi-5.5.1 commons-codec-1.19.0 commons-collections4-4.5.0 commons-math3-3.6.1 commons-io-2.21.0 SparseBitSet-1.3 log4j-api-2.25.3
import org.apache.poi.hssf.usermodel.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class PoiHssfSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var wb = new HSSFWorkbook();
        var sh = wb.createSheet("s");
        var r = sh.createRow(0);
        r.createCell(0).setCellValue(2);
        r.createCell(1).setCellFormula("A1*21");
        p(wb.getCreationHelper().createFormulaEvaluator().evaluate(r.getCell(1)).getNumberValue());
        var b = new ByteArrayOutputStream();
        wb.write(b);
        p(new HSSFWorkbook(new ByteArrayInputStream(b.toByteArray())).getSheetAt(0).getRow(0).getCell(0).getNumericCellValue());
    }
}
