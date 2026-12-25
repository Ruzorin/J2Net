package j2net.conformance;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.util.*;

/** Byte streams in memory and on files, readers and writers over them, and Files.newInputStream/newOutputStream/copy. */
public final class StreamCheck {
    interface Op { Object run() throws Exception; }
    static Path d;
    static void p(String n, Op f) { String r; try { r = String.valueOf(f.run()); } catch (Exception e) { r = e.getClass().getName() + ": " + e.getMessage(); } System.out.println(n + " = " + r.replace(d.toString(), "").replace('\\', '/')); }
    static byte[] data(int n) { var b = new byte[n]; new Random(n).nextBytes(b); return b; }
    /** hands out bytes one by one, as a class that overrides read() only */
    static class Slow extends InputStream { int i; final int n; Slow(int n) { this.n = n; } public int read() { return i < n ? (i++ * 7) & 255 : -1; } }
    static class Count extends OutputStream { int calls, bytes; public void write(int b) { bytes++; } public void write(byte[] b, int o, int l) { calls++; bytes += l; } }
    public static void main(String[] a) throws Exception {
        d = Files.createTempDirectory("streams"); var f = d.resolve("f");
        p("bytes", () -> { var o = new ByteArrayOutputStream(); o.write(300); o.write(data(100)); o.write(data(10), 2, 3); var i = new ByteArrayInputStream(o.toByteArray()); return o.size() + " " + i.read() + " " + i.available() + " " + i.skip(5) + " " + Arrays.hashCode(i.readNBytes(20)) + " " + Arrays.hashCode(i.readAllBytes()) + " " + i.read() + " " + i.read(new byte[3]); });
        p("mark", () -> { var i = new ByteArrayInputStream(new byte[] { 1, 2, 3, 4 }); i.read(); i.mark(0); i.read(); i.reset(); return i.read() + " " + i.markSupported() + " " + new Slow(1).markSupported(); });
        p("reset unsupported", () -> { new Slow(1).reset(); return 0; });
        p("own stream", () -> Arrays.hashCode(new Slow(10000).readAllBytes()) + " " + new Slow(100).skip(30) + " " + new Slow(5).read(new byte[10]) + " " + new Slow(5).readNBytes(new byte[10], 1, 9) + " " + new Slow(9000).transferTo(new ByteArrayOutputStream()));
        p("bounds", () -> new ByteArrayInputStream(new byte[4]).read(new byte[4], 2, 3));
        p("buffered out", () -> { var c = new Count(); try (var o = new BufferedOutputStream(c, 16)) { for (int i = 0; i < 40; i++) o.write(i); o.write(new byte[5]); o.write(new byte[50]); } return c.calls + " " + c.bytes; });
        p("buffered in", () -> { var i = new BufferedInputStream(new Slow(100), 8); var s = new StringBuilder(); i.mark(20); for (int k = 0; k < 12; k++) s.append(i.read()).append(','); i.reset(); return s + " " + i.read() + " " + i.skip(3) + " " + i.read(new byte[30]) + " " + i.readAllBytes().length; });
        p("closed", () -> { var i = new BufferedInputStream(new Slow(9)); i.close(); return i.read(); });
        p("text", () -> { var o = new ByteArrayOutputStream(); try (var w = new OutputStreamWriter(o, StandardCharsets.UTF_8)) { w.write("h\u00e9 \u20ac \ud83d\ude00\nx"); } try (var r = new BufferedReader(new InputStreamReader(new ByteArrayInputStream(o.toByteArray()), StandardCharsets.UTF_8))) { return o.size() + " " + r.readLine().length() + r.readLine() + r.readLine() + " " + o.toString(StandardCharsets.UTF_8).equals("h\u00e9 \u20ac \ud83d\ude00\nx"); } });
        p("latin1", () -> { var o = new ByteArrayOutputStream(); var w = new OutputStreamWriter(o, "ISO-8859-1"); w.write("\u00e9\u20ac"); w.flush(); return Arrays.toString(o.toByteArray()); });
        p("getBytes", () -> Arrays.toString("h\u00e9\u20ac".getBytes(StandardCharsets.UTF_8)) + Arrays.toString("h\u00e9\u20ac".getBytes("ISO-8859-1")) + new String(new byte[] { 104, -23 }, StandardCharsets.ISO_8859_1).length() + new String(new byte[] { 104, -61, -87 }, "UTF-8").equals("h\u00e9") + "\ud800".getBytes(StandardCharsets.UTF_8).length);
        p("getBytes bad", () -> "x".getBytes("nope"));
        p("bad charset", () -> new InputStreamReader(new Slow(1), "nope"));
        p("print stream", () -> { var o = new ByteArrayOutputStream(); var s = new PrintStream(o, true); s.print(1); s.print('c'); s.printf(Locale.ROOT, "%.2f", 1.5); s.flush(); return o; });
        p("Files streams", () -> { try (var o = Files.newOutputStream(f)) { o.write(data(20000)); o.write(7); } try (var i = Files.newInputStream(f)) { return Files.size(f) + " " + i.read() + " " + Arrays.hashCode(i.readAllBytes()) + " " + i.read(); } });
        p("Files append", () -> { try (var o = Files.newOutputStream(f, StandardOpenOption.APPEND)) { o.write(1); } return Files.size(f); });
        p("Files create_new", () -> Files.newOutputStream(f, StandardOpenOption.CREATE_NEW));
        p("Files no truncate", () -> { try (var o = Files.newOutputStream(f, StandardOpenOption.WRITE)) { o.write(1); } return Files.size(f); });
        p("Files missing", () -> Files.newInputStream(d.resolve("none")));
        p("copy in", () -> Files.copy(new Slow(3000), d.resolve("c")) + " " + Files.size(d.resolve("c")));
        p("copy in exists", () -> Files.copy(new Slow(3), d.resolve("c")) + "");
        p("copy in replace", () -> Files.copy(new Slow(3), d.resolve("c"), StandardCopyOption.REPLACE_EXISTING) + " " + Files.size(d.resolve("c")));
        p("copy out", () -> { var o = new ByteArrayOutputStream(); return Files.copy(f, o) + " " + o.size(); });
        p("file streams", () -> { String n = d.resolve("g").toString(); try (var o = new FileOutputStream(n)) { o.write(data(100)); } try (var o = new FileOutputStream(n, true)) { o.write(5); } try (var i = new FileInputStream(new File(n))) { return i.available() + " " + i.skip(98) + " " + i.read() + " " + i.read() + " " + i.read() + " " + i.read(); } });
        p("file missing", () -> new FileInputStream(d.resolve("no/x").toString()));
        p("file folder", () -> new FileOutputStream(d.toString()));
        p("file closed", () -> { var i = new FileInputStream(f.toString()); i.close(); return i.read(); });
        for (String n : new String[] { "f", "c", "g" }) Files.delete(d.resolve(n)); Files.delete(d);
    }
}
