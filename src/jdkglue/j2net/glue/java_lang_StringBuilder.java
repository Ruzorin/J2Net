package j2net.glue;
import java.util.stream.IntStream;
public final class java_lang_StringBuilder {
    public static IntStream chars(StringBuilder s) { return java_lang_String.chars(s.toString()); }
    public static IntStream codePoints(StringBuilder s) { return java_lang_String.codePoints(s.toString()); }
}
