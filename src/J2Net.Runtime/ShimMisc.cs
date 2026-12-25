// smaller JDK pieces: java.util.regex.Pattern/Matcher (over the
// Java->.NET regex translation of String.matches/replaceAll), java.lang.reflect.Array, java.lang.Void.
using System.Text.RegularExpressions;
using J2Net;

namespace java.lang
{
    public sealed class Void { Void() { } public static readonly Type TYPE = typeof(Rt.Refl.PVoid); }
}

namespace java.lang.reflect
{
    public static class Array
    {
        static Type Elem(Type c)
        {
            if (c == typeof(Rt.Refl.PVoid)) throw new IllegalArgumentException();
            if (Rt.Refl.Prims.TryGetValue(c, out var p)) return p.net;
            return c.IsPrimitive ? typeof(object) : c;   // boxed classes (Integer.class == typeof(int)): Integer[] is object[]
        }
        public static object newInstance(Type componentType, int length)
        {
            Rt.Nn(componentType);
            if (length < 0) throw new NegativeArraySizeException(Rt.Str(length));
            return System.Array.CreateInstance(Elem(componentType), length);
        }
        public static object newInstance(Type componentType, int[] dims)
        {
            if (dims.Length == 0) throw new IllegalArgumentException("Empty dimensions array");
            var t = Elem(componentType); for (int i = 1; i < dims.Length; i++) t = t.MakeArrayType();
            object Make(int d, Type et) { if (dims[d] < 0) throw new NegativeArraySizeException(Rt.Str(dims[d])); var a = System.Array.CreateInstance(et, dims[d]); if (d + 1 < dims.Length) for (int i = 0; i < dims[d]; i++) a.SetValue(Make(d + 1, et.GetElementType()!), i); return a; }
            return Make(0, t);
        }
        static System.Array A(object? a) => Rt.Nn(a) as System.Array ?? throw new IllegalArgumentException("Argument is not an array");
        static void Idx(System.Array a, int i) { if (i < 0 || i >= a.Length) throw new ArrayIndexOutOfBoundsException("Index " + i + " out of bounds for length " + a.Length); }
        public static int getLength(object? a) => A(a).Length;
        public static object? get(object? a, int i) { var x = A(a); Idx(x, i); return x.GetValue(i); }
        public static void set(object? a, int i, object? v) { var x = A(a); Idx(x, i); try { x.SetValue(v, i); } catch (InvalidCastException) { throw new IllegalArgumentException("argument type mismatch"); } }
        public static int getInt(object? a, int i) => Rt.JNumber.intValue(get(a, i)!);
        public static long getLong(object? a, int i) => Rt.JNumber.longValue(get(a, i)!);
        public static double getDouble(object? a, int i) => Rt.JNumber.doubleValue(get(a, i)!);
        public static bool getBoolean(object? a, int i) => (bool)get(a, i)!;
        public static void setInt(object? a, int i, int v) => set(a, i, v);
    }
}

namespace java.util.regex
{
    public interface MatchResult { int start(); int end(); string? group(); int groupCount(); }

    public sealed class Pattern
    {
        internal readonly Regex R; readonly string _p; readonly int _flags; Regex? _whole, _start;
        /// the pattern bound to both ends / to the start; making one costs far more than running it
        internal Regex Whole => _whole ??= new Regex("\\A(?:" + R + ")\\z", R.Options);
        internal Regex Start => _start ??= new Regex("\\A(?:" + R + ")", R.Options);
        public const int UNIX_LINES = 1, CASE_INSENSITIVE = 2, COMMENTS = 4, MULTILINE = 8, LITERAL = 16, DOTALL = 32, UNICODE_CASE = 64, CANON_EQ = 128, UNICODE_CHARACTER_CLASS = 256;
        Pattern(string p, int flags)
        {
            _p = p; _flags = flags;
            var o = RegexOptions.CultureInvariant;
            if ((flags & CASE_INSENSITIVE) != 0) o |= RegexOptions.IgnoreCase;
            if ((flags & MULTILINE) != 0) o |= RegexOptions.Multiline;
            if ((flags & DOTALL) != 0) o |= RegexOptions.Singleline;
            if ((flags & COMMENTS) != 0) o |= RegexOptions.IgnorePatternWhitespace;
            var src = (flags & LITERAL) != 0 ? Regex.Escape(p) : null;
            if (src is null && o == RegexOptions.CultureInvariant) R = Rt.JRegex.Get(p);
            else
            {
                try { R = new Regex(src ?? Rt.JRegex.Translate(p), o); }
                catch (ArgumentException e) { throw new PatternSyntaxException(e.Message); }
            }
        }
        public static Pattern compile(string regex) => new(Rt.Nn(regex) as string ?? "", 0);
        public static Pattern compile(string regex, int flags) => new(Rt.Nn(regex) as string ?? "", flags);
        public static bool matches(string regex, object input) => compile(regex).matcher(input).matches();
        public static string quote(string s) => s.Contains("\\E") ? "\\Q" + s.Replace("\\E", "\\E\\\\E\\Q") + "\\E" : "\\Q" + s + "\\E";
        public Matcher matcher(object input) => new(this, Rt.Str(Rt.Nn(input)));
        public string pattern() => _p;
        public int flags() => _flags;
        public string[] split(object input) => Rt.JRegex.Split(_p, Rt.Str(input), 0);
        public string[] split(object input, int limit) => Rt.JRegex.Split(_p, Rt.Str(input), limit);
        public java.util.function.Predicate asPredicate() => new Pred(this, false);
        public java.util.function.Predicate asMatchPredicate() => new Pred(this, true);
        sealed class Pred(Pattern p, bool full) : java.util.function.Predicate { public bool test(object? t) => full ? p.matcher(t!).matches() : p.matcher(t!).find(); }
        public override string ToString() => _p;
        public string toString() => _p;
    }

