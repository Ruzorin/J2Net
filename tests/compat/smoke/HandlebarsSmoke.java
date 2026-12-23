// jars: handlebars-4.3.0 slf4j-api-1.7.36
import com.github.jknack.handlebars.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class HandlebarsSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(new Handlebars().compileInline("Hi {{name}}{{#each xs}} {{@index}}:{{this}}{{/each}} {{{raw}}}{{raw}}").apply(Map.of("name", "Al", "xs", List.of("p", "q"), "raw", "<i>")));
    }
}
