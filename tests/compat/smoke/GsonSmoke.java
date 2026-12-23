// jars: gson-2.13.2
import com.google.gson.*; import com.google.gson.reflect.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class GsonSmoke {
    static void p(Object o) { System.out.println(o); }
    static class P { String n = "a"; int[] v = {1, 2}; Map<String, Double> m = new TreeMap<>(Map.of("k", 1.5)); }
    public static void main(String[] args) throws Exception {
        p(new GsonBuilder().setPrettyPrinting().create().toJson(new P())); p(new Gson().<List<Map<String, Integer>>>fromJson("[{\"a\":1}]", new TypeToken<List<Map<String, Integer>>>() { }.getType()).get(0).get("a") + 1); try { JsonParser.parseString("{a:"); } catch (JsonParseException e) { p(e.getClass()); }
    }
}
