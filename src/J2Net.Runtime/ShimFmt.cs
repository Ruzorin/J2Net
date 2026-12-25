// JDK shim: Double/Float toString (JDK 19+ shortest-decimal spec), java.util.Formatter (String.format / printf,
// Locale.ROOT style: '.' decimal point, ',' grouping, HALF_UP rounding of the shortest decimal digits as FormattedFloatingDecimal
// does), and java.util.regex-compatible split/replaceAll/matches on top of System.Text.RegularExpressions.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace java.util
{
    public class IllegalFormatException : java.lang.IllegalArgumentException { public IllegalFormatException(string? m) : base(m) { } }
    public class MissingFormatArgumentException : IllegalFormatException { public MissingFormatArgumentException(string s) : base("Format specifier '" + s + "'") { } }
    public class UnknownFormatConversionException : IllegalFormatException { public UnknownFormatConversionException(string s) : base("Conversion = '" + s + "'") { } }
    public class IllegalFormatConversionException : IllegalFormatException { public IllegalFormatConversionException(char c, Type t) : base(c + " != " + J2Net.Rt.JClass.getName(t)) { } }
    public class MissingFormatWidthException : IllegalFormatException { public MissingFormatWidthException(string s) : base(s) { } }
    public class IllegalFormatPrecisionException : IllegalFormatException { public IllegalFormatPrecisionException(int p) : base(p.ToString(CultureInfo.InvariantCulture)) { } }
    public class FormatFlagsConversionMismatchException : IllegalFormatException { public FormatFlagsConversionMismatchException(string f, char c) : base("Conversion = " + c + ", Flags = " + f) { } }
    public class IllegalFormatFlagsException : IllegalFormatException { public IllegalFormatFlagsException(string f) : base("Flags = '" + f + "'") { } }
}

namespace java.util.regex
{
    public class PatternSyntaxException : java.lang.IllegalArgumentException { public PatternSyntaxException(string? m) : base(m) { } }
}

