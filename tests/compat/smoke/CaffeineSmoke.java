// jars: caffeine-3.1.8
import com.github.benmanes.caffeine.cache.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CaffeineSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        Cache<String, Integer> c = Caffeine.newBuilder().maximumSize(100).recordStats().build();
        p(c.get("a", String::length));
        c.put("bb", 9);
        p(c.getIfPresent("bb") + "" + c.getIfPresent("zz") + c.stats().hitCount() + c.asMap().size());
    }
}
