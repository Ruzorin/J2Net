// jars: junit-4.13.2 hamcrest-core-2.2 hamcrest-2.2
import org.junit.*; import org.junit.runner.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class Junit4Smoke {
    static void p(Object o) { System.out.println(o); }
    public static class T1 { @Test public void ok() { Assert.assertEquals(2, 1 + 1); } @Test public void bad() { Assert.assertEquals("x", 1, 2); } @Ignore @Test public void ig() { } }
    public static void main(String[] args) throws Exception {
        var r = JUnitCore.runClasses(T1.class); p(r.getRunCount() + "," + r.getFailureCount() + "," + r.getIgnoreCount() + r.getFailures());
    }
}
