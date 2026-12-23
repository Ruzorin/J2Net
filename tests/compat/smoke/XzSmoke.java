// jars: xz-1.10
import org.tukaani.xz.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class XzSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var b = new ByteArrayOutputStream(); try (var x = new XZOutputStream(b, new LZMA2Options(3))) { x.write("abcabcabc".repeat(100).getBytes()); } p(b.size() + "," + java.util.Arrays.hashCode(b.toByteArray())); p(new XZInputStream(new ByteArrayInputStream(b.toByteArray())).readAllBytes().length);
    }
}
