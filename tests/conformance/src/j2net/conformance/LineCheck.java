package j2net.conformance;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.util.*;

/** Everything that ends a line: the separator is the computer's (CR LF on Windows), printed here as numbers. */
public final class LineCheck {
    static void p(String n, byte[] b) { System.out.println(n + " " + Arrays.toString(b)); }
    static void p(String n, String s) { p(n, s.getBytes(StandardCharsets.UTF_8)); }
    public static void main(String[] a) throws Exception {
        p("lineSeparator", System.lineSeparator()); p("property", System.getProperty("line.separator"));
        p("%n", String.format("a%nb%n%%")); p("formatted", "%n".formatted()); p("escape", "x\ny\r\nz");
        var o = new ByteArrayOutputStream(); var s = new PrintStream(o, true);
        s.println("t"); s.println(1); s.println(2L); s.println('c'); s.println(true); s.println(1.5); s.println(2.5f); s.println(new char[] { 'q' }); s.println((Object) null); s.println(); s.printf("p%n"); s.print("no end\n"); s.flush();
        p("PrintStream", o.toByteArray());
        var w = new StringWriter(); var pw = new PrintWriter(w); pw.println("t"); pw.println(7); pw.println(); pw.printf("%d%n", 3); pw.flush(); p("PrintWriter", w.toString());
        w = new StringWriter(); var b = new BufferedWriter(w); b.write("l"); b.newLine(); b.write("m\n"); b.flush(); p("BufferedWriter", w.toString());
        Path f = Files.createTempFile("lines", ".txt");
        Files.write(f, List.of("one", "two")); p("Files.write", Files.readAllBytes(f)); System.out.println(Files.readAllLines(f));
        Files.writeString(f, "x\ny"); p("Files.writeString", Files.readAllBytes(f));
        try (var fw = Files.newBufferedWriter(f)) { fw.write("z"); fw.newLine(); } p("newBufferedWriter", Files.readAllBytes(f));
        Files.delete(f);
        System.out.printf("end%n"); System.out.println(List.of("a", "b"));
    }
}
