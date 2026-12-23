// jars: minimal-json-0.9.5
import com.eclipsesource.json.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class MinimalJsonSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var o = Json.parse("{\"a\":1,\"b\":[true,null]}").asObject();
        p(o.getInt("a", 0) + "" + o.get("b").asArray().size() + o.add("c", 2.5).toString(WriterConfig.PRETTY_PRINT));
    }
}
