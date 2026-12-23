// jars: java-diff-utils-4.12
import com.github.difflib.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JavaDiffUtilsSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var a = List.of("a", "b", "c", "d");
        var b = List.of("a", "x", "c", "d", "e");
        var d = DiffUtils.diff(a, b);
        d.getDeltas().forEach(x -> p(x));
        UnifiedDiffUtils.generateUnifiedDiff("o", "n", a, d, 1).forEach(x -> p(x));
    }
}
