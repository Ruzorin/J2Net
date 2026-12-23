// jars: javax.json-1.1.4 javax.json-api-1.1.4
import javax.json.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JavaxJsonSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var o = Json.createReader(new StringReader("{\"a\":[1,2]}")).readObject();
        p(o.getJsonArray("a").getInt(1) + "" + Json.createObjectBuilder(o).add("b", "c").build());
        p(Json.createPointer("/a/0").getValue(o));
    }
}
