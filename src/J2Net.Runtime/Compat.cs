// What older target frameworks lack. netstandard2.1 is what Unity loads (Mono and IL2CPP); net8.0 is Godot 4's default.
using System.Runtime.CompilerServices;
#if NETSTANDARD2_1
#pragma warning disable CS8500   // pointers to managed types: only their size is asked for
namespace System.Runtime.CompilerServices
{
    static class IsExternalInit { }
    [AttributeUsage(AttributeTargets.All, Inherited = false)] sealed class RequiredMemberAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)] sealed class CompilerFeatureRequiredAttribute(string featureName) : Attribute { public string FeatureName { get; } = featureName; }
    /// the few members the runtime uses; a call through a function pointer with another signature reinterprets the reference
    static unsafe class Unsafe
    {
        static ref T Same<T>(ref T x) => ref x;
        static object SameObject(object o) => o;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static ref TTo As<TFrom, TTo>(ref TFrom r) => ref ((delegate*<ref TFrom, ref TTo>)(void*)(delegate*<ref TFrom, ref TFrom>)&Same<TFrom>)(ref r);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static T? As<T>(object? o) where T : class? => ((delegate*<object?, T?>)(void*)(delegate*<object, object>)&SameObject)(o);
        public static ref T NullRef<T>() where T : unmanaged => ref *(T*)null;
        public static ref T AsRef<T>(void* p) where T : unmanaged => ref *(T*)p;
        public static ref byte AddByteOffset(ref byte r, nint n) => ref System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref r, int.MaxValue)[(int)n];
        public static nint ByteOffset(ref byte a, ref byte b) { fixed (byte* x = &a, y = &b) return (nint)(y - x); }
        public static int SizeOf<T>() => sizeof(T);
    }
}
namespace System.Numerics
{
    static class BitOperations
    {
        public static int PopCount(uint x) { x -= x >> 1 & 0x55555555; x = (x & 0x33333333) + (x >> 2 & 0x33333333); return (int)(((x + (x >> 4) & 0x0F0F0F0F) * 0x01010101) >> 24); }
        public static int PopCount(ulong x) => PopCount((uint)x) + PopCount((uint)(x >> 32));
        public static int LeadingZeroCount(uint x) { if (x == 0) return 32; int n = 0; while ((x & 0x80000000) == 0) { x <<= 1; n++; } return n; }
        public static int LeadingZeroCount(ulong x) => x >> 32 != 0 ? LeadingZeroCount((uint)(x >> 32)) : 32 + LeadingZeroCount((uint)x);
        public static int TrailingZeroCount(int x) => TrailingZeroCount((uint)x);
        public static int TrailingZeroCount(uint x) => x == 0 ? 32 : 31 - LeadingZeroCount(x & (0 - x));
        public static int TrailingZeroCount(long x) => TrailingZeroCount((ulong)x);
        public static int TrailingZeroCount(ulong x) => x == 0 ? 64 : 63 - LeadingZeroCount(x & (0 - x));
        public static int Log2(uint x) => 31 - LeadingZeroCount(x | 1);
        public static int Log2(ulong x) => 63 - LeadingZeroCount(x | 1);
        public static uint RotateLeft(uint x, int n) => x << (n & 31) | x >> (-n & 31);
        public static ulong RotateLeft(ulong x, int n) => x << (n & 63) | x >> (-n & 63);
        public static uint RotateRight(uint x, int n) => RotateLeft(x, -n);
        public static ulong RotateRight(ulong x, int n) => RotateLeft(x, -n);
        public static uint RoundUpToPowerOf2(uint x) => x <= 1 ? x : x > 0x80000000 ? 0 : 1u << 32 - LeadingZeroCount(x - 1);
    }
}
namespace System.Collections.Generic
{
    sealed class ReferenceEqualityComparer : IEqualityComparer<object?>, System.Collections.IEqualityComparer
    {
        public static ReferenceEqualityComparer Instance { get; } = new();
        public new bool Equals(object? a, object? b) => ReferenceEquals(a, b);
        public int GetHashCode(object? o) => RuntimeHelpers.GetHashCode(o!);
    }
}
namespace System.Text
{
    readonly struct Rune(int value)
    {
        public int Value => value;
        public static bool IsValid(int c) => (uint)c < 0xD800 || c is > 0xDFFF and < 0x110000;
        static Rune Of(string s) => new(char.ConvertToUtf32(s, 0));
        public static Rune ToUpperInvariant(Rune r) => Of(char.ConvertFromUtf32(r.Value).ToUpperInvariant());
        public static Rune ToLowerInvariant(Rune r) => Of(char.ConvertFromUtf32(r.Value).ToLowerInvariant());
    }
}
namespace System
{
    /// members that newer .NET versions added to existing types
    static class NewerMembers
    {
        static readonly Random Shared1 = new(); static readonly System.Text.Encoding Latin = System.Text.Encoding.GetEncoding(28591);
        static bool Is(System.Runtime.InteropServices.OSPlatform p) => System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(p);
        sealed class SharedRandom : Random
        {
            public override int Next() { lock (Shared1) return Shared1.Next(); }
            public override double NextDouble() { lock (Shared1) return Shared1.NextDouble(); }
            public override void NextBytes(byte[] b) { lock (Shared1) Shared1.NextBytes(b); }
        }
        static readonly Random Safe = new SharedRandom();
        static double Step(double x, long d) => double.IsNaN(x) ? x : x == 0 ? BitConverter.Int64BitsToDouble(d > 0 ? 1 : unchecked((long)0x8000000000000001)) : d > 0 == double.IsPositiveInfinity(x) && double.IsInfinity(x) ? x : BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(x) + (x > 0 ? d : -d));
        static float Step(float x, int d) => float.IsNaN(x) ? x : x == 0 ? BitConverter.Int32BitsToSingle(d > 0 ? 1 : unchecked((int)0x80000001)) : d > 0 == float.IsPositiveInfinity(x) && float.IsInfinity(x) ? x : BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(x) + (x > 0 ? d : -d));
        static (double Hi, double Lo) Split(double a) { double c = 134217729.0 * a, h = c - (c - a); return (h, a - h); }
        extension(Math)
        {
            public static double BitDecrement(double x) => Step(x, -1);
            public static double BitIncrement(double x) => Step(x, 1);
            /// exact when a * b is close to -c, which is how cbrt uses it
            public static double FusedMultiplyAdd(double a, double b, double c) { double p = a * b; var (ah, al) = Split(a); var (bh, bl) = Split(b); return p + c + (((ah * bh - p) + ah * bl + al * bh) + al * bl); }
        }
        extension(MathF) { public static float BitDecrement(float x) => Step(x, -1); }
        extension(Array) { public static int MaxLength => 0x7FFFFFC7; public static void Clear(Array a) => Array.Clear(a, 0, a.Length); }
        extension(Environment) { public static long TickCount64 => System.Diagnostics.Stopwatch.GetTimestamp() / (System.Diagnostics.Stopwatch.Frequency / 1000); }
        extension(char)
        {
            public static bool IsAsciiDigit(char c) => c is >= '0' and <= '9';
            public static bool IsAsciiLetter(char c) => (c | 0x20) is >= 'a' and <= 'z';
            public static bool IsAsciiLetterOrDigit(char c) => c is >= '0' and <= '9' || (c | 0x20) is >= 'a' and <= 'z';
        }
        extension(Random r)
        {
            public static Random Shared => Safe;
            public long NextInt64(long bound) => (long)(r.NextDouble() * bound);
        }
        extension(System.Text.Encoding) { public static System.Text.Encoding Latin1 => Latin; }
        extension(Convert) { public static string ToHexString(byte[] b) => BitConverter.ToString(b).Replace("-", ""); }
        extension(System.Security.Cryptography.SHA256) { public static byte[] HashData(byte[] b) { using var h = System.Security.Cryptography.SHA256.Create(); return h.ComputeHash(b); } }
        extension(OperatingSystem)
        {
            public static bool IsWindows() => Is(System.Runtime.InteropServices.OSPlatform.Windows);
            public static bool IsMacOS() => Is(System.Runtime.InteropServices.OSPlatform.OSX);
        }
        extension(System.IO.File)
        {
            /// not atomic: this framework has no move that replaces (File.Replace refuses a missing target)
            public static void Move(string a, string b, bool overwrite)
            {
                if (overwrite && System.IO.File.Exists(b) && System.IO.Path.GetFullPath(a) != System.IO.Path.GetFullPath(b)) System.IO.File.Replace(a, b, null); else if (System.IO.Path.GetFullPath(a) != System.IO.Path.GetFullPath(b)) System.IO.File.Move(a, b);
            }
        }
        extension(System.IO.Directory)
        {
            public static System.IO.DirectoryInfo CreateTempSubdirectory(string? prefix) => System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N")));
        }
        public static T CreateDelegate<T>(this System.Reflection.MethodInfo m) where T : Delegate => (T)m.CreateDelegate(typeof(T));
        public static void ReadExactly(this System.IO.Stream s, byte[] b) { for (int n = 0, k; n < b.Length; n += k) if ((k = s.Read(b, n, b.Length - n)) <= 0) throw new System.IO.EndOfStreamException(); }
        public static long GetBitLength(this System.Numerics.BigInteger v) { if (v.Sign < 0) v = -v - 1; var b = v.ToByteArray(); int n = b.Length; while (n > 0 && b[n - 1] == 0) n--; return n == 0 ? 0 : (n - 1) * 8L + 32 - System.Numerics.BitOperations.LeadingZeroCount((uint)b[n - 1]); }
        public static System.Reflection.ConstructorInfo? GetConstructor(this Type t, System.Reflection.BindingFlags f, Type[] ps) => t.GetConstructor(f, null, ps, null);
        public static System.Reflection.MethodInfo? GetMethod(this Type t, string n, System.Reflection.BindingFlags f, Type[] ps) => t.GetMethod(n, f, null, ps, null);
    }
}
#endif

