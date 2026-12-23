// jars: plexus-interpolation-1.29
import org.codehaus.plexus.interpolation.*; import java.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class PlexusInterpolationSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var i = new RegexBasedInterpolator(); i.addValueSource(new MapBasedValueSource(Map.of("a", "1", "b", "${a}2"))); p(i.interpolate("x${b}y${c}"));
    }
}
