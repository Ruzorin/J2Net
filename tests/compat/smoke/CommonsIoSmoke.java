// jars: commons-io-2.21.0
import org.apache.commons.io.*; import java.io.*; import java.nio.charset.StandardCharsets;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsIoSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(FilenameUtils.getExtension("a/b/c.tar.gz") + FilenameUtils.normalize("/a/./b/../c") + FilenameUtils.wildcardMatch("x.txt", "*.t?t"));
        p(FileUtils.byteCountToDisplaySize(123456789L));
        p(IOUtils.toString(new ByteArrayInputStream("h\u00e9".getBytes("UTF-8")), StandardCharsets.UTF_8) + IOUtils.readLines(new StringReader("a\nb")));
        File f = File.createTempFile("jcx", ".t");
        FileUtils.writeStringToFile(f, "one\ntwo", "UTF-8");
        p(FileUtils.readLines(f, "UTF-8") + "" + FileUtils.sizeOf(f) + f.delete());
    }
}
