// jars: aircompressor-0.27
import io.airlift.compress.lz4.*; import io.airlift.compress.snappy.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class AircompressorSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        byte[] in = "hello hello hello hello hello world".repeat(20).getBytes();
        var c = new Lz4Compressor();
        byte[] o = new byte[c.maxCompressedLength(in.length)];
        int n = c.compress(in, 0, in.length, o, 0, o.length);
        byte[] r = new byte[in.length];
        p(n + "," + new Lz4Decompressor().decompress(o, 0, n, r, 0, r.length) + java.util.Arrays.equals(in, r));
    }
}
