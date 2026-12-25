// java.io byte streams of the default mode, and the stream methods of java.nio.file.Files. Own code from the API documentation.
using System.Text;
using J2Net;

namespace java.io
{
    public abstract class InputStream : Closeable
    {
        public abstract int read();
        public virtual int read(sbyte[] b) => read(b, 0, ((sbyte[])Rt.Nn(b)!).Length);
        public virtual int read(sbyte[] b, int off, int len)
        {
            Streams.Check(b, off, len); if (len == 0) return 0;
            int c = read(); if (c == -1) return -1; b[off] = (sbyte)c; int i = 1;
            try { for (; i < len; i++) { c = read(); if (c == -1) break; b[off + i] = (sbyte)c; } } catch (IOException) { }
            return i;
        }
        public virtual sbyte[] readAllBytes() => readNBytes(int.MaxValue);
        public virtual sbyte[] readNBytes(int len)
        {
            if (len < 0) throw new java.lang.IllegalArgumentException("len < 0");
            var r = new sbyte[Math.Min(len, 8192)]; int n = 0;
            while (n < len) { if (n == r.Length) Array.Resize(ref r, (int)Math.Min(len, r.Length * 2L)); int k = read(r, n, r.Length - n); if (k < 0) break; n += k; }
            if (n < r.Length) Array.Resize(ref r, n); return r;
        }
        public virtual int readNBytes(sbyte[] b, int off, int len) { Streams.Check(b, off, len); int n = 0; while (n < len) { int k = read(b, off + n, len - n); if (k < 0) break; n += k; } return n; }
        public virtual long skip(long n) { if (n <= 0) return 0; var b = new sbyte[(int)Math.Min(2048, n)]; long left = n; while (left > 0) { int k = read(b, 0, (int)Math.Min(b.Length, left)); if (k < 0) break; left -= k; } return n - left; }
        public virtual int available() => 0;
        public virtual void close() { }
        public virtual void mark(int limit) { }
        public virtual void reset() => throw new IOException("mark/reset not supported");
        public virtual bool markSupported() => false;
        public virtual long transferTo(OutputStream o) { Rt.Nn(o); long n = 0; var b = new sbyte[16384]; int k; while ((k = read(b, 0, b.Length)) >= 0) { o.write(b, 0, k); n += k; } return n; }
        public static InputStream nullInputStream() => new ByteArrayInputStream(Array.Empty<sbyte>());
    }
    public abstract class OutputStream : Closeable, Flushable
    {
        public abstract void write(int b);
        public virtual void write(sbyte[] b) => write(b, 0, ((sbyte[])Rt.Nn(b)!).Length);
        public virtual void write(sbyte[] b, int off, int len) { Streams.Check(b, off, len); for (int i = 0; i < len; i++) write(b[off + i]); }
        public virtual void flush() { }
        public virtual void close() { }
    }
    static class Streams
    {
        internal static void Check(sbyte[] b, int off, int len)
        {
            Rt.Nn(b); if ((off | len) < 0 || len > b.Length - off) throw new java.lang.IndexOutOfBoundsException($"Range [{off}, {off} + {len}) out of bounds for length {b.Length}");
        }
        internal static Encoding Enc(string cs) { try { return java.nio.charset.Charset.forName(cs).E; } catch (Exception e) when (e is java.lang.RuntimeException) { throw new UnsupportedEncodingException(cs); } }
    }
    public class UnsupportedEncodingException : IOException { public UnsupportedEncodingException() { } public UnsupportedEncodingException(string? m) : base(m) { } }

