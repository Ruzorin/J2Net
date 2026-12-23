// jars: protobuf-java-4.33.2
import com.google.protobuf.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class ProtobufSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var s = Struct.newBuilder().putFields("k", Value.newBuilder().setNumberValue(1.5).build()).build();
        byte[] b = s.toByteArray();
        p(b.length + "" + Struct.parseFrom(b).getFieldsOrThrow("k").getNumberValue());
        p(TextFormat.printer().printToString(Timestamp.newBuilder().setSeconds(5).build()));
        var o = CodedOutputStream.newInstance(new byte[10]);
        o.writeSInt32NoTag(-300);
        p(o.getTotalBytesWritten() + ByteString.copyFromUtf8("h\u00e9").toStringUtf8());
    }
}
