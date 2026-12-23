// jars: bcprov-jdk18on-1.84
import org.bouncycastle.crypto.digests.*; import org.bouncycastle.crypto.engines.*; import org.bouncycastle.crypto.params.*; import org.bouncycastle.util.encoders.*; import org.bouncycastle.asn1.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class BouncyCastleSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var d = new SHA3Digest(256);
        d.update("abc".getBytes(), 0, 3);
        var o = new byte[32];
        d.doFinal(o, 0);
        p(Hex.toHexString(o));
        var e = AESEngine.newInstance();
        e.init(true, new KeyParameter(new byte[16]));
        var c = new byte[16];
        e.processBlock(new byte[16], 0, c, 0);
        p(Hex.toHexString(c));
        var bl = new Blake2bDigest(256);
        bl.update((byte) 1);
        bl.doFinal(o, 0);
        p(Base64.toBase64String(o));
        p(Hex.toHexString(new DERSequence(new ASN1Integer(5)).getEncoded()));
    }
}
