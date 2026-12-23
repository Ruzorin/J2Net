// jars: jzlib-1.1.1
import com.jcraft.jzlib.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JzlibSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var b = new ByteArrayOutputStream();
        var d = new DeflaterOutputStream(b);
        d.write("zzzzzzzzzzzzzzzzyyyyyyyy".getBytes());
        d.close();
        p(b.size());
        var i = new InflaterInputStream(new ByteArrayInputStream(b.toByteArray()));
        byte[] r = new byte[100];
        p(new String(r, 0, i.read(r)));
    }
}