namespace J2Net
{
    public static partial class Rt
    {
        /// shortest decimal digits of a finite positive double/float: value = d[0].d[1..] x 10^e (JDK 19+ Double.toString spec:
        /// shortest length that round-trips; when that length is 1, a closer 2-digit decimal is preferred, e.g. 4.9E-324)
        internal static (string D, int E) Shortest(double a, bool isFloat)
        {
            string r = isFloat ? ((float)a).ToString("R", CultureInfo.InvariantCulture) : a.ToString("R", CultureInfo.InvariantCulture);
            var (d, e) = ParseDigits(r);
            if (d.Length == 1)
            {
                string r2 = isFloat ? ((float)a).ToString("E1", CultureInfo.InvariantCulture) : a.ToString("E1", CultureInfo.InvariantCulture);
                bool rt = isFloat ? float.Parse(r2, CultureInfo.InvariantCulture) == (float)a : double.Parse(r2, CultureInfo.InvariantCulture) == a;
                if (rt) { var (d2, e2) = ParseDigits(r2); if (d2.Length == 2) return (d2, e2); }
            }
            return (d, e);
        }
        static (string D, int E) ParseDigits(string r)
        {
            int ei = r.IndexOfAny(new[] { 'E', 'e' });
            string m = ei < 0 ? r : r[..ei];
            int exp = ei < 0 ? 0 : int.Parse(r[(ei + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            int dot = m.IndexOf('.');
            string digits = dot < 0 ? m : m.Remove(dot, 1);
            int point = dot < 0 ? m.Length : dot;
            int e = point - 1 + exp;
            int lead = 0; while (lead < digits.Length - 1 && digits[lead] == '0') { lead++; e--; }
            digits = digits[lead..].TrimEnd('0');
            if (digits.Length == 0) digits = "0";
            return (digits, e);
        }

        static string JavaFpString(double d, bool isFloat)
        {
            if (double.IsNaN(d)) return "NaN";
            if (double.IsInfinity(d)) return d > 0 ? "Infinity" : "-Infinity";
            if (d == 0) return 1 / d < 0 ? "-0.0" : "0.0";
            var (D, e) = Shortest(Math.Abs(d), isFloat);
            var sb = new StringBuilder();
            if (d < 0) sb.Append('-');
            double a = Math.Abs(d);
            if (a >= 1e-3 && a < 1e7)
            {
                if (e >= 0)
                {
                    sb.Append(D.Length > e + 1 ? D[..(e + 1)] : D.PadRight(e + 1, '0')).Append('.');
                    sb.Append(D.Length > e + 1 ? D[(e + 1)..] : "0");
                }
                else sb.Append("0.").Append('0', -e - 1).Append(D);
            }
            else
            {
                sb.Append(D[0]).Append('.').Append(D.Length > 1 ? D[1..] : "0").Append('E').Append(e.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static partial class JDouble
        {
            public static readonly Type TYPE = typeof(Refl.PDouble);   // primitive class
            public const double MAX_VALUE = double.MaxValue, MIN_VALUE = double.Epsilon, POSITIVE_INFINITY = double.PositiveInfinity, NEGATIVE_INFINITY = double.NegativeInfinity, NaN = double.NaN;
            public static object valueOf(double d) => d;
            public static object valueOf(string s) => parseDouble(s);
            public static double doubleValue(object o) => o is double d ? d : JNumber.doubleValue(o);
            public static int intValue(object o) => JNumber.intValue(o);
            public static long longValue(object o) => JNumber.longValue(o);
            public static float floatValue(object o) => JNumber.floatValue(o);
            public static int hashCode(double d) { long b = doubleToLongBits(d); return (int)(b ^ (long)((ulong)b >> 32)); }
            public static int hashCode(object o) => hashCode((double)Nn(o)!);
            public static bool equals(object o, object? p) => Eq(Nn(o), p);
            public static long doubleToLongBits(double d) => BitConverter.DoubleToInt64Bits(double.IsNaN(d) ? double.NaN : d);
            public static long doubleToRawLongBits(double d) => BitConverter.DoubleToInt64Bits(d);
            public static double longBitsToDouble(long l) => BitConverter.Int64BitsToDouble(l);
            public static bool isNaN(double d) => double.IsNaN(d);
            public static bool isNaN(object o) => double.IsNaN((double)Nn(o)!);
            public static bool isInfinite(double d) => double.IsInfinity(d);
            public static bool isInfinite(object o) => double.IsInfinity((double)Nn(o)!);
            public static bool isFinite(double d) => double.IsFinite(d);
            public static double sum(double a, double b) => a + b;
            public static double max(double a, double b) => JMath.max(a, b);
            public static double min(double a, double b) => JMath.min(a, b);
            /// JDK: Double.compare: -0.0 < 0.0, NaN greatest
            public static int compare(double a, double b) { if (a < b) return -1; if (a > b) return 1; long x = doubleToLongBits(a), y = doubleToLongBits(b); return x == y ? 0 : x < y ? -1 : 1; }
            public static int compareTo(object a, object b) => compare((double)Nn(a)!, (double)Nn(b)!);
            public static string toString(double d) => JavaFpString(d, false);
            public static string toString(object o) => Str(Nn(o));
            /// [+-] digits [. digits] [e [+-] digits]
            internal static bool Decimal(string s)
            {
                int i = 0, d = 0; if (s[0] is '+' or '-') i++;
                while (i < s.Length && char.IsAsciiDigit(s[i])) { i++; d++; }
                if (i < s.Length && s[i] == '.') { i++; while (i < s.Length && char.IsAsciiDigit(s[i])) { i++; d++; } }
                if (d == 0) return false; if (i == s.Length) return true;
                if (s[i] is not ('e' or 'E')) return false; i++;
                if (i < s.Length && s[i] is ('+' or '-')) i++;
                int e = i; while (i < s.Length && char.IsAsciiDigit(s[i])) i++;
                return i > e && i == s.Length;
            }
            /// JDK: Double.parseDouble (FloatingDecimal.readJavaFormatString): trims whitespace, optional f/F/d/D suffix, NaN/Infinity
            public static double parseDouble(string? s)
            {
                if (s is null) throw new java.lang.NullPointerException();
                var t = JString.trim(s);
                var core = t.Length > 0 && t[^1] is 'f' or 'F' or 'd' or 'D' ? t[..^1] : t;
                switch (core) { case "NaN": case "+NaN": case "-NaN": return double.NaN; case "Infinity": case "+Infinity": return double.PositiveInfinity; case "-Infinity": return double.NegativeInfinity; }
                if (core.Length > 0 && Decimal(core) && double.TryParse(core, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return v;
                throw new java.lang.NumberFormatException(t.Length == 0 ? "empty String" : "For input string: \"" + s + "\"");
            }
        }
        public static partial class JFloat
        {
            public static readonly Type TYPE = typeof(Refl.PFloat);   // primitive class
            public const float MAX_VALUE = float.MaxValue, MIN_VALUE = float.Epsilon, POSITIVE_INFINITY = float.PositiveInfinity, NEGATIVE_INFINITY = float.NegativeInfinity, NaN = float.NaN;
            public static object valueOf(float f) => f;
            public static object valueOf(string s) => parseFloat(s);
            public static float floatValue(object o) => JNumber.floatValue(o);
            public static double doubleValue(object o) => JNumber.doubleValue(o);
            public static int intValue(object o) => JNumber.intValue(o);
            public static int floatToIntBits(float f) => BitConverter.SingleToInt32Bits(float.IsNaN(f) ? float.NaN : f);
            public static int floatToRawIntBits(float f) => BitConverter.SingleToInt32Bits(f);
            public static float intBitsToFloat(int i) => BitConverter.Int32BitsToSingle(i);
            public static int hashCode(float f) => floatToIntBits(f);
            public static int hashCode(object o) => floatToIntBits((float)Nn(o)!);
            public static bool equals(object o, object? p) => Eq(Nn(o), p);
            public static bool isNaN(float f) => float.IsNaN(f);
            public static bool isInfinite(float f) => float.IsInfinity(f);
            public static bool isFinite(float f) => float.IsFinite(f);
            public static float sum(float a, float b) => a + b;
            public static float max(float a, float b) => JMath.max(a, b);
            public static float min(float a, float b) => JMath.min(a, b);
            public static int compare(float a, float b) { if (a < b) return -1; if (a > b) return 1; int x = floatToIntBits(a), y = floatToIntBits(b); return x == y ? 0 : x < y ? -1 : 1; }
            public static int compareTo(object a, object b) => compare((float)Nn(a)!, (float)Nn(b)!);
            public static string toString(float f) => JavaFpString(f, true);
            public static string toString(object o) => Str(Nn(o));
            public static float parseFloat(string? s)
            {
                if (s is null) throw new java.lang.NullPointerException();
                var t = JString.trim(s);
                var core = t.Length > 0 && t[^1] is 'f' or 'F' or 'd' or 'D' ? t[..^1] : t;
                switch (core) { case "NaN": case "+NaN": case "-NaN": return float.NaN; case "Infinity": case "+Infinity": return float.PositiveInfinity; case "-Infinity": return float.NegativeInfinity; }
                if (core.Length > 0 && JDouble.Decimal(core) && float.TryParse(core, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return v;
                throw new java.lang.NumberFormatException(t.Length == 0 ? "empty String" : "For input string: \"" + s + "\"");
            }
        }

        /// java.util.Formatter subset with Java's exact output: %b %h %s %c %d %o %x %e %f %g %% %n, flags -#+ 0,( , width,
        /// precision, explicit (n$) and relative (<) argument indexes. Not supported: %a, %t (date/time), BigInteger/BigDecimal.
        public static class JFormat
        {
            /// the '-', '#', '+', ' ', '0', ',', '(' and '<' of one format specifier
            internal readonly struct Flags(int bits)
            {
                const string All = "-#+ 0,(<";
                internal static int Bit(char c) => All.IndexOf(c) is var i and >= 0 ? 1 << i : 0;
                public bool Contains(char c) => (bits & Bit(c)) != 0;
                public bool None => bits == 0;
            }
            [ThreadStatic] static StringBuilder? _spare;
            public static string Format(string fmt, object?[]? args) => Format(java.util.Locale.Format, fmt, args);
            public static string Format(java.util.Locale? locale, string fmt, object?[]? args)
            {
                args ??= new object?[] { null }; var sym = NumSymbols.Of(locale); bool plain = sym.Plain;
                var sb = _spare ?? new StringBuilder(); _spare = null; int pos = 0, ordinary = 0, last = -1;   // toString() of an argument may format, too
                try
                {
                    while (pos < fmt.Length)
                    {
                        int pct = fmt.IndexOf('%', pos);
                        if (pct < 0) { sb.Append(fmt, pos, fmt.Length - pos); break; }
                        sb.Append(fmt, pos, pct - pos);
                        // %[argument$][flags][width][.precision]conversion
                        int p = pct + 1, index = -1, bits = 0, width = -1, prec = -1; char conv = '\0';
                        if (p < fmt.Length && fmt[p] is >= '1' and <= '9') { int q = p, n = Number(fmt, ref q); if (q < fmt.Length && fmt[q] == '$') { index = n; p = q + 1; } }
                        for (; p < fmt.Length && Flags.Bit(fmt[p]) is var b and not 0; p++) bits |= b;
                        if (p < fmt.Length && fmt[p] is >= '1' and <= '9') width = Number(fmt, ref p);
                        if (p + 1 < fmt.Length && fmt[p] == '.' && char.IsDigit(fmt[p + 1])) { p++; prec = Number(fmt, ref p); }
                        if (p < fmt.Length) conv = fmt[p];
                        if (!char.IsAsciiLetter(conv) && conv != '%') throw new java.util.UnknownFormatConversionException(pct + 1 < fmt.Length ? fmt[pct + 1].ToString() : "%");
                        if (conv is 't' or 'T') throw new java.util.UnknownFormatConversionException(p + 1 < fmt.Length ? fmt.Substring(p, 2) : conv.ToString());   // NOTE: no date/time
                        pos = p + 1; var flags = new Flags(bits);
                        if (conv == 'n') { sb.Append(JSystem.NL); continue; }
                        if (conv == '%')
                        {
                            if (flags.Contains('-') && width < 0) throw new java.util.MissingFormatWidthException("%-%");
                            sb.Append(Justify("%", flags, width)); continue;
                        }
                        if ("bBhHsScCdoxXeEfgGaA".IndexOf(conv) < 0) throw new java.util.UnknownFormatConversionException(conv.ToString());
                        int idx = flags.Contains('<') ? last : index >= 0 ? index - 1 : ordinary++;
                        if (idx < 0 || idx >= args.Length) throw new java.util.MissingFormatArgumentException(fmt[pct..pos]);
                        last = idx;
                        if ((flags.Contains('-') || flags.Contains('0')) && width < 0) throw new java.util.MissingFormatWidthException(fmt[pct..pos]);
                        var arg = args[idx];
                        if (prec < 0 && bits == 0 && width < 0 && conv == 's') { sb.Append(Str(arg)); continue; }
                        if (prec < 0 && conv == 'd' && plain && bits == 0 && arg is int i) { AppendInt(sb, i, width); continue; }
                        sb.Append(One(conv, flags, width, prec, arg, sym));
                    }
                    return sb.ToString();
                }
                finally { if (sb.Capacity <= 4096) { sb.Clear(); _spare = sb; } }
            }
            static int Number(string s, ref int p)
            {
                long n = 0; int start = p; while (p < s.Length && s[p] is >= '0' and <= '9') { if (n < 1L << 40) n = n * 10 + s[p] - '0'; p++; }
                return n <= int.MaxValue ? (int)n : throw new OverflowException(s[start..p]);
            }
            static void AppendInt(StringBuilder sb, int v, int width)
            {
                Span<char> b = stackalloc char[11]; v.TryFormat(b, out int n, default, CultureInfo.InvariantCulture);
                if (width > n) sb.Append(' ', width - n); sb.Append(b[..n]);
            }

            static string Justify(string s, Flags flags, int width)
            {
                if (width <= s.Length) return s;
                return flags.Contains('-') ? s.PadRight(width) : s.PadLeft(width);
            }
            static string Up(string s, char conv) => char.IsUpper(conv) ? CaseMap.Upper(s, java.util.Locale.Format) : s;
            static string Trunc(string s, int prec) => prec >= 0 && prec < s.Length ? s[..prec] : s;

            static string One(char conv, Flags flags, int width, int prec, object? arg, NumSymbols sym)
            {
                switch (char.ToLowerInvariant(conv))
                {
                    case 'b': return Justify(Up(Trunc(arg is null ? "false" : arg is bool b ? (b ? "true" : "false") : "true", prec), conv), flags, width);
                    case 'h': return Justify(Up(Trunc(arg is null ? "null" : ((uint)Hash(arg)).ToString("x"), prec), conv), flags, width);
                    case 's':
                        if (flags.Contains('#')) throw new java.util.FormatFlagsConversionMismatchException("#", conv);
                        return Justify(Up(Trunc(Str(arg), prec), conv), flags, width);
                    case 'c':
                    {
                        if (prec >= 0) throw new java.util.IllegalFormatPrecisionException(prec);
                        string s = arg switch
                        {
                            null => "null", char c => c.ToString(), int i => char.ConvertFromUtf32(i), short sh => ((char)sh).ToString(), sbyte sb2 => ((char)(byte)sb2).ToString(),
                            _ => throw new java.util.IllegalFormatConversionException(conv, arg.GetType()),
                        };
                        return Justify(Up(s, conv), flags, width);
                    }
                    case 'd': case 'o': case 'x':
                    {
                        if (prec >= 0) throw new java.util.IllegalFormatPrecisionException(prec);
                        if (arg is null) return Justify("null", flags, width);
                        if (arg is java.math.BigInteger big)
                        {
                            if (conv != 'd') throw new java.util.UnknownFormatConversionException(conv.ToString());   // NOTE: no %x / %o of BigInteger
                            var ds = big.abs().toString(); return Signed(big.signum() < 0, flags.Contains(',') ? Group(ds, sym.Size) : ds, flags, width, sym);
                        }
                        long v; int bits;
                        switch (arg) { case int i: v = i; bits = 32; break; case long l: v = l; bits = 64; break; case short s: v = s; bits = 16; break; case sbyte s: v = s; bits = 8; break;
                            default: throw new java.util.IllegalFormatConversionException(conv, arg.GetType()); }
                        return Integral(conv, flags, width, v, bits, sym);
                    }
                    case 'e': case 'f': case 'g': case 'a':
                    {
                        if (arg is null) return Justify("null", flags, width);
                        double v = arg switch { double d => d, float f => f, _ => throw new java.util.IllegalFormatConversionException(conv, arg.GetType()) };
                        if (char.ToLowerInvariant(conv) == 'a') throw new java.util.UnknownFormatConversionException(conv.ToString());   // NOTE: no hex float
                        return Floating(conv, flags, width, prec, v, arg is float, sym);
                    }
                }
                throw new java.util.UnknownFormatConversionException(conv.ToString());
            }

            /// '.' ',' and ASCII digits -> the locale's
            static string Localize(string mag, NumSymbols sym) => string.Create(mag.Length, (mag, sym), static (d, a) =>
            {
                for (int i = 0; i < d.Length; i++) { char c = a.mag[i]; d[i] = c == '.' ? a.sym.Dec : c == ',' ? a.sym.Group : c is >= '0' and <= '9' ? (char)(a.sym.Zero + (c - '0')) : c; }
            });
            static string Group(string intDigits, int size)
            {
                if (intDigits.Length <= size) return intDigits;
                var sb = new StringBuilder(); int first = intDigits.Length % size; if (first == 0) first = size;
                sb.Append(intDigits, 0, first);
                for (int i = first; i < intDigits.Length; i += size) sb.Append(',').Append(intDigits, i, size);
                return sb.ToString();
            }

            /// sign / parentheses / zero padding / justification shared by %d and %e/%f/%g (JDK: Formatter.leadingSign, trailingSign, localizedMagnitude)
            static string Signed(bool neg, string mag, Flags flags, int width, NumSymbols sym)
            {
                if (!sym.Plain) mag = Localize(mag, sym);
                var sb = new StringBuilder();
                if (neg) sb.Append(flags.Contains('(') ? '(' : '-');
                else if (flags.Contains('+')) sb.Append('+');
                else if (flags.Contains(' ')) sb.Append(' ');
                int tail = neg && flags.Contains('(') ? 1 : 0;
                if (flags.Contains('0') && width > sb.Length + mag.Length + tail) sb.Append(sym.Zero, width - sb.Length - mag.Length - tail);
                sb.Append(mag);
                if (tail == 1) sb.Append(')');
                return Justify(sb.ToString(), flags, width);
            }

            static string Integral(char conv, Flags flags, int width, long v, int bits, NumSymbols sym)
            {
                if (conv == 'd')
                {
                    if (flags.Contains('#')) throw new java.util.FormatFlagsConversionMismatchException("#", conv);
                    bool neg = v < 0;
                    string mag = neg ? (v == long.MinValue ? "9223372036854775808" : (-v).ToString(CultureInfo.InvariantCulture)) : v.ToString(CultureInfo.InvariantCulture);
                    if (flags.Contains(',')) mag = Group(mag, sym.Size);
                    return Signed(neg, mag, flags, width, sym);
                }
                // JDK: Formatter: negative byte/short/int/long printed as unsigned two's complement of their own width
                ulong u = bits == 64 ? (ulong)v : (ulong)v & ((1UL << bits) - 1);
                if (flags.Contains('+') || flags.Contains(' ') || flags.Contains(',') || flags.Contains('(')) throw new java.util.FormatFlagsConversionMismatchException(flags.Contains('+') ? "+" : flags.Contains(' ') ? " " : flags.Contains(',') ? "," : "(", conv);
                string s = conv == 'o' ? Convert.ToString((long)u, 8) : u.ToString("x");
                if (conv == 'o' && bits == 64 && v < 0) s = ToOctal(u);
                string prefix = flags.Contains('#') ? (conv == 'o' ? "0" : "0x") : "";
                var sb = new StringBuilder(prefix);
                if (flags.Contains('0') && width > prefix.Length + s.Length) sb.Append('0', width - prefix.Length - s.Length);
                sb.Append(s);
                var r = Justify(sb.ToString(), flags, width);
                return conv == 'X' ? r.ToUpperInvariant() : r;
            }
            static string ToOctal(ulong u) { if (u == 0) return "0"; var sb = new StringBuilder(); while (u > 0) { sb.Insert(0, (char)('0' + (int)(u & 7))); u >>= 3; } return sb.ToString(); }

            /// JDK: FormattedFloatingDecimal.applyPrecision: HALF_UP on the shortest digits, keeping 'keep' significant digits
            static (string D, int E) Round(string d, int e, int keep)
            {
                if (keep >= d.Length || keep < 0) return (d, e);
                if (keep == 0) return d[0] >= '5' ? ("1", e + 1) : ("0", e);
                var c = d[..keep].ToCharArray();
                if (d[keep] >= '5')
                {
                    int i = keep - 1;
                    while (i >= 0 && c[i] == '9') { c[i] = '0'; i--; }
                    if (i < 0) return ("1", e + 1);
                    c[i]++;
                }
                var r = new string(c).TrimEnd('0');
                return (r.Length == 0 ? "0" : r, e);
            }

            static string Fixed(string D, int e, int prec, bool group, bool alt, int size = 3)
            {
                // D[0].D[1..] x 10^e -> integer part + exactly prec fraction digits
                string ip, fp;
                if (D == "0") { ip = "0"; fp = ""; }
                else if (e >= 0) { ip = D.Length > e + 1 ? D[..(e + 1)] : D.PadRight(e + 1, '0'); fp = D.Length > e + 1 ? D[(e + 1)..] : ""; }
                else { ip = "0"; fp = new string('0', -e - 1) + D; }
                if (fp.Length > prec) fp = fp[..prec];   // only zeros beyond prec after Round
                fp = fp.PadRight(prec, '0');
                if (group) ip = Group(ip, size);
                return prec > 0 || alt ? ip + "." + fp : ip;
            }
            static string Sci(string D, int e, int prec, bool alt, bool upper)
            {
                string fp = (D.Length > 1 ? D[1..] : "").PadRight(prec, '0');
                if (fp.Length > prec) fp = fp[..prec];
                var mant = prec > 0 || alt ? D[0] + "." + fp : D[0].ToString();
                string ex = Math.Abs(e).ToString(CultureInfo.InvariantCulture).PadLeft(2, '0');
                return mant + (upper ? "E" : "e") + (e < 0 ? "-" : "+") + ex;
            }

            static string Floating(char conv, Flags flags, int width, int prec, double v, bool isFloat, NumSymbols sym)
            {
                char lc = char.ToLowerInvariant(conv); bool upper = char.IsUpper(conv);
                if (double.IsNaN(v) || double.IsInfinity(v))
                {
                    bool neg = v < 0;
                    string s = double.IsNaN(v) ? "NaN" : "Infinity";
                    if (upper) s = s.ToUpperInvariant();
                    var sb = new StringBuilder();
                    if (double.IsNaN(v)) sb.Append(s);
                    else
                    {
                        if (neg) sb.Append(flags.Contains('(') ? '(' : '-'); else if (flags.Contains('+')) sb.Append('+'); else if (flags.Contains(' ')) sb.Append(' ');
                        sb.Append(s); if (neg && flags.Contains('(')) sb.Append(')');
                    }
                    return Justify(sb.ToString(), flags, width);
                }
                bool negative = v < 0 || (v == 0 && 1 / v < 0);
                double a = Math.Abs(v);
                // Formatter.print(float) widens to double before FormattedFloatingDecimal
                var (D, E) = a == 0 ? ("0", 0) : Shortest(a, false);
                bool alt = flags.Contains('#'); bool group = flags.Contains(',');
                string mag;
                if (lc == 'f')
                {
                    int p = prec < 0 ? 6 : prec;
                    var (d2, e2) = a == 0 ? ("0", 0) : Round(D, E, E + 1 + p);
                    if (d2 == "0") e2 = 0;
                    mag = Fixed(d2, e2, p, group, alt, sym.Size);
                }
                else if (lc == 'e')
                {
                    if (group) throw new java.util.FormatFlagsConversionMismatchException(",", conv);
                    int p = prec < 0 ? 6 : prec;
                    var (d2, e2) = a == 0 ? ("0", 0) : Round(D, E, p + 1);
                    mag = Sci(d2, e2, p, alt, upper);
                }
                else
                {
                    if (alt) throw new java.util.FormatFlagsConversionMismatchException("#", conv);
                    int p = prec < 0 ? 6 : prec == 0 ? 1 : prec;
                    if (a == 0) mag = Fixed("0", 0, p - 1, group, false, sym.Size);
                    else
                    {
                        var (d2, e2) = Round(D, E, p);
                        if (e2 < -4 || e2 >= p) mag = Sci(d2, e2, p - 1, false, upper);
                        else mag = Fixed(d2, e2, p - 1 - e2, group, false, sym.Size);
                    }
                }
                return Signed(negative, mag, flags, width, sym);
            }
        }

        /// java.util.regex on .NET Regex: Java-only syntax mapped (\p{Alpha} etc., ASCII \s \d \w), Java replacement syntax
        public static class JRegex
        {
            static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Regex> Cache = new();
            public static Regex Get(string javaRegex) => Cache.GetOrAdd(javaRegex, static r =>
            {
                try { return new Regex(Translate(r), RegexOptions.CultureInvariant); }
                catch (ArgumentException e) { throw new java.util.regex.PatternSyntaxException(e.Message); }
            });
            static readonly Dictionary<string, string> Posix = new()
            {
                ["Lower"] = "a-z", ["Upper"] = "A-Z", ["ASCII"] = "\\x00-\\x7F", ["Alpha"] = "a-zA-Z", ["Digit"] = "0-9", ["Alnum"] = "a-zA-Z0-9",
                ["Punct"] = "!-/:-@\\[-`{-~", ["Graph"] = "!-~", ["Print"] = " -~", ["Blank"] = " \\t", ["Cntrl"] = "\\x00-\\x1F\\x7F", ["XDigit"] = "0-9a-fA-F",
                ["Space"] = " \\t\\n\\x0B\\f\\r", ["javaLowerCase"] = "\\p{Ll}", ["javaUpperCase"] = "\\p{Lu}", ["javaWhitespace"] = "\\s", ["IsAlphabetic"] = "\\p{L}\\p{Nl}",
                ["IsLetter"] = "\\p{L}", ["IsDigit"] = "\\p{Nd}", ["L"] = "\\p{L}", ["IsUppercase"] = "\\p{Lu}", ["IsLowercase"] = "\\p{Ll}",
            };
            internal static string Translate(string r)
            {
                var sb = new StringBuilder(); int depth = 0;
                for (int i = 0; i < r.Length; i++)
                {
                    char c = r[i];
                    if (c == '\\' && i + 1 < r.Length)
                    {
                        char n = r[i + 1];
                        string? cls = n switch { 'd' => "0-9", 's' => " \\t\\n\\x0B\\f\\r", 'w' => "a-zA-Z_0-9", _ => null };
                        string? neg = n switch { 'D' => "0-9", 'S' => " \\t\\n\\x0B\\f\\r", 'W' => "a-zA-Z_0-9", _ => null };
                        if (cls is not null) { sb.Append(depth > 0 ? cls : "[" + cls + "]"); i++; continue; }
                        if (neg is not null && depth == 0) { sb.Append("[^" + neg + "]"); i++; continue; }
                        if ((n == 'p' || n == 'P') && i + 2 < r.Length && r[i + 2] == '{')
                        {
                            int end = r.IndexOf('}', i + 3);
                            var name = r[(i + 3)..end];
                            if (name.StartsWith("Is") && !Posix.ContainsKey(name)) name = name[2..];
                            if (Posix.TryGetValue(name, out var set))
                            {
                                bool isNeg = n == 'P';
                                sb.Append(depth > 0 && !isNeg ? set : (isNeg ? "[^" : "[") + set + "]");
                                i = end; continue;
                            }
                        }
                        if (n == 'Q')
                        {
                            int end = r.IndexOf("\\E", i + 2, StringComparison.Ordinal); if (end < 0) end = r.Length;
                            sb.Append(Regex.Escape(r[(i + 2)..end])); i = end + 1; continue;
                        }
                        if (n == 'z') { sb.Append("\\z"); i++; continue; }
                        if (n == 'Z') { sb.Append("(?=\\n?\\z)"); i++; continue; }
                        sb.Append(c).Append(n); i++; continue;
                    }
                    if (c == '[') depth++;
                    else if (c == ']' && depth > 0) depth--;
                    else if (depth == 0 && (c == '+') && i > 0 && r[i - 1] is '*' or '+' or '?' or '}')
                    {
                        // possessive quantifier: no .NET equivalent outside atomic groups; treated as greedy (OURS)
                        continue;
                    }
                    sb.Append(c);
                }
                return sb.ToString();
            }
            public static bool Matches(string regex, string s) { var m = Get("(?:" + regex + ")\\z").Match(s); return m.Success && m.Index == 0; }
            public static bool Find(string regex, string s) => Get(regex).IsMatch(s);
            /// Java replacement: \x = literal x, $n / ${name} = group
            public static string Repl(string repl)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < repl.Length; i++)
                {
                    char c = repl[i];
                    if (c == '\\') { if (++i >= repl.Length) throw new java.lang.IllegalArgumentException("character to be escaped is missing"); sb.Append(repl[i] == '$' ? "$$" : repl[i].ToString()); }
                    else if (c == '$')
                    {
                        if (i + 1 >= repl.Length) throw new java.lang.IllegalArgumentException("Illegal group reference: group index is missing");
                        if (repl[i + 1] == '{') { int e = repl.IndexOf('}', i); sb.Append("${").Append(repl, i + 2, e - i - 2).Append('}'); i = e; }
                        else if (char.IsAsciiDigit(repl[i + 1])) { sb.Append("${").Append(repl[i + 1]).Append('}'); i++; }
                        else throw new java.lang.IllegalArgumentException("Illegal group reference");
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }
            public static string ReplaceAll(string regex, string s, string repl) => Get(regex).Replace(s, Repl(repl));
            public static string ReplaceFirst(string regex, string s, string repl) => Get(regex).Replace(s, Repl(repl), 1);
            /// split at one literal character: same rules as below, no regex
            static string[] SplitChar(char c, string s, int limit)
            {
                int first = s.IndexOf(c); if (first < 0) return new[] { s };
                int parts = 1; for (int i = first; i >= 0 && (limit <= 0 || parts < limit); i = s.IndexOf(c, i + 1)) parts++;
                var r = new string[parts]; int from = 0;
                for (int k = 0; k < parts - 1; k++) { int i = s.IndexOf(c, from); r[k] = s.Substring(from, i - from); from = i + 1; }
                r[parts - 1] = s.Substring(from);
                if (limit != 0) return r;
                int n = parts; while (n > 0 && r[n - 1].Length == 0) n--;
                if (n < parts) System.Array.Resize(ref r, n);
                return r;
            }
            /// JDK: Pattern.split(input, limit)
            public static string[] Split(string regex, string input, int limit)
            {
                if (regex.Length == 1 && ".$|()[{^?*+\\".IndexOf(regex[0]) < 0 || regex.Length == 2 && regex[0] == '\\' && regex[1] < 128 && !char.IsAsciiLetterOrDigit(regex[1])) return SplitChar(regex[^1], input, limit);
                var list = new List<string>(); int index = 0; bool limited = limit > 0;
                foreach (Match m in Get(regex).Matches(input))
                {
                    if (!limited || list.Count < limit - 1)
                    {
                        if (index == 0 && index == m.Index && m.Length == 0) continue;
                        list.Add(input[index..m.Index]); index = m.Index + m.Length;
                    }
                    else if (list.Count == limit - 1) { list.Add(input[index..]); index = m.Index + m.Length; }
                }
                if (index == 0) return new[] { input };
                if (!limited || list.Count < limit) list.Add(input[index..]);
                int n = list.Count;
                if (limit == 0) while (n > 0 && list[n - 1].Length == 0) n--;
                return list.Take(n).ToArray();
            }
        }
    }
}
