// java.io character streams (Gson: JsonReader(Reader), JsonWriter(Writer), Gson.toJson(Object, Appendable),
// JsonParser.parseReader), java.lang.Appendable/Readable, java.io.Flushable/EOFException, and java.math.BigInteger/BigDecimal
// (Gson: LazilyParsedNumber, JsonPrimitive.isIntegral/equals/getAsBigDecimal). Java semantics: Reader.read() returns -1 at the
// end, bounds messages, Writer.append(null) writes "null", StringWriter.toString is the buffer.
using System.Text;
using J2Net;

namespace java.lang
{
    public interface Appendable
    {
        Appendable append(object? csq);
        Appendable append(object? csq, int start, int end);
        Appendable append(char c);
    }
    public interface Readable { }
}

namespace java.io
{
    public interface Flushable { void flush(); }
    public class EOFException : IOException { public EOFException() { } public EOFException(string? m) : base(m) { } }
    public class InterruptedIOException : IOException { public InterruptedIOException() { } public InterruptedIOException(string? m) : base(m) { } }
    public class CharConversionException : IOException { public CharConversionException() { } public CharConversionException(string? m) : base(m) { } }

    public abstract class Reader : java.lang.Readable, Closeable
    {
        protected object @lock;
        protected Reader() { @lock = this; }
        protected Reader(object? lk) { @lock = lk ?? throw new java.lang.NullPointerException(); }
        public abstract int read(char[] cbuf, int off, int len);
        public abstract void close();
        public virtual int read() { var b = new char[1]; return read(b, 0, 1) == -1 ? -1 : b[0]; }
        public virtual int read(char[] cbuf) => read(cbuf, 0, cbuf.Length);
        public virtual long skip(long n)
        {
            if (n < 0) throw new java.lang.IllegalArgumentException("skip value is negative");
            var b = new char[(int)Math.Min(n, 8192)]; long r = n;
            while (r > 0) { int k = read(b, 0, (int)Math.Min(r, b.Length)); if (k == -1) break; r -= k; }
            return n - r;
        }
        public virtual bool ready() => false;
        public virtual bool markSupported() => false;
        public virtual void mark(int limit) => throw new IOException("mark() not supported");
        public virtual void reset() => throw new IOException("reset() not supported");
        public virtual long transferTo(Writer w) { long t = 0; var b = new char[8192]; int k; while ((k = read(b, 0, b.Length)) >= 0) { w.write(b, 0, k); t += k; } return t; }
        public static Reader nullReader() => new StringReader("");
        internal static void Check(char[] b, int off, int len) { if (off < 0 || len < 0 || len > b.Length - off) throw new java.lang.IndexOutOfBoundsException("Range [" + off + ", " + off + " + " + len + ") out of bounds for length " + b.Length); }
    }

    public class StringReader : Reader
    {
        string? _s; int _pos, _mark;
        public StringReader(string s) { _s = s ?? throw new java.lang.NullPointerException(); }
        string S => _s ?? throw new IOException("Stream closed");
        public override int read() { var s = S; return _pos >= s.Length ? -1 : s[_pos++]; }
        public override int read(char[] b, int off, int len)
        {
            var s = S; Check(b, off, len);
            if (len == 0) return 0;
            if (_pos >= s.Length) return -1;
            int n = Math.Min(s.Length - _pos, len); s.CopyTo(_pos, b, off, n); _pos += n; return n;
        }
        public override long skip(long n) { var s = S; if (_pos >= s.Length) return 0; long k = Math.Min(s.Length - _pos, n); k = Math.Max(-_pos, k); _pos += (int)k; return k; }
        public override bool ready() { _ = S; return true; }
        public override bool markSupported() => true;
        public override void mark(int limit) { if (limit < 0) throw new java.lang.IllegalArgumentException("Read-ahead limit < 0"); _ = S; _mark = _pos; }
        public override void reset() { _ = S; _pos = _mark; }
        public override void close() => _s = null;
    }

    /// Reader over a .NET TextReader (files, InputStreamReader)
    public class InputStreamReader : Reader
    {
        readonly TextReader _r;
        internal InputStreamReader(TextReader r) { _r = r; }
        InputStreamReader(InputStream i, System.Text.Encoding e) { _r = new StreamReader(new NetStream((InputStream)Rt.Nn(i)!, null), e, false, 8192); }
        public InputStreamReader(InputStream i) : this(i, new System.Text.UTF8Encoding(false)) { }
        public InputStreamReader(InputStream i, java.nio.charset.Charset cs) : this(i, ((java.nio.charset.Charset)Rt.Nn(cs)!).E) { }
        public InputStreamReader(InputStream i, string cs) : this(i, Streams.Enc(cs)) { }
        public override int read() => _r.Read();
        public override int read(char[] b, int off, int len) { Check(b, off, len); if (len == 0) return 0; int n = _r.Read(b, off, len); return n == 0 ? -1 : n; }
        public override bool ready() => _r.Peek() >= 0;
        public override void close() => _r.Dispose();
        public virtual string getEncoding() => "UTF8";
    }
    public class FileReader : InputStreamReader { internal FileReader(TextReader r) : base(r) { } public FileReader(string name) : base(Rt.JFiles.OpenText(name)) { } }

