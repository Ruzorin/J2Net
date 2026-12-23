// java.math.BigInteger / BigDecimal (Java toString, hashCode, equals and compareTo rules) over System.Numerics.
using System.Numerics;
using J2Net;
using BI = System.Numerics.BigInteger;

namespace java.math
{
    public sealed class RoundingMode : java.lang.Enum
    {
        RoundingMode(string n, int o) : base(n, o) { }
        public static readonly RoundingMode UP = new("UP", 0), DOWN = new("DOWN", 1), CEILING = new("CEILING", 2), FLOOR = new("FLOOR", 3),
            HALF_UP = new("HALF_UP", 4), HALF_DOWN = new("HALF_DOWN", 5), HALF_EVEN = new("HALF_EVEN", 6), UNNECESSARY = new("UNNECESSARY", 7);
        public static RoundingMode[] values() => new[] { UP, DOWN, CEILING, FLOOR, HALF_UP, HALF_DOWN, HALF_EVEN, UNNECESSARY };
        public static RoundingMode valueOf(string n) => (RoundingMode)java.lang.Enum.valueOf(typeof(RoundingMode), n);
    }

    public sealed class BigInteger : Rt.JNumberBase, java.lang.Comparable
    {
        internal readonly BI V;
        internal BigInteger(BI v) { V = v; }
        public BigInteger(string val) : this(val, 10) { }
        public BigInteger(string val, int radix) { V = Parse(val, radix); }
        static BI Parse(string s, int radix)
        {
            if (s is null) throw new java.lang.NullPointerException();
            if (s.Length == 0) throw new java.lang.NumberFormatException("Zero length BigInteger");
            int i = 0; bool neg = false;
            if (s[0] == '-' || s[0] == '+') { neg = s[0] == '-'; i = 1; if (s.Length == 1) throw new java.lang.NumberFormatException("Zero length BigInteger"); }
            BI r = BI.Zero;
            for (; i < s.Length; i++)
            {
                int d = Rt.JCharacter.digit(s[i], radix);
                if (d < 0) throw new java.lang.NumberFormatException("For input string: \"" + s + "\"" + (radix != 10 ? " under radix " + radix : ""));
                r = r * radix + d;
            }
            return neg ? -r : r;
        }
        public static readonly BigInteger ZERO = new(BI.Zero), ONE = new(BI.One), TWO = new(new BI(2)), TEN = new(new BI(10));
        public static BigInteger valueOf(long v) => new(new BI(v));
        public BigInteger add(BigInteger o) => new(V + o.V);
        public BigInteger subtract(BigInteger o) => new(V - o.V);
        public BigInteger multiply(BigInteger o) => new(V * o.V);
        public BigInteger divide(BigInteger o) { if (o.V.IsZero) throw new java.lang.ArithmeticException("BigInteger divide by zero"); return new(BI.Divide(V, o.V)); }
        public BigInteger mod(BigInteger m) { if (m.V.Sign <= 0) throw new java.lang.ArithmeticException("BigInteger: modulus not positive"); var r = BI.Remainder(V, m.V); return new(r.Sign < 0 ? r + m.V : r); }
        public BigInteger remainder(BigInteger o) { if (o.V.IsZero) throw new java.lang.ArithmeticException("BigInteger divide by zero"); return new(BI.Remainder(V, o.V)); }
        public BigInteger negate() => new(-V);
        public BigInteger abs() => new(BI.Abs(V));
        public BigInteger pow(int e) { if (e < 0) throw new java.lang.ArithmeticException("Negative exponent"); return new(BI.Pow(V, e)); }
        public BigInteger max(BigInteger o) => V >= o.V ? this : o;
        public BigInteger min(BigInteger o) => V <= o.V ? this : o;
        public BigInteger shiftLeft(int n) => new(V << n);
        public BigInteger shiftRight(int n) => new(V >> n);
        public int signum() => V.Sign;
        public int bitLength() { var x = V.Sign < 0 ? -V - 1 : V; return x.IsZero ? 0 : (int)x.GetBitLength(); }
        public int compareTo(object? o) => V.CompareTo(((BigInteger)Rt.Nn(o)!).V);
        public override int intValue() => (int)(uint)(V & uint.MaxValue);
        public override long longValue() => (long)(ulong)(V & ulong.MaxValue);
        public override double doubleValue() => (double)V;
        public override float floatValue() => (float)(double)V;
        public long longValueExact() { if (V < long.MinValue || V > long.MaxValue) throw new java.lang.ArithmeticException("BigInteger out of long range"); return (long)V; }
        public int intValueExact() { if (V < int.MinValue || V > int.MaxValue) throw new java.lang.ArithmeticException("BigInteger out of int range"); return (int)V; }
        public string toString(int radix)
        {
            if (radix == 10) return V.ToString();
            if (V.IsZero) return "0";
            var sb = new System.Text.StringBuilder(); var x = BI.Abs(V);
            while (!x.IsZero) { int d = (int)(x % radix); sb.Insert(0, (char)(d < 10 ? '0' + d : 'a' + d - 10)); x /= radix; }
            if (V.Sign < 0) sb.Insert(0, '-');
            return sb.ToString();
        }
        public string toString() => V.ToString();
        public override string ToString() => V.ToString();
        /// JDK: BigInteger.hashCode: over the big-endian int magnitude, times the signum
        public int hashCode()
        {
            var mag = BI.Abs(V).ToByteArray(isUnsigned: true, isBigEndian: true);
            int h = 0; int lead = (4 - mag.Length % 4) % 4;
            var padded = new byte[mag.Length + lead]; mag.CopyTo(padded, lead);
            unchecked { for (int i = 0; i < padded.Length; i += 4) h = (int)(31 * h + (uint)(padded[i] << 24 | padded[i + 1] << 16 | padded[i + 2] << 8 | padded[i + 3])); }
            return h * V.Sign;
        }
        public override int GetHashCode() => hashCode();
        public bool equals(object? o) => o is BigInteger b && b.V == V;
        public override bool Equals(object? o) => equals(o);
    }