    public class ByteArrayInputStream : InputStream
    {
        protected sbyte[] buf; protected int pos, count; int _mark;
        public ByteArrayInputStream(sbyte[] b) : this(b, 0, ((sbyte[])Rt.Nn(b)!).Length) { }
        public ByteArrayInputStream(sbyte[] b, int off, int len) { buf = b; pos = _mark = off; count = Math.Min(off + len, b.Length); }
        public override int read() => pos < count ? buf[pos++] & 255 : -1;
        public override int read(sbyte[] b, int off, int len) { Streams.Check(b, off, len); if (pos >= count) return -1; len = Math.Min(len, count - pos); if (len <= 0) return 0; Array.Copy(buf, pos, b, off, len); pos += len; return len; }
        public override long skip(long n) { long k = Math.Clamp(n, 0, count - pos); pos += (int)k; return k; }
        public override int available() => count - pos;
        public override bool markSupported() => true;
        public override void mark(int limit) => _mark = pos;
        public override void reset() => pos = _mark;
    }
    public class ByteArrayOutputStream : OutputStream
    {
        protected sbyte[] buf; protected int count;
        public ByteArrayOutputStream() : this(32) { }
        public ByteArrayOutputStream(int size) { if (size < 0) throw new java.lang.IllegalArgumentException("Negative initial size: " + size); buf = new sbyte[size]; }
        void Room(int n) { if (n > buf.Length - count) Array.Resize(ref buf, Math.Max(buf.Length * 2, count + n)); }
        public override void write(int b) { Room(1); buf[count++] = (sbyte)b; }
        public override void write(sbyte[] b, int off, int len) { Streams.Check(b, off, len); Room(len); Array.Copy(b, off, buf, count, len); count += len; }
        public virtual void writeBytes(sbyte[] b) => write(b, 0, b.Length);
        public virtual void writeTo(OutputStream o) => o.write(buf, 0, count);
        public virtual void reset() => count = 0;
        public virtual int size() => count;
        public virtual sbyte[] toByteArray() => buf.AsSpan(0, count).ToArray();
        public virtual string toString(java.nio.charset.Charset cs) => cs.E.GetString((byte[])(Array)buf, 0, count);
        public virtual string toString(string cs) => Streams.Enc(cs).GetString((byte[])(Array)buf, 0, count);
        public override string ToString() => Encoding.UTF8.GetString((byte[])(Array)buf, 0, count);
    }
    public class FilterInputStream : InputStream
    {
        protected InputStream @in; protected internal FilterInputStream(InputStream i) { @in = i; }
        public override int read() => @in.read(); public override int read(sbyte[] b, int off, int len) => @in.read(b, off, len);
        public override long skip(long n) => @in.skip(n); public override int available() => @in.available(); public override void close() => @in.close();
        public override void mark(int limit) => @in.mark(limit); public override void reset() => @in.reset(); public override bool markSupported() => @in.markSupported();
    }
    public class FilterOutputStream : OutputStream
    {
        protected OutputStream @out; public FilterOutputStream(OutputStream o) { @out = o; }
        public override void write(int b) => @out.write(b); public override void flush() => @out.flush(); public override void close() { flush(); @out.close(); }
    }
    public class BufferedInputStream : FilterInputStream
    {
        sbyte[] _b; int _p, _n, _mark = -1, _limit; bool _closed;
        public BufferedInputStream(InputStream i) : this(i, 8192) { }
        public BufferedInputStream(InputStream i, int size) : base(i) { if (size <= 0) throw new java.lang.IllegalArgumentException("Buffer size <= 0"); _b = new sbyte[size]; }
        void Open() { if (_closed) throw new IOException("Stream closed"); }
        bool Fill()
        {
            if (_mark < 0) _p = _n = 0;
            else if (_p >= _b.Length)
            {
                if (_mark > 0) { int k = _p - _mark; Array.Copy(_b, _mark, _b, 0, k); _p = _n = k; _mark = 0; }
                else if (_b.Length >= _limit) { _mark = -1; _p = _n = 0; }
                else Array.Resize(ref _b, Math.Min(_b.Length * 2, _limit));
            }
            int r = @in.read(_b, _p, _b.Length - _p); _n = Math.Max(r, 0) + _p; return r > 0;
        }
        public override int read() { Open(); return _p < _n || Fill() ? _b[_p++] & 255 : -1; }
        public override int read(sbyte[] b, int off, int len)
        {
            Open(); Streams.Check(b, off, len); if (len == 0) return 0; int got = 0;
            while (true)
            {
                if (_p >= _n)
                {
                    if (got > 0 && @in.available() <= 0) return got;
                    if (_mark < 0 && len - got >= _b.Length) { int r = @in.read(b, off + got, len - got); return r <= 0 ? got > 0 ? got : r : got + r; }
                    if (!Fill()) return got > 0 ? got : -1;
                }
                int k = Math.Min(len - got, _n - _p); Array.Copy(_b, _p, b, off + got, k); _p += k; got += k;
                if (got >= len) return got;
            }
        }
        public override long skip(long n) { Open(); if (n <= 0) return 0; if (_p >= _n && _mark < 0) return @in.skip(n); if (_p >= _n && !Fill()) return 0; long k = Math.Min(n, _n - _p); _p += (int)k; return k; }
        public override int available() { Open(); return (int)Math.Min(int.MaxValue, (long)(_n - _p) + @in.available()); }
        public override bool markSupported() => true;
        public override void mark(int limit) { _limit = limit; _mark = _p; }
        public override void reset() { Open(); if (_mark < 0) throw new IOException("Resetting to invalid mark"); _p = _mark; }
        public override void close() { if (_closed) return; _closed = true; @in.close(); }
    }
    public class BufferedOutputStream : FilterOutputStream
    {
        readonly sbyte[] _b; int _n;
        public BufferedOutputStream(OutputStream o) : this(o, 8192) { }
        public BufferedOutputStream(OutputStream o, int size) : base(o) { if (size <= 0) throw new java.lang.IllegalArgumentException("Buffer size <= 0"); _b = new sbyte[size]; }
        void Empty() { if (_n > 0) { @out.write(_b, 0, _n); _n = 0; } }
        public override void write(int b) { if (_n >= _b.Length) Empty(); _b[_n++] = (sbyte)b; }
        public override void write(sbyte[] b, int off, int len)
        {
            Streams.Check(b, off, len); if (len >= _b.Length) { Empty(); @out.write(b, off, len); return; }
            if (len > _b.Length - _n) Empty(); Array.Copy(b, off, _b, _n, len); _n += len;
        }
        public override void flush() { Empty(); @out.flush(); }
    }
    /// a file (or any .NET stream) as Java stream
    public class FileInputStream : InputStream
    {
        readonly Stream _s; bool _closed;
        internal FileInputStream(Stream s) { _s = s; }
        public FileInputStream(string name) : this(Rt.JFiles.OpenOld(name, () => new FileStream(Rt.JFiles.Os(name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))) { }
        public FileInputStream(File f) : this(f.getPath()) { }
        Stream S => _closed ? throw new IOException("Stream Closed") : _s;
        public override int read() => S.ReadByte();
        public override int read(sbyte[] b, int off, int len) { Streams.Check(b, off, len); if (len == 0) return 0; int n = S.Read((byte[])(Array)b, off, len); return n == 0 ? -1 : n; }
        public override long skip(long n) { long p = S.Position; S.Position = p + n; return n; }
        public override int available() => (int)Math.Clamp(S.Length - S.Position, 0, int.MaxValue);
        public override void close() { _closed = true; _s.Dispose(); }
    }
    public class FileOutputStream : OutputStream
    {
        readonly Stream _s; bool _closed;
        internal FileOutputStream(Stream s) { _s = s; }
        public FileOutputStream(string name) : this(name, false) { }
        public FileOutputStream(string name, bool append) : this(Rt.JFiles.OpenOld(name, () => new FileStream(Rt.JFiles.Os(name), append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, 1))) { }
        public FileOutputStream(File f) : this(f.getPath(), false) { } public FileOutputStream(File f, bool append) : this(f.getPath(), append) { }
        Stream S => _closed ? throw new IOException("Stream Closed") : _s;
        public override void write(int b) => S.WriteByte((byte)b);
        public override void write(sbyte[] b, int off, int len) { Streams.Check(b, off, len); S.Write((byte[])(Array)b, off, len); }
        public override void flush() { if (!_closed) _s.Flush(); }
        public override void close() { _closed = true; _s.Dispose(); }
    }
    /// a Java stream as .NET stream
    sealed class NetStream(InputStream? i, OutputStream? o) : Stream
    {
        public override bool CanRead => i is not null; public override bool CanWrite => o is not null; public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] b, int off, int n) => Math.Max(0, i!.read((sbyte[])(Array)b, off, n));
        public override void Write(byte[] b, int off, int n) => o!.write((sbyte[])(Array)b, off, n);
        public override void Flush() => o?.flush(); public override long Seek(long x, SeekOrigin y) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException();
        protected override void Dispose(bool d) { if (d) { i?.close(); o?.close(); } base.Dispose(d); }
    }
}
