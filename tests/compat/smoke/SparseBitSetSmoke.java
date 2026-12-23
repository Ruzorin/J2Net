// jars: SparseBitSet-1.3
import com.zaxxer.sparsebits.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class SparseBitSetSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var s = new SparseBitSet(); s.set(5); s.set(100, 105); s.set(1 << 20); p(s + "" + s.cardinality() + s.nextSetBit(6));
    }
}
