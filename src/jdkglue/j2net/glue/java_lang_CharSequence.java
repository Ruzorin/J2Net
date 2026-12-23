package j2net.glue;
import java.util.stream.IntStream;
public final class java_lang_CharSequence {
    public static IntStream chars(CharSequence s) { return IntStream.range(0, s.length()).map(s::charAt); }
    public static IntStream codePoints(CharSequence s) { return java_lang_String.codePoints(s.toString()); }
}
