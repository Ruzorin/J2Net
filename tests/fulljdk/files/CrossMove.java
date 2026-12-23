import java.nio.file.*;
import java.nio.file.attribute.*;

/** Move and copy between two file systems (arguments: a folder on each). The source must survive every failure. */
public class CrossMove {
    static String show(Path d) throws Exception { var sb = new StringBuilder("{"); for (Path p : Files.walk(d).sorted().toList()) if (!p.equals(d)) sb.append(d.relativize(p)).append(Files.isDirectory(p) ? "/ " : "='" + Files.readString(p) + "' " + PosixFilePermissions.toString(Files.getPosixFilePermissions(p)) + " " + Files.getLastModifiedTime(p).toMillis() + " "); return sb.append("}").toString(); }
    interface Op { void run(Path a, Path b) throws Exception; }
    static int n; static Path A, B;
    static void op(String name, Op f) throws Exception {
        Path a = Files.createDirectories(A.resolve("c" + n)), b = Files.createDirectories(B.resolve("c" + n++)); var t = FileTime.fromMillis(1600000000000L);
        Files.writeString(a.resolve("f"), "SOURCE"); Files.setPosixFilePermissions(a.resolve("f"), PosixFilePermissions.fromString("rw-r-----")); Files.setLastModifiedTime(a.resolve("f"), t);
        Files.writeString(b.resolve("g"), "TARGET"); Files.setLastModifiedTime(b.resolve("g"), t); Files.createDirectories(a.resolve("dir")); Files.writeString(a.resolve("dir/x"), "X"); Files.setLastModifiedTime(a.resolve("dir/x"), t); Files.createDirectories(a.resolve("empty"));
        String r = "ok"; try { f.run(a, b); } catch (Throwable e) { r = e.getClass().getName(); }
        System.out.println(name + ": " + r + " " + show(a) + " -> " + show(b));
    }
    public static void main(String[] x) throws Exception {
        A = Files.createTempDirectory(Path.of(x[0]), "j2n"); B = Files.createTempDirectory(Path.of(x[1]), "j2n"); var R = StandardCopyOption.REPLACE_EXISTING;
        op("move", (a, b) -> Files.move(a.resolve("f"), b.resolve("n")));
        op("move onto file", (a, b) -> Files.move(a.resolve("f"), b.resolve("g")));
        op("move onto file, replace", (a, b) -> Files.move(a.resolve("f"), b.resolve("g"), R));
        op("move atomic", (a, b) -> Files.move(a.resolve("f"), b.resolve("n"), StandardCopyOption.ATOMIC_MOVE));
        op("move empty folder", (a, b) -> Files.move(a.resolve("empty"), b.resolve("n")));
        op("move full folder", (a, b) -> Files.move(a.resolve("dir"), b.resolve("n")));
        op("move into missing folder", (a, b) -> Files.move(a.resolve("f"), b.resolve("no/n")));
        op("copy with attributes", (a, b) -> Files.copy(a.resolve("f"), b.resolve("n"), StandardCopyOption.COPY_ATTRIBUTES));
        op("renameTo", (a, b) -> { if (!a.resolve("f").toFile().renameTo(b.resolve("n").toFile())) throw new RuntimeException("false"); });
        for (Path d : new Path[] { A, B }) for (Path p : Files.walk(d).sorted(java.util.Comparator.reverseOrder()).toList()) Files.delete(p);
    }
}
