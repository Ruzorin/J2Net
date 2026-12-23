// jars: json-simple-3.0.2
import com.github.cliftonlabs.json_simple.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JsonSimpleSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var o = (JsonObject) Jsoner.deserialize("{\"k\":[1,\"two\",false]}"); p(o.get("k")); p(Jsoner.serialize(new JsonArray(java.util.List.of(1, "x\""))));
    }
}
