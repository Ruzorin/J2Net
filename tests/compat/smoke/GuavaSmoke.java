// jars: guava-33.5.0-jre failureaccess-1.0.3
import com.google.common.base.*; import com.google.common.collect.*; import com.google.common.hash.*; import com.google.common.math.*; import com.google.common.primitives.*; import com.google.common.cache.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class GuavaSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(ImmutableMap.of("a", 1, "b", 2) + "" + ImmutableSortedSet.of(3, 1, 2) + Lists.partition(List.of(1, 2, 3), 2) + Sets.powerSet(Set.of(1)).size());
        var mm = ArrayListMultimap.<String, Integer>create();
        mm.put("x", 1);
        mm.put("x", 2);
        p(mm);
        var t = HashBasedTable.<Integer, Integer, String>create();
        t.put(1, 2, "c");
        p(t);
        p(Joiner.on("-").skipNulls().join("a", null, "b") + Splitter.on(',').trimResults().splitToList("a , b") + CaseFormat.LOWER_CAMEL.to(CaseFormat.UPPER_UNDERSCORE, "helloWorld"));
        p(Hashing.murmur3_128(5).hashString("abc", Charsets.UTF_8) + "" + Hashing.sha256().hashInt(1));
        p(IntMath.gcd(12, 18) + LongMath.factorial(10) + Ints.asList(1, 2).toString());
        var c = CacheBuilder.newBuilder().maximumSize(2).build(new CacheLoader<Integer, String>() { public String load(Integer k) { return "v" + k; } }); p(c.get(1) + c.get(2) + c.get(3) + c.size()); p(Range.closedOpen(1, 5) + "" + TreeRangeSet.create(List.of(Range.closed(1, 3), Range.closed(5, 6))));
    }
}
