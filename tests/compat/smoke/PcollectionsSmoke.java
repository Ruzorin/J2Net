// jars: pcollections-4.0.1
import org.pcollections.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class PcollectionsSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        PVector<Integer> v = TreePVector.empty(); for (int i = 0; i < 6; i++) v = v.plus(i * i); p(v.minus(2) + "" + v.with(0, 9)); PMap<String, Integer> m = HashTreePMap.empty(); m = m.plus("a", 1).plus("b", 2); p(m.minus("a") + "" + m.size()); p(ConsPStack.singleton(1).plus(2));
    }
}