    public sealed class Matcher : MatchResult
    {
        readonly Pattern _p; string _s; Match? _m; int _from, _append; bool _searched;
        internal Matcher(Pattern p, string s) { _p = p; _s = s; }
        Match M => _m is { Success: true } ? _m : throw new java.lang.IllegalStateException("No match found");
        public bool matches() { _m = _p.Whole.Match(_s); _searched = true; if (_m.Success) _from = _m.Index + Math.Max(_m.Length, 1); return _m.Success; }
        public bool lookingAt() { _m = _p.Start.Match(_s); return _m.Success; }
        public bool find()
        {
            if (_from > _s.Length) { _m = null; return false; }
            _m = _p.R.Match(_s, _from); _searched = true;
            if (_m.Success) _from = _m.Length == 0 ? _m.Index + 1 : _m.Index + _m.Length;
            return _m.Success;
        }
        public bool find(int start) { if (start < 0 || start > _s.Length) throw new java.lang.IndexOutOfBoundsException("Illegal start index"); reset(); _from = start; return find(); }
        public string? group() => M.Value;
        public string? group(int g) { var m = M; if (g < 0 || g > groupCount()) throw new java.lang.IndexOutOfBoundsException("No group " + g); return m.Groups[g].Success ? m.Groups[g].Value : null; }
        public string? group(string name) { var m = M; var gr = m.Groups[name]; if (_p.R.GroupNumberFromName(name) < 0) throw new java.lang.IllegalArgumentException("No group with name <" + name + ">"); return gr.Success ? gr.Value : null; }
        public int groupCount() => _p.R.GetGroupNumbers().Length - 1;
        public int start() => M.Index;
        public int start(int g) { var gr = M.Groups[g]; return gr.Success ? gr.Index : -1; }
        public int end() => M.Index + M.Length;
        public int end(int g) { var gr = M.Groups[g]; return gr.Success ? gr.Index + gr.Length : -1; }
        public Matcher reset() { _m = null; _from = 0; _append = 0; _searched = false; return this; }
        public Matcher reset(object input) { _s = Rt.Str(input); return reset(); }
        public bool hitEnd() => _m is null || !_m.Success || _m.Index + _m.Length == _s.Length;
        public string replaceAll(string repl) => _p.R.Replace(_s, Rt.JRegex.Repl(repl));
        public string replaceFirst(string repl) => _p.R.Replace(_s, Rt.JRegex.Repl(repl), 1);
        public string replaceAll(java.util.function.Function f) { reset(); var sb = new System.Text.StringBuilder(); int last = 0; while (find()) { sb.Append(_s, last, start() - last).Append(Rt.Str(f.apply(this))); last = end(); } sb.Append(_s, last, _s.Length - last); return sb.ToString(); }
        public Matcher appendReplacement(java.lang.StringBuilder sb, string repl) { var m = M; sb.append(_s.Substring(_append, m.Index - _append)); sb.append(m.Result(Rt.JRegex.Repl(repl))); _append = m.Index + m.Length; return this; }
        public java.lang.StringBuilder appendTail(java.lang.StringBuilder sb) { sb.append(_s.Substring(_append)); return sb; }
        public java.util.stream.Stream results() { reset(); var l = new java.util.ArrayList(); while (find()) l.add(new Snap(start(), end(), group(), groupCount())); return l.stream(); }
        public MatchResult toMatchResult() => new Snap(start(), end(), group(), groupCount());
        public Pattern pattern() => _p;
        sealed class Snap(int s, int e, string? g, int gc) : MatchResult { public int start() => s; public int end() => e; public string? group() => g; public int groupCount() => gc; }
        public override string ToString() => "java.util.regex.Matcher[pattern=" + _p.pattern() + " region=0," + _s.Length + " lastmatch=" + (_m is { Success: true } ? _m.Value : "") + "]";
    }
}
