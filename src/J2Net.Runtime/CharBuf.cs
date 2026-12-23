namespace J2Net;

/// one growable char array (java.lang.StringBuilder's buffer): constant-time charAt, unlike the chunked System.Text.StringBuilder.
/// Growth as documented for ensureCapacity: twice the old capacity plus 2, or the needed length.
sealed class CharBuf
{
    char[] _a; int _n;
    public CharBuf(int capacity) { _a = capacity == 0 ? System.Array.Empty<char>() : new char[capacity]; }
    public CharBuf(string s) { _a = new char[s.Length + 16]; s.CopyTo(0, _a, 0, s.Length); _n = s.Length; }
    public int Capacity => _a.Length;
    public void EnsureCapacity(int min) { if (min > _a.Length) System.Array.Resize(ref _a, (int)System.Math.Max(min, System.Math.Min(2L * _a.Length + 2, System.Array.MaxLength))); }
    void Need(int more) { if (_n > _a.Length - more) EnsureCapacity(checked(_n + more)); }
    public int Length { get => _n; set { if (value > _n) { Need(value - _n); System.Array.Clear(_a, _n, value - _n); } _n = value; } }
    public char this[int i] { get => _a[i]; set => _a[i] = value; }
    public CharBuf Append(char c) { if (_n == _a.Length) Need(1); _a[_n++] = c; return this; }
    public CharBuf Append(char c, int count) { Need(count); System.Array.Fill(_a, c, _n, count); _n += count; return this; }
    public CharBuf Append(string s) { Need(s.Length); s.CopyTo(0, _a, _n, s.Length); _n += s.Length; return this; }
    public CharBuf Append(string s, int start, int count) { Need(count); s.CopyTo(start, _a, _n, count); _n += count; return this; }
    public CharBuf Append(char[] c) => Append(c, 0, c.Length);
    public CharBuf Append(char[] c, int start, int count) { Need(count); System.Array.Copy(c, start, _a, _n, count); _n += count; return this; }
    public CharBuf Append(long v)
    {
        Need(20); v.TryFormat(new System.Span<char>(_a, _n, _a.Length - _n), out int w, default, System.Globalization.CultureInfo.InvariantCulture); _n += w; return this;
    }
    public CharBuf Insert(int at, string s) { Need(s.Length); System.Array.Copy(_a, at, _a, at + s.Length, _n - at); s.CopyTo(0, _a, at, s.Length); _n += s.Length; return this; }
    public CharBuf Remove(int at, int count) { System.Array.Copy(_a, at + count, _a, at, _n - at - count); _n -= count; return this; }
    public CharBuf Clear() { _n = 0; return this; }
    public void CopyTo(int from, char[] dst, int at, int count) => System.Array.Copy(_a, from, dst, at, count);
    public override string ToString() => new(_a, 0, _n);
    public string ToString(int start, int count) => new(_a, start, count);
}
