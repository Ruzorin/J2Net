// jars: commons-compress-1.28.0 commons-io-2.21.0 commons-lang3-3.20.0 commons-codec-1.19.0
import org.apache.commons.compress.archivers.tar.*; import org.apache.commons.compress.compressors.bzip2.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsCompressSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var b = new ByteArrayOutputStream(); try (var t = new TarArchiveOutputStream(b)) { var e = new TarArchiveEntry("d/a.txt"); e.setSize(3); e.setModTime(0); t.putArchiveEntry(e); t.write("abc".getBytes()); t.closeArchiveEntry(); } try (var t = new TarArchiveInputStream(new ByteArrayInputStream(b.toByteArray()))) { var e = t.getNextEntry(); p(e.getName() + e.getSize() + new String(t.readAllBytes())); }
        var z = new ByteArrayOutputStream(); try (var c = new BZip2CompressorOutputStream(z)) { c.write("aaaaabbbbb".repeat(50).getBytes()); } p(z.size() + "" + new BZip2CompressorInputStream(new ByteArrayInputStream(z.toByteArray())).readAllBytes().length);
    }
}
