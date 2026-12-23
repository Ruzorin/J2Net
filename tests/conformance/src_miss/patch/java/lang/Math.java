package java.lang;
/** compile-time only (javac --patch-module): java.lang.Math with members the real JDK does not have. MissCheck's calls to them
 *  link against the real Math at run time and throw NoSuchMethodError / NoSuchFieldError */
public final class Math {
    public static int j2netGone(int x) { return x; }
    public static double j2netGoneD(double a, long b) { return a; }
    public static int J2NET_GONE_FIELD = 1;
    // real members MissCheck also uses (bodies irrelevant: the real Math runs)
    public static int max(int a, int b) { return a; }
    public static int abs(int a) { return a; }
    public static int floorMod(int a, int b) { return a; }
}
