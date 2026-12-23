// jars: org.eclipse.jgit-5.12.0.202106070339-r slf4j-api-1.7.36 JavaEWAH-1.1.7
import org.eclipse.jgit.lib.*; import org.eclipse.jgit.diff.*; import java.io.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JGitSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var f = new ObjectInserter.Formatter();
        p(f.idFor(Constants.OBJ_BLOB, "hello\n".getBytes()).name());
        var a = new RawText("a\nb\nc\n".getBytes());
        var b = new RawText("a\nx\nc\n".getBytes());
        var o = new ByteArrayOutputStream();
        var e = new HistogramDiff().diff(RawTextComparator.DEFAULT, a, b);
        new DiffFormatter(o).format(e, a, b);
        p(o);
    }
}
