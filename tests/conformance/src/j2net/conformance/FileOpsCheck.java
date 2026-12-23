package j2net.conformance;

import java.io.IOException;
import java.nio.file.*;
import java.nio.file.attribute.*;
import java.util.*;

/** Every operation that can destroy a file: each one runs in its own fresh folder, and the complete folder is printed afterwards,
 *  so that a file that was overwritten, truncated or deleted shows up. No step depends on an earlier one. */
public final class FileOpsCheck {
    static Path root; static int n;
    interface Op { Object run(Path d) throws Exception; }
    static String tree(Path d) throws IOException {
        var l = new TreeMap<String, String>();
        for (Path p : Files.walk(d).toList()) {
            if (p.equals(d)) continue;
            l.put(d.relativize(p).toString().replace('\\', '/'), Files.isDirectory(p) ? "/" : "'" + Files.readString(p).replace('\n', '/') + "'");
        }
        return l.toString();
    }
    /** a, b: files; e: empty folder; full/x: folder with a file */
    static void op(String name, Op f) throws IOException {
        Path d = root.resolve("t" + n++); Files.createDirectory(d); String r;
        Files.writeString(d.resolve("a"), "AAA"); Files.writeString(d.resolve("b"), "BBBBB"); Files.createDirectory(d.resolve("e")); Files.createDirectory(d.resolve("full")); Files.writeString(d.resolve("full/x"), "X");
        try { r = String.valueOf(f.run(d)); }
        catch (FileSystemException e) { r = e.getClass().getName() + " file=" + rel(d, e.getFile()) + " other=" + rel(d, e.getOtherFile()); }
        catch (Exception e) { r = e.getClass().getName(); }
        System.out.println(name + ": " + r.replace(d.toString(), "") + "  " + tree(d));
    }
    static String rel(Path d, String s) { return s == null ? null : s.replace(d.toString(), "").replace('\\', '/'); }
    static final StandardCopyOption REPLACE = StandardCopyOption.REPLACE_EXISTING, ATTRS = StandardCopyOption.COPY_ATTRIBUTES, ATOMIC = StandardCopyOption.ATOMIC_MOVE;

