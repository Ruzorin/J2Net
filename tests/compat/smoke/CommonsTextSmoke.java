// jars: commons-text-1.12.0 commons-lang3-3.20.0
import org.apache.commons.text.*; import org.apache.commons.text.similarity.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsTextSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(WordUtils.capitalizeFully("hello big WORLD") + "|" + WordUtils.wrap("the quick brown fox jumps", 10));
        p(new StringSubstitutor(Map.of("n", "Ann")).replace("Hi ${n} ${x:-none}"));
        p(StringEscapeUtils.escapeJava("a\"\u00e9\n") + StringEscapeUtils.escapeHtml4("<a&\u00e9>") + StringEscapeUtils.unescapeHtml4("&lt;&eacute;&#65;"));
        p(new JaroWinklerSimilarity().apply("martha", "marhta") + " " + new LevenshteinDistance().apply("ab", "cd"));
    }
}
