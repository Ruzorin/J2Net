// java.util.zip.Deflater / Inflater natives on the zlib that ships with .NET (System.IO.Compression.Native). Compressed bytes are valid
// but can differ from the JVM's zlib; decompression gives the same data.
using System.Runtime.InteropServices;

namespace J2Net;

public static unsafe partial class Natives
{
    [StructLayout(LayoutKind.Sequential)] struct ZS { public byte* NextIn, NextOut, Msg; void* _state; public uint AvailIn, AvailOut; }
    sealed class ZState { public ZS* S; public int Adler = 1; public int Bits, Level, Strategy; }
    static class Z
    {
        const string L = "libSystem.IO.Compression.Native";
        [DllImport(L)] public static extern int CompressionNative_DeflateInit2_(ZS* s, int level, int method, int bits, int mem, int strategy);
        [DllImport(L)] public static extern int CompressionNative_Deflate(ZS* s, int flush);
        [DllImport(L)] public static extern int CompressionNative_DeflateEnd(ZS* s);
        [DllImport(L)] public static extern int CompressionNative_InflateInit2_(ZS* s, int bits);
        [DllImport(L)] public static extern int CompressionNative_Inflate(ZS* s, int flush);
        [DllImport(L)] public static extern int CompressionNative_InflateEnd(ZS* s);
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<long, ZState> _zs = new(); static long _zn;
    static long Open(ZState z, Func<nint, int> init) { z.S = (ZS*)NativeMemory.AllocZeroed((nuint)sizeof(ZS)); if (init((nint)z.S) != 0) throw new java.lang.InternalError("zlib init"); long h = Interlocked.Increment(ref _zn); _zs[h] = z; return h; }
    /// result layout shared by both classes: bits 0-30 input used, 31-61 output written, 62 finished, 63 needs dictionary
    static long Pack(ZState z, int inLen, int outLen, bool fin, bool dict) => (long)(inLen - (int)z.S->AvailIn) | (long)(outLen - (int)z.S->AvailOut) << 31 | (fin ? 1L << 62 : 0) | (dict ? 1L << 63 : 0);

