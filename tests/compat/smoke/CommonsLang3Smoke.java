// jars: commons-lang3-3.20.0
import org.apache.commons.lang3.*; import org.apache.commons.lang3.builder.*; import org.apache.commons.lang3.tuple.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsLang3Smoke {
    static void p(Object o) { System.out.println(o); }
    static String WordCase() { return StringUtils.swapCase("aB"); }
    public static void main(String[] args) throws Exception {
        p(StringUtils.capitalize("hello") + StringUtils.reverse("abc") + StringUtils.leftPad("7", 3, '0') + StringUtils.getLevenshteinDistance("kitten", "sitting"));
        p(StringUtils.join(new int[] {1, 2, 3}, ',') + StringUtils.abbreviate("a long sentence here", 10) + StringUtils.isNumeric("123"));
        p(Pair.of("a", 1) + "" + Triple.of(1, 2, 3) + ArrayUtils.toString(ArrayUtils.add(new int[] {1}, 2)));
        p(new HashCodeBuilder(17, 37).append("x").append(5).toHashCode()); p(Range.of(1, 5).contains(3) + WordCase());
    }
}
