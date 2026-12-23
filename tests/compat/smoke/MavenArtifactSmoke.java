// jars: maven-artifact-3.0 plexus-utils-3.6.0
import org.apache.maven.artifact.versioning.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class MavenArtifactSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(new DefaultArtifactVersion("1.2.3-beta").compareTo(new DefaultArtifactVersion("1.2.3")));
        p(VersionRange.createFromVersionSpec("[1.0,2.0),[3,)").containsVersion(new DefaultArtifactVersion("2.5")) + "" + new ComparableVersion("1.0-rc1").compareTo(new ComparableVersion("1.0-alpha-2")));
    }
}
