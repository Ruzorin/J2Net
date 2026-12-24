// C# bodies of native JDK methods (full JDK mode, Translator.EmitNative): nested class = Java class with '_' for '/' and '$'.
// Instance methods take the receiver first. Fields of JDK objects are reached by name (F).
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace J2Net;

public static unsafe partial class Natives
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type, string), long> _off = new();
    static long Off(Type t, string f) => _off.GetOrAdd((t, f), k => { if (!RuntimeFeature.IsDynamicCodeSupported) return AotOff(k.Item1, k.Item2); for (var c = k.Item1; c is not null; c = c.BaseType) if (c.GetField(k.Item2, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly) is { } fi) return Rt.Mem.Offset(fi); throw new java.lang.NoSuchFieldError(k.Item2); });
    static long AotOff(Type t, string f) { for (var c = t; c is not null && c != typeof(object); c = c.BaseType) try { return Rt.Mem.AotOffset(c, f); } catch (java.lang.UnsupportedOperationException) { } throw new java.lang.NoSuchFieldError(f); }
    /// an instance field of a JDK object by its Java name
    static ref T F<T>(object o, string f) => ref Unsafe.As<byte, T>(ref Rt.Mem.At(o, Off(o.GetType(), f)));

    public static class jdk_internal_misc_Unsafe
    {
        static ref byte M(object? o, long f) => ref Rt.Mem.At(o, f);
        public static int getInt(object u, object? o, long f) => Unsafe.As<byte, int>(ref M(o, f));
        public static void putInt(object u, object? o, long f, int v) => Unsafe.As<byte, int>(ref M(o, f)) = v;
        public static int getIntVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, int>(ref M(o, f)));
        public static void putIntVolatile(object u, object? o, long f, int v) { Volatile.Write(ref Unsafe.As<byte, int>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static long getLong(object u, object? o, long f) => Unsafe.As<byte, long>(ref M(o, f));
        public static void putLong(object u, object? o, long f, long v) => Unsafe.As<byte, long>(ref M(o, f)) = v;
        public static long getLongVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, long>(ref M(o, f)));
        public static void putLongVolatile(object u, object? o, long f, long v) { Volatile.Write(ref Unsafe.As<byte, long>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static bool getBoolean(object u, object? o, long f) => Unsafe.As<byte, bool>(ref M(o, f));
        public static void putBoolean(object u, object? o, long f, bool v) => Unsafe.As<byte, bool>(ref M(o, f)) = v;
        public static bool getBooleanVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, bool>(ref M(o, f)));
        public static void putBooleanVolatile(object u, object? o, long f, bool v) { Volatile.Write(ref Unsafe.As<byte, bool>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static sbyte getByte(object u, object? o, long f) => Unsafe.As<byte, sbyte>(ref M(o, f));
        public static void putByte(object u, object? o, long f, sbyte v) => Unsafe.As<byte, sbyte>(ref M(o, f)) = v;
        public static sbyte getByteVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, sbyte>(ref M(o, f)));
        public static void putByteVolatile(object u, object? o, long f, sbyte v) { Volatile.Write(ref Unsafe.As<byte, sbyte>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static short getShort(object u, object? o, long f) => Unsafe.As<byte, short>(ref M(o, f));
        public static void putShort(object u, object? o, long f, short v) => Unsafe.As<byte, short>(ref M(o, f)) = v;
        public static short getShortVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, short>(ref M(o, f)));
        public static void putShortVolatile(object u, object? o, long f, short v) { Volatile.Write(ref Unsafe.As<byte, short>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static char getChar(object u, object? o, long f) => Unsafe.As<byte, char>(ref M(o, f));
        public static void putChar(object u, object? o, long f, char v) => Unsafe.As<byte, char>(ref M(o, f)) = v;
        public static char getCharVolatile(object u, object? o, long f) => (char)Volatile.Read(ref Unsafe.As<byte, ushort>(ref M(o, f)));
        public static void putCharVolatile(object u, object? o, long f, char v) { Volatile.Write(ref Unsafe.As<byte, ushort>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static float getFloat(object u, object? o, long f) => Unsafe.As<byte, float>(ref M(o, f));
        public static void putFloat(object u, object? o, long f, float v) => Unsafe.As<byte, float>(ref M(o, f)) = v;
        public static float getFloatVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, float>(ref M(o, f)));
        public static void putFloatVolatile(object u, object? o, long f, float v) { Volatile.Write(ref Unsafe.As<byte, float>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static double getDouble(object u, object? o, long f) => Unsafe.As<byte, double>(ref M(o, f));
        public static void putDouble(object u, object? o, long f, double v) => Unsafe.As<byte, double>(ref M(o, f)) = v;
        public static double getDoubleVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, double>(ref M(o, f)));
        public static void putDoubleVolatile(object u, object? o, long f, double v) { Volatile.Write(ref Unsafe.As<byte, double>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static object? getReference(object u, object? o, long f) => Unsafe.As<byte, object?>(ref M(o, f));
        public static void putReference(object u, object? o, long f, object? v) => Unsafe.As<byte, object?>(ref M(o, f)) = v;
        public static object? getReferenceVolatile(object u, object? o, long f) => Volatile.Read(ref Unsafe.As<byte, object?>(ref M(o, f)));
        public static void putReferenceVolatile(object u, object? o, long f, object? v) { Volatile.Write(ref Unsafe.As<byte, object?>(ref M(o, f)), v); Interlocked.MemoryBarrier(); }
        public static bool compareAndSetInt(object u, object? o, long f, int e, int x) => Interlocked.CompareExchange(ref Unsafe.As<byte, int>(ref M(o, f)), x, e) == e;
        public static int compareAndExchangeInt(object u, object? o, long f, int e, int x) => Interlocked.CompareExchange(ref Unsafe.As<byte, int>(ref M(o, f)), x, e);
        public static bool compareAndSetLong(object u, object? o, long f, long e, long x) => Interlocked.CompareExchange(ref Unsafe.As<byte, long>(ref M(o, f)), x, e) == e;
        public static long compareAndExchangeLong(object u, object? o, long f, long e, long x) => Interlocked.CompareExchange(ref Unsafe.As<byte, long>(ref M(o, f)), x, e);
        public static bool compareAndSetReference(object u, object? o, long f, object? e, object? x) => ReferenceEquals(Interlocked.CompareExchange(ref Unsafe.As<byte, object?>(ref M(o, f)), x, e), e);
        public static object? compareAndExchangeReference(object u, object? o, long f, object? e, object? x) => Interlocked.CompareExchange(ref Unsafe.As<byte, object?>(ref M(o, f)), x, e);
        public static void fullFence(object u) => Interlocked.MemoryBarrier();
        public static long allocateMemory0(object u, long n) => (long)NativeMemory.Alloc((nuint)n);
        public static long reallocateMemory0(object u, long p, long n) => (long)NativeMemory.Realloc((void*)p, (nuint)n);
        public static void freeMemory0(object u, long p) => NativeMemory.Free((void*)p);
        public static void setMemory0(object u, object? o, long f, long n, sbyte v) { for (long i = 0; i < n; i++) M(o, f + i) = (byte)v; }
        public static void copyMemory0(object u, object? a, long af, object? b, long bf, long n)
        {
            if (n == 0) return;
            fixed (byte* p = &M(a, af)) fixed (byte* q = &M(b, bf)) Buffer.MemoryCopy(p, q, n, n);
        }
        public static void copySwapMemory0(object u, object? a, long af, object? b, long bf, long n, long e)
        {
            var t = new byte[n]; copyMemory0(u, a, af, t, Rt.Mem.ArrayBase, n);
            for (long i = 0; i < n; i += e) Array.Reverse(t, (int)i, (int)e);
            copyMemory0(u, t, Rt.Mem.ArrayBase, b, bf, n);
        }
        public static long objectFieldOffset0(object u, java.lang.reflect.Field f) => Rt.Mem.Offset(f.F.Info);
        public static long objectFieldOffset1(object u, Type c, string n)
        {
            try { return Off(c, n); } catch (java.lang.NoSuchFieldError) { throw new java.lang.InternalError(n); }
        }
        public static long staticFieldOffset0(object u, java.lang.reflect.Field f) => 0;
        public static object staticFieldBase0(object u, java.lang.reflect.Field f) => Rt.Mem.StaticBase(f.F.Info);
        public static bool shouldBeInitialized0(object u, Type c) => false;
        public static void ensureClassInitialized0(object u, Type c) => RuntimeHelpers.RunClassConstructor(c.TypeHandle);
        public static int arrayBaseOffset0(object u, Type c) => (int)Rt.Mem.ArrayBase;
        public static int arrayIndexScale0(object u, Type c) => Rt.Mem.Scale(c.GetElementType()!);
        public static object allocateInstance(object u, Type c) { RuntimeHelpers.RunClassConstructor(c.TypeHandle); return RuntimeHelpers.GetUninitializedObject(c); }
        public static void throwException(object u, java.lang.Throwable t) => throw t;
        public static void park(object u, bool abs, long time) => java.lang.Thread.Park(abs, time);
        public static void unpark(object u, object? t) => (t as java.lang.Thread)?.Unpark();
    }

    public static class java_lang_Runtime
    {
        public static int availableProcessors(object r) => Environment.ProcessorCount;
        public static long freeMemory(object r) => Math.Max(0, totalMemory(r) - GC.GetTotalMemory(false));
        public static long totalMemory(object r) => GC.GetGCMemoryInfo().TotalCommittedBytes is > 0 and var b ? b : GC.GetTotalMemory(false);
        public static long maxMemory(object r) => GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        public static void gc(object r) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
    }
    public static class java_lang_Shutdown { public static void beforeHalt() { } internal static volatile bool Halting; public static void halt0(int c) { Halting = true; Console.Out.Flush(); Environment.Exit(c); } }
    public static class java_lang_System
    {
        public static long currentTimeMillis() => Rt.JSystem.currentTimeMillis();
        public static long nanoTime() => Rt.JSystem.nanoTime();
        public static void arraycopy(object a, int ap, object b, int bp, int n) => Rt.JSystem.arraycopy(a, ap, b, bp, n);
        public static int identityHashCode(object? o) => Rt.JSystem.identityHashCode(o);
        public static string? prop0(string k) => k switch
        {
            "java.home" => Jdk.Home, "java.version" => Jdk.Version, "user.dir" => Environment.CurrentDirectory, "user.home" => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "user.name" => Environment.UserName,
            "java.io.tmpdir" => Path.GetTempPath().TrimEnd('/', '\\') is { Length: > 0 } tp ? tp : "/", "file.separator" => Path.DirectorySeparatorChar.ToString(), "path.separator" => Path.PathSeparator.ToString(), "line.separator" => Environment.NewLine,
            "os.name" => OperatingSystem.IsWindows() ? "Windows 11" : OperatingSystem.IsMacOS() ? "Mac OS X" : "Linux",
            "os.arch" => RuntimeInformation.OSArchitecture switch { Architecture.X64 => "amd64", Architecture.Arm64 => "aarch64", _ => "x86" }, "os.version" => Environment.OSVersion.Version.ToString(),
            _ => null,
        };
        public static string[] env0() { var l = new List<string>(); foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables()) { l.Add((string)e.Key); l.Add((string?)e.Value ?? ""); } return l.ToArray(); }
        public static sbyte[]? resource0(string module, string path) => Rt.SB(Jdk.Resource(module, path));
        public static void write0(int fd, sbyte[] b, int off, int n) => java_io_FileOutputStream.Std(fd).Write((byte[])(Array)b, off, n);
        public static void atExit0(object r) => AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (!java_lang_Shutdown.Halting) ((java.lang.Runnable)r).run(); };
        public static void flush0(int fd) => java_io_FileOutputStream.Std(fd).Flush();
    }
    public static class j2net_glue_Boot
    {
        public static sbyte[]? resource0(string p) => Rt.SB(Jdk.FindResource(p));
        public static Type? find0(string n, bool init) { try { return Rt.Refl.ClassForName(n) is null ? null : Rt.Refl.forName(n, init); } catch (java.lang.ClassNotFoundException) { return null; } }
        public static bool isJdk(Type c) { while (c.HasElementType) c = c.GetElementType()!; return c.Assembly == typeof(Natives).Assembly || c.Assembly == typeof(object).Assembly || c.Assembly.GetName().Name!.StartsWith("j2net.lib.jdk.", StringComparison.Ordinal); }
        public static string[] providers0(string s) => Jdk.Providers(s);
    }
    public static class j2net_patch_jdk_internal_reflect_ReflectionFactory
    {
        public static object ctor0(Type c, object? sup) => new java.lang.reflect.Constructor(c, (java.lang.reflect.Constructor?)sup);
    }
    public static class java_lang_StackWalker
    {
        public static object[] frames0()
        {
            var l = new List<object>();
            foreach (var f in new System.Diagnostics.StackTrace(1, false).GetFrames())
            {
                if (f.GetMethod() is not { DeclaringType: { } t } m || t.Namespace is "J2Net" or "J2Net.Cli" || t.FullName!.StartsWith("System.", StringComparison.Ordinal) || t.FullName.StartsWith("java.lang.StackWalker", StringComparison.Ordinal) || t.FullName == "java.lang.reflect.Method") continue;
                l.Add(new java.lang.StackTraceElement(Rt.JClass.getName(t), m.Name == ".ctor" ? "<init>" : m.Name == ".cctor" ? "<clinit>" : m.Name.Split("$j2n")[0], null, -1)); l.Add(t);
            }
            return l.ToArray();
        }
    }
    public static class java_lang_ProcessImpl
    {
        static System.Diagnostics.Process Q(object p) => (System.Diagnostics.Process)p;
        public static object start0(string[] cmd, string[]? env, string? dir, bool merge)
        {
            if (merge) throw new java.io.IOException("redirectErrorStream is not supported");
            var i = new System.Diagnostics.ProcessStartInfo(cmd[0]) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = dir ?? "" };
            foreach (var a in cmd.Skip(1)) i.ArgumentList.Add(a);
            if (env is not null) { i.Environment.Clear(); for (int k = 0; k < env.Length; k += 2) i.Environment[env[k]] = env[k + 1]; }
            try { return System.Diagnostics.Process.Start(i)!; } catch (System.ComponentModel.Win32Exception e) { throw new java.io.IOException("Cannot run program \"" + cmd[0] + "\": error=" + e.NativeErrorCode + ", " + e.Message); }
        }
        public static int read0(object p, int w, sbyte[] b, int o, int n) => (w == 1 ? Q(p).StandardOutput : Q(p).StandardError).BaseStream.Read((byte[])(Array)b, o, n) is > 0 and var r ? r : -1;
        public static void write0(object p, sbyte[] b, int o, int n) { Q(p).StandardInput.BaseStream.Write((byte[])(Array)b, o, n); Q(p).StandardInput.BaseStream.Flush(); }
        public static void close0(object p) => Q(p).StandardInput.Close();
        public static int wait0(object p, long ms) { if (ms < 0) Q(p).WaitForExit(); else if (!Q(p).WaitForExit((int)Math.Min(ms, int.MaxValue))) return int.MinValue; return Q(p).ExitCode; }
        public static void kill0(object p) { try { Q(p).Kill(); } catch (InvalidOperationException) { } }
        public static long pid0(object p) => Q(p).Id;
    }
    public static class jdk_internal_misc_CDS
    {
        public static int getCDSConfigStatus() => 0; public static void logLambdaFormInvoker(string s) { } public static void initializeFromArchive(Type c) { } public static void defineArchivedModules(object? a, object? b) { }
        public static long getRandomSeedForDumping() => 0; public static bool needsClassInitBarrier0(Type c) => false;
    }
    public static class jdk_internal_loader_BootLoader { public static void setBootLoaderUnnamedModule0(object m) { } public static string[] getSystemPackageNames() => Array.Empty<string>(); public static string? getSystemPackageLocation(string n) => null; }
    public static class jdk_internal_loader_NativeLibraries { public static string? findBuiltinLib(string n) => null; }
    public static class java_lang_Module { public static void defineModule0(object m, bool open, string? v, string? loc, object[] pns) { } public static void addReads0(object a, object? b) { } public static void addExports0(object a, string n, object? b) { } public static void addExportsToAll0(object a, string n) { } public static void addExportsToAllUnnamed0(object a, string n) { } }
    public static class jdk_internal_misc_PreviewFeatures { public static bool isPreviewEnabled() => false; }
    public static class jdk_internal_misc_VM
    {
        public static object? latestUserDefinedLoader0() => null; public static long getuid() => 0; public static long geteuid() => 0; public static long getgid() => 0; public static long getegid() => 0;
        public static long getNanoTimeAdjustment(long off) { var t = DateTime.UtcNow - DateTime.UnixEpoch; return (t.Ticks - off * TimeSpan.TicksPerSecond) * 100; }
        public static string[] getRuntimeArguments() => Array.Empty<string>(); public static void initialize() { }
    }
    public static class jdk_internal_reflect_Reflection
    {
        /// the class that called the caller-sensitive method (which the translator marks NoInlining)
        public static Type getCallerClass()
        {
            bool inTarget = false;
            foreach (var f in new System.Diagnostics.StackTrace(1, false).GetFrames())
            {
                if (f.GetMethod() is not { DeclaringType: { } t } m || t.Namespace is "J2Net" or "System.Reflection" or "System" || t.FullName is "jdk.internal.reflect.Reflection" or "java.lang.reflect.Method" or "java.lang.reflect.Constructor") continue;
                if (inTarget) return t; inTarget = true;
            }
            return typeof(object);
        }
        public static int getClassAccessFlags(Type c) => Rt.JClass.getModifiers(c);
        public static bool areNestMates(Type a, Type b) => Rt.JClass.getNestHost(a) == Rt.JClass.getNestHost(b);
    }
    public static class java_lang_ref_Finalizer { public static bool isFinalizationEnabled() => false; }
    public static class java_util_TimeZone
    {
        public static string? getSystemTimeZoneID(string home) => TimeZoneInfo.TryConvertWindowsIdToIanaId(TimeZoneInfo.Local.Id, out var iana) ? iana : TimeZoneInfo.Local.Id is "" or "Local" ? null : TimeZoneInfo.Local.Id == "Etc/UTC" ? "Etc/UTC" : TimeZoneInfo.Local.Id;
        public static string getSystemGMTOffsetID() { var o = TimeZoneInfo.Local.BaseUtcOffset; return o == TimeSpan.Zero ? "GMT" : $"GMT{(o < TimeSpan.Zero ? "-" : "+")}{Math.Abs(o.Hours):00}:{Math.Abs(o.Minutes):00}"; }
    }
    public static class java_util_zip_CRC32
    {
        static readonly uint[] T = Table(); static uint[] Table() { var t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; t[i] = c; } return t; }
        static int Run(int crc, ReadOnlySpan<byte> b) { uint c = ~(uint)crc; foreach (var x in b) c = T[(c ^ x) & 255] ^ (c >> 8); return (int)~c; }
        public static int update(int crc, int b) => Run(crc, new[] { (byte)b });
        public static int updateBytes0(int crc, sbyte[] b, int off, int n) => Run(crc, new ReadOnlySpan<byte>((byte[])(Array)b, off, n));
        public static int updateByteBuffer0(int crc, long p, int off, int n) => Run(crc, new ReadOnlySpan<byte>((byte*)p + off, n));
    }
    public static class java_util_zip_Adler32
    {
        static int Run(int ad, ReadOnlySpan<byte> s) { uint a = (uint)ad & 0xFFFF, b = (uint)ad >> 16; foreach (var x in s) { a = (a + x) % 65521; b = (b + a) % 65521; } return (int)(b << 16 | a); }
        public static int update(int ad, int b) => Run(ad, new[] { (byte)b });
        public static int updateBytes(int ad, sbyte[] b, int off, int n) => Run(ad, new ReadOnlySpan<byte>((byte[])(Array)b, off, n));
        public static int updateByteBuffer(int ad, long p, int off, int n) => Run(ad, new ReadOnlySpan<byte>((byte*)p + off, n));
    }
    public static class java_lang_StrictMath
    {
        public static double sqrt(double d) => Math.Sqrt(d);
    }

    // ------------------------------------------------------------------ java.io files (handles kept in the FileDescriptor's fd number)
    static readonly System.Collections.Concurrent.ConcurrentDictionary<int, Stream> _fds = new();
    static int _nextFd = 1_000_000;
    static int FdOf(object o) => F<object?>(o, "fd") is { } fd ? F<int>(fd, "fd") : -1;
    static Stream S(object o) { int n = FdOf(o); return n is >= 0 and <= 2 ? java_io_FileOutputStream.Std(n) : _fds.TryGetValue(n, out var s) ? s : throw new java.io.IOException("Stream Closed"); }
    static void Open(object o, string path, FileMode m, FileAccess a)
    {
        try
        {
            if (Directory.Exists(path)) throw new java.io.FileNotFoundException(path + " (Is a directory)");
            var s = new FileStream(path, m, a, FileShare.ReadWrite | FileShare.Delete, 1); int n = Interlocked.Increment(ref _nextFd); _fds[n] = s; F<int>(F<object>(o, "fd"), "fd") = n;
        }
        catch (System.Exception e) when (e is IOException or UnauthorizedAccessException) { throw new java.io.FileNotFoundException(path + (e is UnauthorizedAccessException ? " (Permission denied)" : e is FileNotFoundException or DirectoryNotFoundException ? " (No such file or directory)" : " (" + e.Message + ")")); }
    }
    static T Io<T>(Func<T> f) { try { return f(); } catch (System.Exception e) when (e is IOException or UnauthorizedAccessException or ObjectDisposedException or NotSupportedException) { throw new java.io.IOException(e.Message); } }
    static void Range(sbyte[] b, int off, int n) { if (b is null) throw new java.lang.NullPointerException(); if (off < 0 || n < 0 || off > b.Length - n) throw new java.lang.IndexOutOfBoundsException(); }
    static int Read(object o, sbyte[] b, int off, int n) { Range(b, off, n); return n == 0 ? 0 : Io(() => S(o).Read((byte[])(Array)b, off, n)) is > 0 and var r ? r : -1; }
    public static class java_io_FileDescriptor
    {
        public static void close0(object fd) { if (_fds.TryRemove(F<int>(fd, "fd"), out var s)) s.Dispose(); F<int>(fd, "fd") = -1; }
        public static long getHandle(int d) => -1; public static bool getAppend(int fd) => false; public static void sync0(object fd) { if (_fds.TryGetValue(F<int>(fd, "fd"), out var s)) s.Flush(); }
    }
    public static class java_io_FileCleanable { public static void cleanupClose0(int fd, long h) { if (_fds.TryRemove(fd, out var s)) s.Dispose(); } }
    public static class java_io_FileInputStream
    {
        public static void open0(object o, string p) => Open(o, p, FileMode.Open, FileAccess.Read);
        public static int read0(object o) => Io(() => S(o).ReadByte());
        public static int readBytes(object o, sbyte[] b, int off, int n) => Read(o, b, off, n);
        public static long length0(object o) => Io(() => S(o) is FileStream f ? f.Length : 0); public static long position0(object o) => Io(() => S(o) is FileStream f ? f.Position : 0);
        public static long skip0(object o, long n) => Io(() => { var s = S(o); long p = s.Position; s.Position = p + n; return n; });
        public static int available0(object o) => Io(() => S(o) is FileStream f ? (int)Math.Min(int.MaxValue, Math.Max(0, f.Length - f.Position)) : 0);
        public static bool isRegularFile0(object o, object fd) => S(o) is FileStream;
    }
    public static class java_io_FileOutputStream
    {
        static readonly Lazy<Stream> In = new(Console.OpenStandardInput), Out = new(Console.OpenStandardOutput), Err = new(Console.OpenStandardError);
        internal static Stream Std(int fd) => (fd == 0 ? In : fd == 1 ? Out : Err).Value;
        public static void open0(object o, string p, bool append) => Open(o, p, append ? FileMode.Append : FileMode.Create, FileAccess.Write);
        public static void write(object o, int b, bool append) => Io(() => { S(o).WriteByte((byte)b); return 0; });
        public static void writeBytes(object o, sbyte[] b, int off, int n, bool append) { Range(b, off, n); Io(() => { S(o).Write((byte[])(Array)b, off, n); return 0; }); }
    }
    public static class java_io_RandomAccessFile
    {
        public static void open0(object o, string p, int mode) => Open(o, p, (mode & 1) != 0 ? FileMode.Open : FileMode.OpenOrCreate, (mode & 1) != 0 ? FileAccess.Read : FileAccess.ReadWrite);
        public static int read0(object o) => Io(() => S(o).ReadByte()); public static int readBytes0(object o, sbyte[] b, int off, int n) => Read(o, b, off, n);
        public static void write0(object o, int b) => Io(() => { S(o).WriteByte((byte)b); return 0; }); public static void writeBytes0(object o, sbyte[] b, int off, int n) => Io(() => { S(o).Write((byte[])(Array)b, off, n); return 0; });
        public static long getFilePointer(object o) => Io(() => S(o).Position); public static void seek0(object o, long p) => Io(() => S(o).Position = p);
        public static long length0(object o) => Io(() => S(o).Length); public static void setLength0(object o, long n) => Io(() => { S(o).SetLength(n); return 0; });
    }
    public static class java_io_UnixFileSystem
    {
        static string P(object f) => F<string>(f, "path");
        static FileSystemInfo? I(object f) { var p = P(f); return Directory.Exists(p) ? new DirectoryInfo(p) : File.Exists(p) ? new FileInfo(p) : null; }
        public static string canonicalize0(object u, string p) { var f = Path.GetFullPath(p); try { return new FileInfo(f).ResolveLinkTarget(true)?.FullName ?? f; } catch (IOException) { return f; } }
        public static int getBooleanAttributes0(object u, object f) => I(f) switch { DirectoryInfo => 5, FileInfo => 3, _ => 0 };
        public static bool checkAccess0(object u, object f, int a) => I(f) is { } i && (OperatingSystem.IsWindows() ? (a & 2) == 0 || (i.Attributes & FileAttributes.ReadOnly) == 0 : access(P(f), a) == 0);
        [DllImport("libc")] static extern int access(string p, int m);
        public static long getLastModifiedTime0(object u, object f) => I(f) is { } i ? new DateTimeOffset(i.LastWriteTimeUtc).ToUnixTimeMilliseconds() : 0;
        public static long getLength0(object u, object f) => I(f) switch { FileInfo i => i.Length, DirectoryInfo => 4096, _ => 0 };
        public static bool createFileExclusively0(object u, string p) { try { new FileStream(p, FileMode.CreateNew).Dispose(); return true; } catch (IOException) when (File.Exists(p) || Directory.Exists(p)) { return false; } catch (System.Exception e) when (e is IOException or UnauthorizedAccessException) { throw new java.io.IOException(e is DirectoryNotFoundException ? "No such file or directory" : "Permission denied"); } }
        static bool Try(Action a) { try { a(); return true; } catch (System.Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } }
        public static bool delete0(object u, object f) => I(f) switch { DirectoryInfo d => Try(() => d.Delete(false)), FileInfo i => Try(i.Delete), _ => false };
        public static string[]? list0(object u, object f) => I(f) is DirectoryInfo d ? d.GetFileSystemInfos().Select(x => x.Name).ToArray() : null;
        public static bool createDirectory0(object u, object f) => I(f) is null && Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(P(f)))) && Try(() => Directory.CreateDirectory(P(f)));
        static unsafe bool Posix(string a, string b) { fixed (byte* x = System.Text.Encoding.UTF8.GetBytes(a + "\0"), y = System.Text.Encoding.UTF8.GetBytes(b + "\0")) return C.rename(x, y) == 0; }
        public static bool rename0(object u, object a, object b) => !OperatingSystem.IsWindows() ? Posix(P(a), P(b)) : I(a) switch { DirectoryInfo d => Try(() => d.MoveTo(P(b))), FileInfo i => Try(() => i.MoveTo(P(b), false)), _ => false };   // Windows does not replace a target
        public static bool setLastModifiedTime0(object u, object f, long t) => I(f) is { } i && Try(() => i.LastWriteTimeUtc = DateTimeOffset.FromUnixTimeMilliseconds(t).UtcDateTime);
        public static bool setReadOnly0(object u, object f) => I(f) is { } i && Try(() => i.Attributes |= FileAttributes.ReadOnly);
        public static bool setPermission0(object u, object f, int a, bool on, bool owner) => I(f) is not null && !OperatingSystem.IsWindows() && Try(() => { var m = File.GetUnixFileMode(P(f)); var bit = owner ? (UnixFileMode)(a << 6) : (UnixFileMode)(a << 6 | a << 3 | a); File.SetUnixFileMode(P(f), on ? m | bit : m & ~bit); });
        public static long getSpace0(object u, object f, int t) { try { var d = new DriveInfo(Path.GetFullPath(P(f))); return t == 0 ? d.TotalSize : t == 1 ? d.TotalFreeSpace : d.AvailableFreeSpace; } catch (System.Exception) { return 0; } }
        public static long getNameMax0(object u, string p) => 255;
    }
}
