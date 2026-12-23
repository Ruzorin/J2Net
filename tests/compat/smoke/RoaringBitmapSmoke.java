// jars: RoaringBitmap-1.0.0
import org.roaringbitmap.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class RoaringBitmapSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var a = RoaringBitmap.bitmapOf(1, 2, 3, 1000, 100000);
        var b = new RoaringBitmap();
        b.add(500L, 70000L);
        a.or(b);
        p(a.getCardinality() + " " + a.rank(1000) + " " + a.select(5) + RoaringBitmap.and(a, b).getCardinality());
        a.runOptimize();
        p(a.serializedSizeInBytes() + "" + a.contains(69999));
    }
}