    public class BufferedReader : Reader
    {
        readonly Reader _in; readonly char[] _b; int _n, _p; bool _skipLf;
        public BufferedReader(Reader r) : this(r, 8192) { }
        public BufferedReader(Reader r, int size) { _in = r ?? throw new java.lang.NullPointerException(); if (size <= 0) throw new java.lang.IllegalArgumentException("Buffer size <= 0"); _b = new char[size]; }
        bool Fill() { if (_p < _n) return true; _n = _in.read(_b, 0, _b.Length); _p = 0; if (_n <= 0) { _n = 0; return false; } return true; }
        public override int read()
        {
            while (true)
            {
                if (!Fill()) return -1;
                char c = _b[_p++];
                if (_skipLf) { _skipLf = false; if (c == '\n') continue; }
                return c;
            }
        }
        public override int read(char[] b, int off, int len)
        {
            Check(b, off, len); if (len == 0) return 0;
            int k = 0;
            while (k < len) { if (_p >= _n && k > 0 && !_in.ready()) break; int c = read(); if (c < 0) break; b[off + k++] = (char)c; }
            return k == 0 ? -1 : k;
        }
        public virtual string? readLine()
        {
            var sb = new System.Text.StringBuilder(); bool any = false;
            while (true)
            {
                if (!Fill()) return any ? sb.ToString() : null;
                char c = _b[_p++];
                if (_skipLf) { _skipLf = false; if (c == '\n') continue; }
                any = true;
                if (c == '\n') return sb.ToString();
                if (c == '\r') { _skipLf = true; return sb.ToString(); }
                sb.Append(c);
            }
        }
        public virtual java.util.stream.Stream lines() { var l = new java.util.ArrayList(); string? s; while ((s = readLine()) is not null) l.add(s); return l.stream(); }
        public override bool ready() => _p < _n || _in.ready();
        public override void close() => _in.close();
    }

    public abstract class Writer : java.lang.Appendable, Closeable, Flushable
    {
        protected object @lock;
        protected Writer() { @lock = this; }
        protected Writer(object? lk) { @lock = lk ?? throw new java.lang.NullPointerException(); }
        public abstract void write(char[] cbuf, int off, int len);
        public abstract void flush();
        public abstract void close();
        public virtual void write(int c) => write(new[] { (char)c }, 0, 1);
        public virtual void write(char[] cbuf) => write(cbuf, 0, cbuf.Length);
        public virtual void write(string str) => write(str, 0, str.Length);
        public virtual void write(string str, int off, int len) { var b = new char[len]; str.CopyTo(off, b, 0, len); write(b, 0, len); }
        public virtual Writer append(object? csq) { write(Rt.Str(csq)); return this; }
        public virtual Writer append(object? csq, int start, int end) { var s = csq is null ? "null" : Rt.Str(csq); write(Rt.JString.substring(s, start, end)); return this; }
        public virtual Writer append(char c) { write(c); return this; }
        java.lang.Appendable java.lang.Appendable.append(object? csq) => append(csq);
        java.lang.Appendable java.lang.Appendable.append(object? csq, int s, int e) => append(csq, s, e);
        java.lang.Appendable java.lang.Appendable.append(char c) => append(c);
        public static Writer nullWriter() => new StringWriter();
    }

    public class StringWriter : Writer
    {
        readonly java.lang.StringBuffer _buf;
        public StringWriter() { _buf = new java.lang.StringBuffer(); @lock = _buf; }
        public StringWriter(int size) { if (size < 0) throw new java.lang.IllegalArgumentException("Negative buffer size"); _buf = new java.lang.StringBuffer(); @lock = _buf; }
        public override void write(int c) => _buf.append((char)c);
        public override void write(char[] b, int off, int len) { Reader.Check(b, off, len); _buf.append(new string(b, off, len)); }
        public override void write(string s) => _buf.append(s);
        public override void write(string s, int off, int len) => _buf.append(Rt.JString.substring(s, off, off + len));
        public override Writer append(object? csq) { write(Rt.Str(csq)); return this; }
        public override Writer append(char c) { write(c); return this; }
        public java.lang.StringBuffer getBuffer() => _buf;
        public override string ToString() => _buf.ToString();
        public string toString() => _buf.ToString();
        public override void flush() { }
        public override void close() { }
    }