    public static void main(String[] args) throws Exception {
        root = Files.createTempDirectory("fileops");
        op("move to new", d -> { Files.move(d.resolve("a"), d.resolve("c")); return "ok"; });
        op("move onto file", d -> Files.move(d.resolve("a"), d.resolve("b")));
        op("move onto file, replace", d -> { Files.move(d.resolve("a"), d.resolve("b"), REPLACE); return "ok"; });
        op("move onto file, atomic", d -> { Files.move(d.resolve("a"), d.resolve("b"), ATOMIC); return "ok"; });
        op("move onto itself", d -> { Files.move(d.resolve("a"), d.resolve("a")); return "ok"; });
        op("move onto itself, replace", d -> { Files.move(d.resolve("a"), d.resolve("a"), REPLACE); return "ok"; });
        op("move onto empty folder", d -> Files.move(d.resolve("a"), d.resolve("e")));
        op("move onto empty folder, replace", d -> { Files.move(d.resolve("a"), d.resolve("e"), REPLACE); return "ok"; });
        op("move onto full folder, replace", d -> Files.move(d.resolve("a"), d.resolve("full"), REPLACE));
        op("move folder to new", d -> { Files.move(d.resolve("full"), d.resolve("g")); return "ok"; });
        op("move folder onto file", d -> Files.move(d.resolve("full"), d.resolve("b")));
        op("move folder onto file, replace", d -> { Files.move(d.resolve("full"), d.resolve("b"), REPLACE); return "ok"; });
        op("move folder onto empty folder", d -> Files.move(d.resolve("full"), d.resolve("e")));
        op("move folder onto empty folder, replace", d -> { Files.move(d.resolve("full"), d.resolve("e"), REPLACE); return "ok"; });
        op("move folder onto full folder, replace", d -> Files.move(d.resolve("e"), d.resolve("full"), REPLACE));
        op("move missing onto file", d -> Files.move(d.resolve("zz"), d.resolve("b")));
        op("move missing onto file, replace", d -> Files.move(d.resolve("zz"), d.resolve("b"), REPLACE));
        op("move into missing folder", d -> Files.move(d.resolve("a"), d.resolve("no/a")));
        op("copy to new", d -> { Files.copy(d.resolve("a"), d.resolve("c")); return "ok"; });
        op("copy onto file", d -> Files.copy(d.resolve("a"), d.resolve("b")));
        op("copy onto file, replace", d -> { Files.copy(d.resolve("a"), d.resolve("b"), REPLACE); return "ok"; });
        op("copy onto itself", d -> { Files.copy(d.resolve("a"), d.resolve("a")); return "ok"; });
        op("copy onto itself, replace", d -> { Files.copy(d.resolve("a"), d.resolve("a"), REPLACE); return "ok"; });
        op("copy onto empty folder, replace", d -> { Files.copy(d.resolve("a"), d.resolve("e"), REPLACE); return "ok"; });
        op("copy onto full folder, replace", d -> Files.copy(d.resolve("a"), d.resolve("full"), REPLACE));
        op("copy folder", d -> { Files.copy(d.resolve("full"), d.resolve("g")); return "ok"; });
        op("copy folder onto file", d -> Files.copy(d.resolve("full"), d.resolve("b")));
        op("copy missing onto file, replace", d -> Files.copy(d.resolve("zz"), d.resolve("b"), REPLACE));
        op("copy with attributes", d -> { var t = FileTime.fromMillis(1700000000000L); Files.setLastModifiedTime(d.resolve("a"), t); Files.copy(d.resolve("a"), d.resolve("c"), ATTRS); return Files.getLastModifiedTime(d.resolve("c")).toMillis(); });
        op("copy with attributes onto file", d -> Files.copy(d.resolve("a"), d.resolve("b"), ATTRS));
        op("copy with attributes, replace", d -> { Files.copy(d.resolve("a"), d.resolve("b"), ATTRS, REPLACE); return "ok"; });
        op("delete file", d -> { Files.delete(d.resolve("a")); return "ok"; });
        op("delete empty folder", d -> { Files.delete(d.resolve("e")); return "ok"; });
        op("delete full folder", d -> { Files.delete(d.resolve("full")); return "ok"; });
        op("deleteIfExists full folder", d -> Files.deleteIfExists(d.resolve("full")));
        op("delete missing", d -> { Files.delete(d.resolve("zz")); return "ok"; });
        op("deleteIfExists", d -> Files.deleteIfExists(d.resolve("a")) + " " + Files.deleteIfExists(d.resolve("a")));
        op("write", d -> { Files.writeString(d.resolve("b"), "1"); return "ok"; });
        op("write create_new onto file", d -> Files.writeString(d.resolve("b"), "1", StandardOpenOption.CREATE_NEW));
        op("write create_new", d -> { Files.writeString(d.resolve("c"), "1", StandardOpenOption.CREATE_NEW); return "ok"; });
        op("write append", d -> { Files.writeString(d.resolve("b"), "1", StandardOpenOption.APPEND); return "ok"; });
        op("write append missing", d -> Files.writeString(d.resolve("zz"), "1", StandardOpenOption.APPEND));
        op("write without truncate", d -> { Files.writeString(d.resolve("b"), "1", StandardOpenOption.WRITE); return "ok"; });
        op("write create without truncate", d -> { Files.writeString(d.resolve("b"), "1", StandardOpenOption.CREATE); return "ok"; });
        op("write truncate", d -> { Files.writeString(d.resolve("b"), "1", StandardOpenOption.WRITE, StandardOpenOption.TRUNCATE_EXISTING); return "ok"; });
        op("write truncate missing", d -> Files.writeString(d.resolve("zz"), "1", StandardOpenOption.WRITE, StandardOpenOption.TRUNCATE_EXISTING));
        op("write onto folder", d -> Files.writeString(d.resolve("e"), "1"));
        op("write lines", d -> { Files.write(d.resolve("b"), List.of("l1", "l2")); return "ok"; });
        op("createFile onto file", d -> Files.createFile(d.resolve("a")));
        op("createDirectory onto file", d -> Files.createDirectory(d.resolve("a")));
        op("createDirectories onto file", d -> Files.createDirectories(d.resolve("a")));
        // java.io.File: true or false instead of exceptions
        op("renameTo new", d -> d.resolve("a").toFile().renameTo(d.resolve("c").toFile()));
        op("renameTo file", d -> d.resolve("a").toFile().renameTo(d.resolve("b").toFile()));
        op("renameTo itself", d -> d.resolve("a").toFile().renameTo(d.resolve("a").toFile()));
        op("renameTo empty folder", d -> d.resolve("a").toFile().renameTo(d.resolve("e").toFile()));
        op("renameTo missing folder", d -> d.resolve("a").toFile().renameTo(d.resolve("no/a").toFile()));
        op("rename folder to new", d -> d.resolve("full").toFile().renameTo(d.resolve("g").toFile()));
        op("rename folder to file", d -> d.resolve("full").toFile().renameTo(d.resolve("b").toFile()));
        op("rename folder to empty folder", d -> d.resolve("full").toFile().renameTo(d.resolve("e").toFile()));
        op("rename folder to full folder", d -> d.resolve("e").toFile().renameTo(d.resolve("full").toFile()));
        op("rename missing", d -> d.resolve("zz").toFile().renameTo(d.resolve("b").toFile()));
        op("File.delete", d -> d.resolve("a").toFile().delete() + " " + d.resolve("e").toFile().delete() + " " + d.resolve("full").toFile().delete() + " " + d.resolve("zz").toFile().delete());
        op("FileWriter", d -> { try (var w = new java.io.FileWriter(d.resolve("b").toString())) { w.write("1"); } return "ok"; });
        op("FileWriter append", d -> { try (var w = new java.io.FileWriter(d.resolve("b").toString(), true)) { w.write("1"); } return "ok"; });
        op("BufferedWriter", d -> { try (var w = Files.newBufferedWriter(d.resolve("b"))) { w.write("1"); } return "ok"; });
        op("BufferedWriter create_new onto file", d -> { try (var w = Files.newBufferedWriter(d.resolve("b"), StandardOpenOption.CREATE_NEW)) { w.write("1"); } return "ok"; });
        op("BufferedWriter create without truncate", d -> { try (var w = Files.newBufferedWriter(d.resolve("b"), StandardOpenOption.CREATE)) { w.write("1"); } return "ok"; });
        for (Path p : Files.walk(root).sorted(Comparator.reverseOrder()).toList()) Files.delete(p);
        System.out.println(Files.exists(root));
    }
}
