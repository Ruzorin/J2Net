// jars: maven-model-3.0 plexus-utils-3.6.0
import org.apache.maven.model.io.xpp3.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class MavenModelSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var m = new MavenXpp3Reader().read(new StringReader("<project><modelVersion>4.0.0</modelVersion><groupId>g</groupId><artifactId>a</artifactId><version>1</version><dependencies><dependency><groupId>x</groupId></dependency></dependencies></project>"));
        p(m.getId() + m.getDependencies().size());
        var w = new StringWriter();
        new MavenXpp3Writer().write(w, m);
        p(w);
    }
}
