// jars: json-20231013
import org.json.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class OrgJsonSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var o = new JSONObject("{\"a\":[1,2.5,null,true],\"b\":{\"c\":\"d\\u00e9\"}}"); p(o.getJSONArray("a").getDouble(1) + o.getJSONObject("b").getString("c") + o.toString(2)); p(XML.toJSONObject("<r><x>1</x><x>2</x></r>")); try { new JSONObject("{a"); } catch (JSONException e) { p(e.getMessage()); }
    }
}
