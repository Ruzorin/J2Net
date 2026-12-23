// jars: nimbus-jose-jwt-10.6
import com.nimbusds.jose.*; import com.nimbusds.jose.crypto.*; import com.nimbusds.jwt.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class NimbusJwtSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        byte[] k = "0123456789abcdef0123456789abcdef".getBytes();
        var j = new SignedJWT(new JWSHeader(JWSAlgorithm.HS256), new JWTClaimsSet.Builder().subject("bob").claim("n", 5).build());
        j.sign(new MACSigner(k));
        String s = j.serialize();
        p(s);
        p(SignedJWT.parse(s).verify(new MACVerifier(k)) + SignedJWT.parse(s).getJWTClaimsSet().getSubject());
    }
}
