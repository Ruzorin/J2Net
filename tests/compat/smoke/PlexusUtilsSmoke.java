// jars: plexus-utils-4.0.2
import org.codehaus.plexus.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class PlexusUtilsSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(StringUtils.capitalizeFirstLetter("ab") + StringUtils.join(new Object[] {1, 2}, "+") + SelectorUtils.matchPath("**/*.java", "a/b/C.java") + PathTool.getRelativePath("/a", "/a/b/c.x"));
    }
}
