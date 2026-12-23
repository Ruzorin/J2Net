// jars: commons-collections-3.2.2
import org.apache.commons.collections.*; import org.apache.commons.collections.map.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsCollections3Smoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        Map m = new ListOrderedMap();
        m.put("z", 1);
        m.put("a", 2);
        p(m);
        p(CollectionUtils.subtract(Arrays.asList(1, 2, 3), Arrays.asList(2)));
        Map mk = new MultiKeyMap();
        ((MultiKeyMap) mk).put("a", "b", 5);
        p(((MultiKeyMap) mk).get("a", "b"));
        Buffer q = new org.apache.commons.collections.buffer.PriorityBuffer();
        q.add(3);
        q.add(1);
        p(q.remove());
    }
}
