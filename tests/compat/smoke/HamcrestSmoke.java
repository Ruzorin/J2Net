// jars: hamcrest-2.2
import static org.hamcrest.Matchers.*; import org.hamcrest.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class HamcrestSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        MatcherAssert.assertThat(List.of(1, 2, 3), hasItem(greaterThan(2))); try { MatcherAssert.assertThat("why", "abc", allOf(startsWith("a"), containsString("z"))); } catch (AssertionError e) { p(e.getMessage()); }
    }
}
