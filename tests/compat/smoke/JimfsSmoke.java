// jars: jimfs-1.3.0 guava-33.5.0-jre failureaccess-1.0.3
import com.google.common.jimfs.*; import java.nio.file.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JimfsSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var fs = Jimfs.newFileSystem(Configuration.unix());
        var f = fs.getPath("/a/b");
        Files.createDirectories(f);
        Files.writeString(f.resolve("x.txt"), "hi");
        p(Files.readString(f.resolve("x.txt")) + Files.exists(f.resolve("y")) + f.resolve("../c").normalize());
    }
}
