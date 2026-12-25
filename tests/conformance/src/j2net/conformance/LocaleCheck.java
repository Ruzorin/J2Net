package j2net.conformance;

import java.util.*;

/** Everything that follows the default locale: String.format/formatted/printf, toUpperCase/toLowerCase; then many explicit locales. */
public final class LocaleCheck {
    static String hex(String s) { var sb = new StringBuilder(); for (char c : s.toCharArray()) if (c >= 32 && c < 127) sb.append(c); else sb.append("\\u").append(Integer.toHexString(c)); return sb.toString(); }
    static void p(String s) { System.out.println(hex(s)); }
    static void numbers() {
        p(String.format("%.2f %,d %,.3f %(,.1f %e %.3g %g %s %d %x %05d %08.2f %+,d", 3.7, 1234567, -9876543.21, -1234.5, 12345.678, 0.00012345, 1e10, 2.5, -42, 255, 42, -3.14159, 5000));
        p("%.1f|%10.3f|%-10.2f|%,.0f".formatted(0.05, 2.5, 2.5, 1e15));
        p(String.format("%s %S %b %c %n%%", "title", "title i", true, 'i').replace("\n", "/"));
        System.out.printf("%.0f%n", 12.0); System.out.println(hex(String.format((Locale) null, "%,.2f", 1234.5)));
    }
    static void cases() {
        for (String s : "title TITLE Istanbul ISTANBUL stra\u00dfe \u0130\u0131iI \u039f\u0394\u039f\u03a3 \u03a3 a\u03a3b \u01c5 \ufb01n I\u0307 i\u0307 \u0149 J\u0301".split(" ")) p(s.toUpperCase() + " " + s.toLowerCase());
        p("Title".equalsIgnoreCase("TITLE") + " " + "I\u0131".toUpperCase(Locale.ROOT) + " " + "I".toLowerCase(Locale.ROOT));
    }
    public static void main(String[] a) {
        p("default " + Locale.getDefault() + " " + Locale.getDefault(Locale.Category.DISPLAY) + " " + Locale.getDefault(Locale.Category.FORMAT));
        numbers(); cases();
        for (String t : "tr de en fr sv ar-EG ar-MA hi hi-IN mr fa bn ne pt-BR pt-PT de-CH de-AT it-CH es es-MX en-IN en-ZA pl ru uk az lt el ja zh-TW und my dz nb-NO fr-CA kk-KZ".split(" ")) {
            var l = Locale.forLanguageTag(t); Locale.setDefault(l);
            p(t + " " + l + " " + l.toLanguageTag() + " " + Locale.getDefault());
            numbers(); cases(); p(String.format(Locale.US, "%,.2f", 1234.5) + String.format(l, "%,.2f", 1234.5));
        }
        Locale.setDefault(Locale.Category.FORMAT, Locale.GERMANY); Locale.setDefault(Locale.Category.DISPLAY, Locale.US);
        p(String.format("%.1f", 1.5) + " " + Locale.getDefault() + " " + Locale.getDefault(Locale.Category.FORMAT));
        int h = 0; for (int c = 0; c < 65536; c++) { if (c >= 0xd800 && c < 0xe000) continue; String s = "" + (char) c; h = h * 31 + s.toUpperCase(Locale.ROOT).hashCode() * 7 + s.toLowerCase(Locale.ROOT).hashCode(); if (c % 1024 == 1023) System.out.println(c + " " + h); }
    }
}
