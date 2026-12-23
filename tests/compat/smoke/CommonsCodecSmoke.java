// jars: commons-codec-1.19.0
import org.apache.commons.codec.binary.*; import org.apache.commons.codec.digest.*; import org.apache.commons.codec.language.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsCodecSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(Hex.encodeHexString("abc".getBytes()) + new String(Base64.encodeBase64("hello".getBytes())) + new Base32().encodeToString("hi".getBytes()));
        p(new Soundex().encode("Robert") + new Metaphone().encode("Thompson") + new DoubleMetaphone().encode("Smith"));
        p(DigestUtils.sha256Hex("abc") + DigestUtils.md5Hex("abc"));
        p(MurmurHash3.hash32x86("abc".getBytes()) + "," + new XXHash32().getValue());
    }
}
