// jars: commons-collections4-4.5.0
import org.apache.commons.collections4.*; import org.apache.commons.collections4.map.*; import org.apache.commons.collections4.bidimap.*; import org.apache.commons.collections4.bag.*; import org.apache.commons.collections4.list.*; import org.apache.commons.collections4.trie.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsCollections4Smoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var b = new TreeBidiMap<String, Integer>();
        b.put("a", 1);
        b.put("b", 2);
        p(b.getKey(2) + b.inverseBidiMap());
        var bag = new HashBag<String>(List.of("x", "y", "x"));
        p(bag.getCount("x") + "" + bag.size());
        p(CollectionUtils.intersection(List.of(1, 2, 3), List.of(2, 3, 4)) + "" + ListUtils.partition(List.of(1, 2, 3, 4, 5), 2) + CollectionUtils.disjunction(List.of(1, 2), List.of(2, 3)));
        var l = new LRUMap<Integer, Integer>(3); for (int i = 0; i < 6; i++) l.put(i, i); p(l); var t = new PatriciaTrie<Integer>(); t.put("abc", 1); t.put("abd", 2); t.put("x", 3); p(t.prefixMap("ab")); var tl = new TreeList<Integer>(List.of(3, 1, 2)); tl.add(1, 9); p(tl);
    }
}
