// jars: JavaEWAH-1.1.7
import com.googlecode.javaewah.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JavaEwahSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var a = EWAHCompressedBitmap.bitmapOf(0, 2, 55, 64, 1 << 20);
        var b = EWAHCompressedBitmap.bitmapOf(1, 3, 64, 1 << 20);
        p(a.and(b) + "" + a.or(b).cardinality() + a.xor(b).sizeInBytes());
    }
}
