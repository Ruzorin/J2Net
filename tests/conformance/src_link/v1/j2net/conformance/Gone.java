package j2net.conformance;
/** API as LinkCheck was compiled against it (v1); the test jar ships v2 without these members (an API that removed them) */
public class Gone {
    public static int removedStatic() { return 1; }
    public int removedField = 5;
    public static String keptStatic() { return "kept"; }
    public String removedVirtual(int a, String b) { return b + a; }
    public Gone() { }
    public Gone(long removedCtor) { }
}
