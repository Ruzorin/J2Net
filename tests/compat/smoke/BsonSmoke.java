// jars: bson-5.6.2 slf4j-api-1.7.36
import org.bson.*; import org.bson.types.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class BsonSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var d = new Document("a", 1).append("b", java.util.List.of(1.5, "x"));
        p(d.toJson());
        p(new ObjectId("507f1f77bcf86cd799439011").getTimestamp() + BsonDocument.parse("{x: {$numberLong: '5'}}").toString());
        p(new Decimal128(new java.math.BigDecimal("1.20")));
    }
}
