// String concatenation without intermediate strings: one buffer per thread, filled after all arguments have been converted
// (Java calls toString() of every argument first, left to right; that code may concatenate itself).
using System.Globalization;

namespace J2Net;

public static partial class Rt
{
    public sealed class ConcatBuf
    {
        [ThreadStatic] static ConcatBuf? _mine;
        char[] _b = new char[256]; int _n;

        public static ConcatBuf Begin() { var c = _mine ??= new(); c._n = 0; return c; }
        void Grow(int more) => Array.Resize(ref _b, Math.Max(_b.Length * 2, _n + more));
        public ConcatBuf S(string? s)
        {
            s ??= "null"; int n = _n;
            if (s.Length > _b.Length - n) Grow(s.Length);
            s.CopyTo(0, _b, n, s.Length); _n = n + s.Length; return this;
        }
        public ConcatBuf C(char c) { if (_n == _b.Length) Grow(1); _b[_n++] = c; return this; }
        public ConcatBuf Z(bool v) => S(v ? "true" : "false");
        public ConcatBuf I(int v)
        {
            if (_b.Length - _n < 11) Grow(11);
            v.TryFormat(_b.AsSpan(_n), out int w, default, CultureInfo.InvariantCulture); _n += w; return this;
        }
        public ConcatBuf J(long v)
        {
            if (_b.Length - _n < 20) Grow(20);
            v.TryFormat(_b.AsSpan(_n), out int w, default, CultureInfo.InvariantCulture); _n += w; return this;
        }
        public ConcatBuf D(double v) => S(JDouble.toString(v));
        public ConcatBuf F(float v) => S(JFloat.toString(v));
        public string End()
        {
            var r = new string(_b, 0, _n);
            if (_b.Length > 1 << 16) _b = new char[256];
            return r;
        }
    }

    /// two strings; concatenation with "" still makes a new object in Java
    public static string Concat2(string a, string b) => a.Length == 0 ? new string(b.AsSpan()) : b.Length == 0 ? new string(a.AsSpan()) : string.Concat(a, b);

    // record components: hashCode and equals of ObjectMethods, by type
    public static int H(int v) => v;
    public static int H(bool v) => v ? 1231 : 1237;
    public static int H(long v) => (int)(v ^ (long)((ulong)v >> 32));
    public static int H(double v) => JDouble.hashCode(v);
    public static int H(float v) => JFloat.floatToIntBits(v);
    public static bool Same(double a, double b) => JDouble.compare(a, b) == 0;
    public static bool Same(float a, float b) => JFloat.compare(a, b) == 0;
}