    public sealed class BigDecimal : Rt.JNumberBase, java.lang.Comparable
    {
        internal readonly BI U; internal readonly int S;   // unscaled value, scale
        internal BigDecimal(BI u, int s) { U = u; S = s; }
        public BigDecimal(string val)
        {
            if (val is null) throw new java.lang.NullPointerException();
            int i = 0; bool neg = false;
            if (val.Length == 0) throw new java.lang.NumberFormatException("Index 0 out of bounds for length 0");
            if (val[0] is '-' or '+') { neg = val[0] == '-'; i++; }
            BI u = BI.Zero; int scale = 0; bool dot = false, digits = false;
            for (; i < val.Length; i++)
            {
                char c = val[i];
                if (c >= '0' && c <= '9') { u = u * 10 + (c - '0'); digits = true; if (dot) scale++; }
                else if (c == '.') { if (dot) throw new java.lang.NumberFormatException("Character array contains more than one decimal point."); dot = true; }
                else if (c is 'e' or 'E')
                {
                    if (!digits) throw new java.lang.NumberFormatException("No digits found.");
                    var ex = val[(i + 1)..];
                    if (ex.Length == 0 || !long.TryParse(ex, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var e)) throw new java.lang.NumberFormatException("No exponent digits.");
                    long ns = scale - e; if (ns > int.MaxValue || ns < int.MinValue) throw new java.lang.NumberFormatException("Scale out of range.");
                    scale = (int)ns; i = val.Length; break;
                }
                else throw new java.lang.NumberFormatException("Character " + c + " is neither a decimal digit number, decimal point, nor \"e\" notation exponential mark.");
            }
            if (!digits) throw new java.lang.NumberFormatException("No digits found.");
            U = neg ? -u : u; S = scale;
        }
        public BigDecimal(int v) { U = v; S = 0; }
        public BigDecimal(long v) { U = v; S = 0; }
        public BigDecimal(BigInteger v) { U = v.V; S = 0; }
        public BigDecimal(BigInteger v, int scale) { U = v.V; S = scale; }
        public BigDecimal(double d) : this(Exact(d)) { }
        BigDecimal(BigDecimal o) { U = o.U; S = o.S; }
        static BigDecimal Exact(double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) throw new java.lang.NumberFormatException("Infinite or NaN");
            long bits = BitConverter.DoubleToInt64Bits(d); int sign = bits < 0 ? -1 : 1; int exp = (int)((bits >> 52) & 0x7ff); long man = bits & 0xfffffffffffffL;
            if (exp == 0) exp++; else man |= 1L << 52;
            exp -= 1075;
            if (man == 0) return new(BI.Zero, 0);
            while ((man & 1) == 0) { man >>= 1; exp++; }
            if (exp >= 0) return new(sign * (new BI(man) << exp), 0);
            return new(sign * new BI(man) * BI.Pow(5, -exp), -exp);
        }
        public static readonly BigDecimal ZERO = new(BI.Zero, 0), ONE = new(BI.One, 0), TEN = new(new BI(10), 0);
        public static BigDecimal valueOf(long v) => new(new BI(v), 0);
        public static BigDecimal valueOf(long v, int scale) => new(new BI(v), scale);
        public static BigDecimal valueOf(double d) => new(Rt.JDouble.toString(d));
        public int scale() => S;
        public int signum() => U.Sign;
        public int precision() => U.IsZero ? 1 : BI.Abs(U).ToString().Length;
        public BigInteger unscaledValue() => new(U);
        static (BI, BI) Align(BigDecimal a, BigDecimal b) => a.S == b.S ? (a.U, b.U) : a.S > b.S ? (a.U, b.U * BI.Pow(10, a.S - b.S)) : (a.U * BI.Pow(10, b.S - a.S), b.U);
        public BigDecimal add(BigDecimal o) { var (x, y) = Align(this, o); return new(x + y, Math.Max(S, o.S)); }
        public BigDecimal subtract(BigDecimal o) { var (x, y) = Align(this, o); return new(x - y, Math.Max(S, o.S)); }
        public BigDecimal multiply(BigDecimal o) => new(U * o.U, S + o.S);
        public BigDecimal negate() => new(-U, S);
        public BigDecimal abs() => U.Sign < 0 ? negate() : this;
        public int compareTo(object? o) { var b = (BigDecimal)Rt.Nn(o)!; var (x, y) = Align(this, b); return x.CompareTo(y); }
        public BigInteger toBigInteger() => new(S <= 0 ? U * BI.Pow(10, -S) : BI.Divide(U, BI.Pow(10, S)));
        public override long longValue() => toBigInteger().longValue();
        public override int intValue() => toBigInteger().intValue();
        public override double doubleValue() => double.Parse(toString(), System.Globalization.CultureInfo.InvariantCulture);
        public override float floatValue() => float.Parse(toString(), System.Globalization.CultureInfo.InvariantCulture);
        public long longValueExact() { if (S > 0 && !BI.Remainder(U, BI.Pow(10, S)).IsZero) throw new java.lang.ArithmeticException("Rounding necessary"); return toBigInteger().longValueExact(); }
        public int intValueExact() { if (S > 0 && !BI.Remainder(U, BI.Pow(10, S)).IsZero) throw new java.lang.ArithmeticException("Rounding necessary"); return toBigInteger().intValueExact(); }
        public BigDecimal stripTrailingZeros()
        {
            if (U.IsZero) return new(BI.Zero, 0);
            var u = U; int s = S;
            while (BI.Remainder(u, 10).IsZero) { u /= 10; s--; }
            return new(u, s);
        }
        public BigDecimal setScale(int ns, RoundingMode? rm = null)
        {
            if (ns >= S) return new(U * BI.Pow(10, ns - S), ns);
            var div = BI.Pow(10, S - ns); var q = BI.DivRem(U, div, out var r);
            if (!r.IsZero)
            {
                if (rm is null || rm == RoundingMode.UNNECESSARY) throw new java.lang.ArithmeticException("Rounding necessary");
                int c = (BI.Abs(r) * 2).CompareTo(div); int sg = U.Sign;
                bool up = rm == RoundingMode.UP || rm == RoundingMode.CEILING && sg > 0 || rm == RoundingMode.FLOOR && sg < 0
                    || rm == RoundingMode.HALF_UP && c >= 0 || rm == RoundingMode.HALF_DOWN && c > 0 || rm == RoundingMode.HALF_EVEN && (c > 0 || c == 0 && !q.IsEven);
                if (up) q += sg;
            }
            return new(q, ns);
        }
        public BigDecimal setScale(int ns, int rm) => setScale(ns, RoundingMode.values()[rm]);
        public string toPlainString()
        {
            if (S == 0) return U.ToString();
            if (S < 0) return U.IsZero ? "0" : U.ToString() + new string('0', -S);
            var a = BI.Abs(U).ToString(); var neg = U.Sign < 0 ? "-" : "";
            if (a.Length <= S) return neg + "0." + new string('0', S - a.Length) + a;
            return neg + a[..^S] + "." + a[^S..];
        }
        /// JDK: BigDecimal.toString: canonical (scientific when scale < 0 or the adjusted exponent < -6)
        public string toString()
        {
            var coeff = BI.Abs(U).ToString(); var neg = U.Sign < 0 ? "-" : "";
            long adjusted = -(long)S + (coeff.Length - 1);
            if (S == 0) return neg + coeff;
            if (S > 0 && adjusted >= -6)
            {
                int pad = S - coeff.Length;
                if (pad >= 0) return neg + "0." + new string('0', pad) + coeff;
                return neg + coeff[..^S] + "." + coeff[^S..];
            }
            var sb = neg + coeff[0] + (coeff.Length > 1 ? "." + coeff[1..] : "");
            if (adjusted != 0) sb += "E" + (adjusted > 0 ? "+" : "") + adjusted;
            return sb;
        }
        public override string ToString() => toString();
        public int hashCode() => 31 * new BigInteger(U).hashCode() + S;
        public override int GetHashCode() => hashCode();
        public bool equals(object? o) => o is BigDecimal b && b.S == S && b.U == U;
        public override bool Equals(object? o) => equals(o);
    }
}
