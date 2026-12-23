// jars: commonmark-0.24.0
import org.commonmark.parser.*; import org.commonmark.renderer.html.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonmarkSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(HtmlRenderer.builder().build().render(Parser.builder().build().parse("# Hi *there*\n\n- a\n- b `c`\n\n> q\n\n[l](http://x.y \"t\") <b>\n\n```java\nint x;\n```\n")));
    }
}
