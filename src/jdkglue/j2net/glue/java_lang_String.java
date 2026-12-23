// String methods that need JDK classes (full JDK mode). Static, the receiver is the first parameter.
package j2net.glue;

import java.nio.*;
import java.nio.charset.*;
import java.util.*;
import java.util.regex.Pattern;
import java.util.stream.*;

public final class java_lang_String {
    public static final Comparator<String> CASE_INSENSITIVE_ORDER = (Comparator<String> & java.io.Serializable) String::compareToIgnoreCase;
    static byte[] encode(String s, Charset cs, CodingErrorAction a) throws CharacterCodingException {
        ByteBuffer b = cs.newEncoder().onMalformedInput(a).onUnmappableCharacter(a).encode(CharBuffer.wrap(s.toCharArray()));
        return Arrays.copyOf(b.array(), b.limit());
    }
    static String decode(byte[] v, int off, int len, Charset cs, CodingErrorAction a) throws CharacterCodingException {
        Objects.checkFromIndexSize(off, len, v.length);
        CharBuffer b = cs.newDecoder().onMalformedInput(a).onUnmappableCharacter(a).decode(ByteBuffer.wrap(v, off, len));
        return b.toString();
    }
    private static Charset lookup(String n) throws java.io.UnsupportedEncodingException {
        try { return Charset.forName(n); } catch (UnsupportedCharsetException | IllegalCharsetNameException e) { throw new java.io.UnsupportedEncodingException(n); }
    }
    public static byte[] getBytes(String s, Charset cs) { try { return cs == StandardCharsets.UTF_8 ? s.getBytes() : encode(s, cs, CodingErrorAction.REPLACE); } catch (CharacterCodingException e) { throw new Error(e); } }
    public static byte[] getBytes(String s, String cs) throws java.io.UnsupportedEncodingException { return getBytes(s, lookup(cs)); }
    public static String _new(byte[] b, int off, int len, Charset cs) { try { return decode(b, off, len, cs, CodingErrorAction.REPLACE); } catch (CharacterCodingException e) { throw new Error(e); } }
    public static String _new(byte[] b, Charset cs) { return _new(b, 0, b.length, cs); }
    public static String _new(byte[] b, int off, int len) { return _new(b, off, len, StandardCharsets.UTF_8); }
    public static String _new(byte[] b, String cs) throws java.io.UnsupportedEncodingException { return _new(b, 0, b.length, lookup(cs)); }
    public static String _new(byte[] b, int off, int len, String cs) throws java.io.UnsupportedEncodingException { return _new(b, off, len, lookup(cs)); }
    public static String _new(byte[] b, byte coder) {
        char[] c = new char[coder == 0 ? b.length : b.length / 2];
        for (int i = 0; i < c.length; i++) c[i] = coder == 0 ? (char) (b[i] & 0xff) : JLA.I.uncheckedGetUTF16Char(b, i);
        return new String(c);
    }
    public static String _new(byte[] b, int hi, int off, int len) { char[] c = new char[len]; for (int i = 0; i < len; i++) c[i] = (char) (hi << 8 | b[off + i] & 0xff); return new String(c); }
    public static String _new(int[] cp, int off, int n) { StringBuilder sb = new StringBuilder(); for (int i = 0; i < n; i++) sb.appendCodePoint(cp[off + i]); return sb.toString(); }
    public static boolean isLatin1(String s) { for (int i = 0; i < s.length(); i++) if (s.charAt(i) > 255) return false; return true; }
    public static byte coder(String s) { return (byte) (isLatin1(s) ? 0 : 1); }
    public static byte[] value(String s) {
        boolean l = isLatin1(s); byte[] b = new byte[l ? s.length() : 2 * s.length()];
        for (int i = 0; i < s.length(); i++) if (l) b[i] = (byte) s.charAt(i); else JLA.I.uncheckedPutCharUTF16(b, i, s.charAt(i));
        return b;
    }
    public static IntStream chars(String s) { return IntStream.range(0, s.length()).map(s::charAt); }
    public static IntStream codePoints(String s) { return s.codePointCount(0, s.length()) == s.length() ? chars(s) : IntStream.of(cps(s)); }
    private static int[] cps(String s) { int[] r = new int[s.codePointCount(0, s.length())]; for (int i = 0, k = 0; i < s.length(); k++) { r[k] = s.codePointAt(i); i += Character.charCount(r[k]); } return r; }
    public static Stream<String> lines(String s) {
        List<String> l = new ArrayList<>(); int st = 0, n = s.length();
        for (int i = 0; i < n; i++) { char c = s.charAt(i); if (c == '\n' || c == '\r') { l.add(s.substring(st, i)); if (c == '\r' && i + 1 < n && s.charAt(i + 1) == '\n') i++; st = i + 1; } }
        if (st < n) l.add(s.substring(st));
        return l.stream();
    }
    public static String format(String f, Object... a) { return new Formatter().format(f, a).toString(); }
    public static String format(Locale l, String f, Object... a) { return new Formatter(l).format(f, a).toString(); }
    public static String formatted(String f, Object... a) { return new Formatter().format(f, a).toString(); }
    public static String join(CharSequence d, Iterable<? extends CharSequence> e) { StringJoiner j = new StringJoiner(d); for (CharSequence c : e) j.add(c); return j.toString(); }
    public static boolean matches(String s, String re) { return Pattern.matches(re, s); }
    public static String replaceAll(String s, String re, String r) { return Pattern.compile(re).matcher(s).replaceAll(r); }
    public static String replaceFirst(String s, String re, String r) { return Pattern.compile(re).matcher(s).replaceFirst(r); }
    public static String[] split(String s, String re) { return split(s, re, 0); }
    public static String[] split(String s, String re, int limit) {
        boolean plain = re.length() == 1 && ".$|()[{^?*+\\".indexOf(re.charAt(0)) < 0 && !Character.isSurrogate(re.charAt(0));
        if (!plain) return Pattern.compile(re).split(s, limit);
        List<String> l = new ArrayList<>(); int st = 0, i;
        while ((i = s.indexOf(re, st)) >= 0 && (limit <= 0 || l.size() < limit - 1)) { l.add(s.substring(st, i)); st = i + 1; }
        if (st == 0) return new String[] {s};
        l.add(s.substring(st));
        int n = l.size(); if (limit == 0) while (n > 0 && l.get(n - 1).isEmpty()) n--;
        return l.subList(0, n).toArray(new String[n]);
    }
    public static String[] splitWithDelimiters(String s, String re, int limit) { return Pattern.compile(re).splitWithDelimiters(s, limit); }
    public static String toLowerCase(String s, Locale l) { return s.toLowerCase(); }
    public static String toUpperCase(String s, Locale l) { return s.toUpperCase(); }
    public static Optional<String> describeConstable(String s) { return Optional.of(s); }
}