    public static class java_util_zip_Deflater
    {
        public static long init(int level, int strategy, bool nowrap) { var z = new ZState { Bits = nowrap ? -15 : 15, Level = level, Strategy = strategy }; return Open(z, s => Z.CompressionNative_DeflateInit2_((ZS*)s, level, 8, z.Bits, 8, strategy)); }
        static long Run(long h, byte* i, int il, byte* o, int ol, int flush)
        {
            var z = _zs[h]; var s = z.S; s->NextIn = i; s->AvailIn = (uint)il; s->NextOut = o; s->AvailOut = (uint)ol;
            int r = Z.CompressionNative_Deflate(s, flush); if (r is < 0 and not -5) throw new java.lang.InternalError("deflate " + r);
            z.Adler = Adler(z.Adler, i, il - (int)s->AvailIn);
            return Pack(z, il, ol, r == 1, false);
        }
        public static long deflateBytesBytes(object d, long h, sbyte[] i, int io, int il, sbyte[] o, int oo, int ol, int flush, int prm) { fixed (sbyte* a = i, b = o) return Run(h, (byte*)a + io, il, (byte*)b + oo, ol, Flush(prm, flush)); }
        public static long deflateBytesBuffer(object d, long h, sbyte[] i, int io, int il, long o, int ol, int flush, int prm) { fixed (sbyte* a = i) return Run(h, (byte*)a + io, il, P(o), ol, Flush(prm, flush)); }
        public static long deflateBufferBytes(object d, long h, long i, int il, sbyte[] o, int oo, int ol, int flush, int prm) { fixed (sbyte* b = o) return Run(h, P(i), il, (byte*)b + oo, ol, Flush(prm, flush)); }
        public static long deflateBufferBuffer(object d, long h, long i, int il, long o, int ol, int flush, int prm) => Run(h, P(i), il, P(o), ol, Flush(prm, flush));
        static int Flush(int prm, int flush) => flush;
        public static int getAdler(long h) => _zs[h].Adler;
        public static void reset(long h) { var z = _zs[h]; Z.CompressionNative_DeflateEnd(z.S); NativeMemory.Clear(z.S, (nuint)sizeof(ZS)); z.Adler = 1; if (Z.CompressionNative_DeflateInit2_(z.S, z.Level, 8, z.Bits, 8, z.Strategy) != 0) throw new java.lang.InternalError("zlib reset"); }
        public static void end(long h) { if (_zs.TryRemove(h, out var z)) { Z.CompressionNative_DeflateEnd(z.S); NativeMemory.Free(z.S); } }
    }
    static int Adler(int ad, byte* p, int n) { uint a = (uint)ad & 0xFFFF, b = (uint)ad >> 16; while (n > 0) { int k = Math.Min(n, 5552); n -= k; while (k-- > 0) { a += *p++; b += a; } a %= 65521; b %= 65521; } return (int)(b << 16 | a); }
    public static class java_util_zip_Inflater
    {
        public static void initIDs() { }
        public static long init(bool nowrap) { var z = new ZState { Bits = nowrap ? -15 : 15 }; return Open(z, s => Z.CompressionNative_InflateInit2_((ZS*)s, z.Bits)); }
        static long Run(object inf, long h, byte* i, int il, byte* o, int ol)
        {
            var z = _zs[h]; var s = z.S; s->NextIn = i; s->AvailIn = (uint)il; s->NextOut = o; s->AvailOut = (uint)ol;
            int r = Z.CompressionNative_Inflate(s, 1);
            z.Adler = Adler(z.Adler, o, ol - (int)s->AvailOut);
            if (r == -3)
            {
                F<int>(inf, "inputConsumed") = il - (int)s->AvailIn; F<int>(inf, "outputConsumed") = ol - (int)s->AvailOut;
                throw (java.lang.Throwable)Activator.CreateInstance(Rt.Refl.forName("java.util.zip.DataFormatException", true), Marshal.PtrToStringUTF8((nint)s->Msg))!;
            }
            if (r is -4 or -2) throw new java.lang.InternalError("inflate " + r);
            return Pack(z, il, ol, r == 1, r == 2);
        }
        public static long inflateBytesBytes(object d, long h, sbyte[] i, int io, int il, sbyte[] o, int oo, int ol) { fixed (sbyte* a = i, b = o) return Run(d, h, (byte*)a + io, il, (byte*)b + oo, ol); }
        public static long inflateBytesBuffer(object d, long h, sbyte[] i, int io, int il, long o, int ol) { fixed (sbyte* a = i) return Run(d, h, (byte*)a + io, il, P(o), ol); }
        public static long inflateBufferBytes(object d, long h, long i, int il, sbyte[] o, int oo, int ol) { fixed (sbyte* b = o) return Run(d, h, P(i), il, (byte*)b + oo, ol); }
        public static long inflateBufferBuffer(object d, long h, long i, int il, long o, int ol) => Run(d, h, P(i), il, P(o), ol);
        public static int getAdler(long h) => _zs[h].Adler;
        public static void reset(long h) { var z = _zs[h]; Z.CompressionNative_InflateEnd(z.S); NativeMemory.Clear(z.S, (nuint)sizeof(ZS)); z.Adler = 1; if (Z.CompressionNative_InflateInit2_(z.S, z.Bits) != 0) throw new java.lang.InternalError("zlib reset"); }
        public static void end(long h) { if (_zs.TryRemove(h, out var z)) { Z.CompressionNative_InflateEnd(z.S); NativeMemory.Free(z.S); } }
    }
    public static class sun_nio_fs_LinuxNativeDispatcher { public static void init() { } public static int posix_fadvise(int fd, long o, long n, int a) => 0; public static int directCopy0(int d, int s, long a) => -6; }
    public static class sun_nio_fs_UnixFileSystem
    {
        public static void bufferedCopy0(int dst, int src, long buf, int n, long cancel)
        {
            while (true)
            {
                nint r = U(C.read(src, P(buf), n)); if (r == 0) return;
                for (nint w = 0; w < r;) w += U(C.write(dst, P(buf) + w, r - w));
                if (cancel != 0 && *(int*)cancel != 0) throw UnixEx(125);
            }
        }
    }
    public static class java_io_ObjectStreamClass { public static void initNative() { } public static bool hasStaticInitializer(Type c) => Rt.Refl.HasClinit(c); }
}
