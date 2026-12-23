// jars: slf4j-simple-1.7.36 slf4j-api-1.7.36
import org.slf4j.*; import org.slf4j.helpers.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class Slf4jSimpleSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(MessageFormatter.arrayFormat("a {} b {} {}", new Object[] {1, new int[] {1, 2}, "z"}).getMessage());
        Logger l = LoggerFactory.getLogger("x");
        p(l.isInfoEnabled() + "" + l.isDebugEnabled() + l.getClass().getSimpleName());
    }
}