    /// Writer over a .NET TextWriter (files)
    public class OutputStreamWriter : Writer
    {
        readonly TextWriter _w;
        internal OutputStreamWriter(TextWriter w) { _w = w; }
        sealed class NoMark(System.Text.Encoding e) : System.Text.Encoding { public override ReadOnlySpan<byte> Preamble => default; public override byte[] GetPreamble() => Array.Empty<byte>(); public override int GetByteCount(char[] c, int i, int n) => e.GetByteCount(c, i, n); public override int GetBytes(char[] c, int i, int n, byte[] b, int j) => e.GetBytes(c, i, n, b, j); public override int GetCharCount(byte[] b, int i, int n) => e.GetCharCount(b, i, n); public override int GetChars(byte[] b, int i, int n, char[] c, int j) => e.GetChars(b, i, n, c, j); public override int GetMaxByteCount(int n) => e.GetMaxByteCount(n); public override int GetMaxCharCount(int n) => e.GetMaxCharCount(n); }
        OutputStreamWriter(OutputStream o, System.Text.Encoding e) { _w = new StreamWriter(new NetStream(null, (OutputStream)Rt.Nn(o)!), e.GetPreamble().Length > 0 ? new NoMark(e) : e, 8192); }
        public OutputStreamWriter(OutputStream o) : this(o, new System.Text.UTF8Encoding(false)) { }
        public OutputStreamWriter(OutputStream o, java.nio.charset.Charset cs) : this(o, ((java.nio.charset.Charset)Rt.Nn(cs)!).E) { }
        public OutputStreamWriter(OutputStream o, string cs) : this(o, Streams.Enc(cs)) { }
        public override void write(int c) => _w.Write((char)c);
        public override void write(char[] b, int off, int len) { Reader.Check(b, off, len); _w.Write(b, off, len); }
        public override void write(string s) => _w.Write(s);
        public override void flush() => _w.Flush();
        public override void close() => _w.Dispose();
        public virtual string getEncoding() => "UTF8";
    }
    public class FileWriter : OutputStreamWriter { public FileWriter(string name) : base(Rt.JFiles.CreateText(name, false)) { } public FileWriter(string name, bool append) : base(Rt.JFiles.CreateText(name, append)) { } }

    public class BufferedWriter : Writer
    {
        readonly Writer _out;
        public BufferedWriter(Writer w) { _out = w ?? throw new java.lang.NullPointerException(); }
        public BufferedWriter(Writer w, int size) : this(w) { if (size <= 0) throw new java.lang.IllegalArgumentException("Buffer size <= 0"); }
        public override void write(char[] b, int off, int len) => _out.write(b, off, len);
        public override void write(string s) => _out.write(s);
        public override void write(int c) => _out.write(c);
        public virtual void newLine() => _out.write(Rt.JSystem.NL);
        public override void flush() => _out.flush();
        public override void close() => _out.close();
    }

    public class PrintWriter : Writer
    {
        readonly Writer _out;
        public PrintWriter(Writer w) { _out = w ?? throw new java.lang.NullPointerException(); }
        public PrintWriter(Writer w, bool autoFlush) : this(w) { }
        public override void write(char[] b, int off, int len) => _out.write(b, off, len);
        public override void write(string s) => _out.write(s);
        public override void write(int c) => _out.write(c);
        public void print(string? s) => write(s ?? "null");
        public void print(object? o) => write(Rt.Str(o));
        public void print(int i) => write(Rt.Str(i));
        public void print(long l) => write(Rt.Str(l));
        public void print(double d) => write(Rt.JDouble.toString(d));
        public void print(bool b) => write(b ? "true" : "false");
        public void print(char c) => write(c);
        public void println() => write(Rt.JSystem.NL);
        public void println(string? s) { print(s); println(); }
        public void println(object? o) { print(o); println(); }
        public void println(int i) { print(i); println(); }
        public void println(long l) { print(l); println(); }
        public void println(double d) { print(d); println(); }
        public void println(bool b) { print(b); println(); }
        public PrintWriter printf(java.util.Locale? l, string fmt, object?[] args) { write(Rt.JFormat.Format(l, fmt, args)); return this; }
        public PrintWriter format(java.util.Locale? l, string fmt, object?[] args) => printf(l, fmt, args);
        public PrintWriter printf(string fmt, object?[] args) { write(Rt.JFormat.Format(fmt, args)); return this; }
        public PrintWriter format(string fmt, object?[] args) => printf(fmt, args);
        public override void flush() => _out.flush();
        public override void close() => _out.close();
    }
}