namespace J2Net
{
    /// Interlocked for any primitive type (.NET 9 has it for all; before, only 4 and 8 bytes)
    static class Atomic
    {
#if NET9_0_OR_GREATER
        internal static T Cas<T>(ref T r, T value, T expected) where T : struct => System.Threading.Interlocked.CompareExchange(ref r, value, expected);
        internal static T Swap<T>(ref T r, T value) where T : struct => System.Threading.Interlocked.Exchange(ref r, value);
#else
        static readonly object Small = new();   // 1 and 2 bytes: a lock
        internal static T Cas<T>(ref T r, T value, T expected) where T : struct
        {
            if (Unsafe.SizeOf<T>() == 4) { int o = System.Threading.Interlocked.CompareExchange(ref Unsafe.As<T, int>(ref r), Unsafe.As<T, int>(ref value), Unsafe.As<T, int>(ref expected)); return Unsafe.As<int, T>(ref o); }
            if (Unsafe.SizeOf<T>() == 8) { long o = System.Threading.Interlocked.CompareExchange(ref Unsafe.As<T, long>(ref r), Unsafe.As<T, long>(ref value), Unsafe.As<T, long>(ref expected)); return Unsafe.As<long, T>(ref o); }
            lock (Small) { var o = r; if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(o, expected)) r = value; return o; }
        }
        internal static T Swap<T>(ref T r, T value) where T : struct { while (true) { var o = r; if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(Cas(ref r, value, o), o)) return o; } }
#endif
    }
}
