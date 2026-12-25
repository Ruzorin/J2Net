// Native methods of the JDK's Unix file system provider and file channels (full JDK mode, Linux and macOS) on libc.
using System.Runtime.InteropServices;
using System.Text;

namespace J2Net;

public static unsafe partial class Natives
{
    static class C
    {
        const string L = "libc";
        [DllImport(L, SetLastError = true)] public static extern int open(byte* p, int f, int m);
        [DllImport(L, SetLastError = true)] public static extern int close(int fd);
        [DllImport(L, SetLastError = true)] public static extern int dup(int fd);
        [DllImport(L, SetLastError = true)] public static extern nint read(int fd, byte* b, nint n);
        [DllImport(L, SetLastError = true)] public static extern nint write(int fd, byte* b, nint n);
        [DllImport(L, SetLastError = true)] public static extern nint pread(int fd, byte* b, nint n, long o);
        [DllImport(L, SetLastError = true)] public static extern nint pwrite(int fd, byte* b, nint n, long o);
        [DllImport(L, SetLastError = true)] public static extern nint readv(int fd, byte* v, int n);
        [DllImport(L, SetLastError = true)] public static extern nint writev(int fd, byte* v, int n);
        [DllImport(L, SetLastError = true)] public static extern long lseek(int fd, long o, int w);
        [DllImport(L, SetLastError = true)] public static extern int ftruncate(int fd, long n);
        [DllImport(L, SetLastError = true)] public static extern int fsync(int fd);
        [DllImport(L, SetLastError = true)] public static extern int access(byte* p, int m);
        [DllImport(L, SetLastError = true)] public static extern int mkdir(byte* p, int m);
        [DllImport(L, SetLastError = true)] public static extern int rmdir(byte* p);
        [DllImport(L, SetLastError = true)] public static extern int unlink(byte* p);
        [DllImport(L, SetLastError = true)] public static extern int rename(byte* a, byte* b);
        [DllImport(L, SetLastError = true)] public static extern int link(byte* a, byte* b);
        [DllImport(L, SetLastError = true)] public static extern int symlink(byte* a, byte* b);
        [DllImport(L, SetLastError = true)] public static extern int chmod(byte* p, int m);
        [DllImport(L, SetLastError = true)] public static extern int fchmod(int fd, int m);
        [DllImport(L, SetLastError = true)] public static extern int chown(byte* p, int u, int g);
        [DllImport(L, SetLastError = true)] public static extern int fchown(int fd, int u, int g);
        [DllImport(L, SetLastError = true)] public static extern int lchown(byte* p, int u, int g);
        [DllImport(L)] public static extern byte** getpwuid(int u);
        [DllImport(L)] public static extern byte** getgrgid(int g);
        [DllImport(L)] public static extern byte** getpwnam(byte* n);
        [DllImport(L)] public static extern byte** getgrnam(byte* n);
        [DllImport(L, SetLastError = true)] public static extern nint readlink(byte* p, byte* b, nint n);
        [DllImport(L, SetLastError = true)] public static extern byte* realpath(byte* p, byte* b);
        [DllImport(L, SetLastError = true)] public static extern int utimensat(int d, byte* p, long* ts, int f);
        [DllImport(L, SetLastError = true)] public static extern int futimens(int fd, long* ts);
        [DllImport(L)] public static extern void free(void* p);
        [DllImport(L)] public static extern byte* strerror(int e);
        // .NET's own portable stat wrapper (struct layout: FileStatus of System.Native)
        [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat", SetLastError = true)] public static extern int stat(byte* p, St* s);
        [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat", SetLastError = true)] public static extern int lstat(byte* p, St* s);
        [DllImport("libSystem.Native", EntryPoint = "SystemNative_FStat", SetLastError = true)] public static extern int fstat(nint fd, St* s);
        [DllImport("libSystem.Native", EntryPoint = "SystemNative_ConvertErrorPalToPlatform")] public static extern int plat(int e);
    }
    [StructLayout(LayoutKind.Sequential)] struct St { public int Flags, Mode; public uint Uid, Gid; public long Size, ATime, ATimeNs, MTime, MTimeNs, CTime, CTimeNs, BTime, BTimeNs, Dev, RDev, Ino; public uint UserFlags; }
    static int Errno => Marshal.GetLastPInvokeError();
    static java.lang.Throwable UnixEx(int errno) => (java.lang.Throwable)Rt.Refl.forName("sun.nio.fs.UnixException", true).GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, new[] { typeof(int) })!.Invoke(new object[] { errno });
    static nint U(nint r) => r == -1 ? throw UnixEx(Errno) : r;
    static sbyte[] Bytes(byte* p) { int n = 0; while (p[n] != 0) n++; var b = new sbyte[n]; for (int i = 0; i < n; i++) b[i] = (sbyte)p[i]; return b; }
    static sbyte[] Utf(string s) => Rt.SB(Encoding.UTF8.GetBytes(s))!;
    static byte* P(long a) => (byte*)a;

    public static class sun_nio_fs_UnixNativeDispatcher
    {
        public static int init() => 1 << 16;   // openat & co. are not offered; birth time is
        public static sbyte[] getcwd() => Utf(Environment.CurrentDirectory);
        public static int dup(int fd) => (int)U(C.dup(fd));
        public static int open0(long p, int f, int m) => (int)U(C.open(P(p), f, m));
        public static void close0(int fd) => U(C.close(fd));
        public static int read0(int fd, long b, int n) => (int)U(C.read(fd, P(b), n));
        public static int write0(int fd, long b, int n) => (int)U(C.write(fd, P(b), n));
        public static int access0(long p, int m) => C.access(P(p), m) == 0 ? 0 : Errno;
        public static void mkdir0(long p, int m) => U(C.mkdir(P(p), m));
        public static void rmdir0(long p) => U(C.rmdir(P(p)));
        public static void unlink0(long p) => U(C.unlink(P(p)));
        public static void rename0(long a, long b) => U(C.rename(P(a), P(b)));
        public static void link0(long a, long b) => U(C.link(P(a), P(b)));
        public static void symlink0(long a, long b) => U(C.symlink(P(a), P(b)));
        public static void chmod0(long p, int m) => U(C.chmod(P(p), m));
        public static void fchmod0(int fd, int m) => U(C.fchmod(fd, m));
        public static void chown0(long p, int u, int g) => U(C.chown(P(p), u, g));
        public static void fchown0(int fd, int u, int g) => U(C.fchown(fd, u, g));
        public static void lchown0(long p, int u, int g) => U(C.lchown(P(p), u, g));
        public static sbyte[] readlink0(long p) { var b = stackalloc byte[4097]; b[U(C.readlink(P(p), b, 4096))] = 0; return Bytes(b); }
        public static sbyte[] realpath0(long p) { var r = C.realpath(P(p), null); if (r == null) throw UnixEx(Errno); var b = Bytes(r); C.free(r); return b; }
        static void Fill(object a, St* s)
        {
            F<int>(a, "st_mode") = s->Mode; F<long>(a, "st_ino") = s->Ino; F<long>(a, "st_dev") = s->Dev; F<long>(a, "st_rdev") = s->RDev; F<int>(a, "st_nlink") = 1; F<int>(a, "st_uid") = (int)s->Uid; F<int>(a, "st_gid") = (int)s->Gid; F<long>(a, "st_size") = s->Size;
            F<long>(a, "st_atime_sec") = s->ATime; F<long>(a, "st_atime_nsec") = s->ATimeNs; F<long>(a, "st_mtime_sec") = s->MTime; F<long>(a, "st_mtime_nsec") = s->MTimeNs; F<long>(a, "st_ctime_sec") = s->CTime; F<long>(a, "st_ctime_nsec") = s->CTimeNs;
            bool bt = (s->Flags & 1) != 0; F<bool>(a, "birthtime_available") = bt; F<long>(a, "st_birthtime_sec") = s->BTime; F<long>(a, "st_birthtime_nsec") = s->BTimeNs;
        }
        public static int stat0(long p, object a) { St s; if (C.stat(P(p), &s) != 0) return Errno; Fill(a, &s); return 0; }
        public static void lstat0(long p, object a) { St s; U(C.lstat(P(p), &s)); Fill(a, &s); }
        public static void fstat0(int fd, object a) { St s; U(C.fstat(fd, &s)); Fill(a, &s); }
        public static void utimensat0(int d, long p, long a, long m, int f) { var t = stackalloc long[4] { a / 1000000000, a % 1000000000, m / 1000000000, m % 1000000000 }; U(C.utimensat(d, P(p), t, f)); }
        public static void futimens0(int fd, long a, long m) { var t = stackalloc long[4] { a / 1000000000, a % 1000000000, m / 1000000000, m % 1000000000 }; U(C.futimens(fd, t)); }
        // directory streams are .NET enumerations behind a number
        static readonly System.Collections.Concurrent.ConcurrentDictionary<long, IEnumerator<string>> Dirs = new(); static long _dn;
        public static long opendir0(long p)
        {
            var s = Encoding.UTF8.GetString((byte[])(Array)Bytes(P(p))); if (s.Length == 0) s = ".";
            if (!Directory.Exists(s)) throw UnixEx(File.Exists(s) ? 20 : 2);
            try { var l = new[] { ".", ".." }.Concat(new DirectoryInfo(s).EnumerateFileSystemInfos().Select(x => x.Name)).ToList(); long n = Interlocked.Increment(ref _dn); Dirs[n] = l.GetEnumerator(); return n; } catch (UnauthorizedAccessException) { throw UnixEx(13); }
        }
        public static sbyte[]? readdir0(long d) => Dirs[d].MoveNext() ? Utf(Dirs[d].Current) : null;
        public static void closedir(long d) => Dirs.TryRemove(d, out _);
        public static void statvfs0(long p, object a)
        {
            var d = new DriveInfo(Encoding.UTF8.GetString((byte[])(Array)Bytes(P(p)))); F<long>(a, "f_frsize") = 4096;
            try { F<long>(a, "f_blocks") = d.TotalSize / 4096; F<long>(a, "f_bfree") = d.TotalFreeSpace / 4096; F<long>(a, "f_bavail") = d.AvailableFreeSpace / 4096; } catch (IOException) { throw UnixEx(5); }
        }
        public static int fgetxattr0(int fd, long n, long v, int l) => throw UnixEx(95);
        public static int flistxattr(int fd, long l, int n) => throw UnixEx(95);
        public static sbyte[] strerror(int e) => Bytes(C.strerror(e));
        // struct passwd and struct group: name first, the number after two pointers (Linux and macOS)
        static sbyte[] Name(byte** e, int id) { lock (Dirs) return e == null || e[0] == null ? Utf(id.ToString()) : Bytes(e[0]); }
        static int Id(byte** e) { lock (Dirs) return e == null ? -1 : *(int*)(e + 2); }
        public static sbyte[] getpwuid(int u) => Name(C.getpwuid(u), u); public static sbyte[] getgrgid(int g) => Name(C.getgrgid(g), g);
        public static int getpwnam0(long n) => Id(C.getpwnam(P(n))); public static int getgrnam0(long n) => Id(C.getgrnam(P(n)));
    }
    static int Fd(object d) => F<int>(d, "fd");
    static nint Ioe(nint r) => r == -1 ? throw new java.io.IOException(Marshal.PtrToStringUTF8((nint)C.strerror(Errno))) : r;
    static nint Rd(nint r) => Ioe(r) == 0 ? -1 : r;   // IOStatus.EOF
    public static class sun_nio_ch_UnixFileDispatcherImpl
    {
        public static int read0(object d, long a, int n) => (int)Rd(C.read(Fd(d), P(a), n)); public static int pread0(object d, long a, int n, long o) => (int)Rd(C.pread(Fd(d), P(a), n, o));
        public static int write0(object d, long a, int n) => (int)Ioe(C.write(Fd(d), P(a), n)); public static int pwrite0(object d, long a, int n, long o) => (int)Ioe(C.pwrite(Fd(d), P(a), n, o));
        public static long readv0(object d, long a, int n) => Rd(C.readv(Fd(d), P(a), n)); public static long writev0(object d, long a, int n) => Ioe(C.writev(Fd(d), P(a), n));
        public static int force0(object d, bool m) => (int)Ioe(C.fsync(Fd(d))); public static long seek0(object d, long o) => o < 0 ? Ioe((nint)C.lseek(Fd(d), 0, 1)) : Ioe((nint)C.lseek(Fd(d), o, 0));
        public static int truncate0(object d, long n) => (int)Ioe(C.ftruncate(Fd(d), n)); public static long size0(object d) { St s; Ioe(C.fstat(Fd(d), &s)); return s.Size; }
        public static int available0(object d) { St s; Ioe(C.fstat(Fd(d), &s)); return (int)Math.Clamp(s.Size - C.lseek(Fd(d), 0, 1), 0, int.MaxValue); }
        public static bool isOther0(object d) { St s; Ioe(C.fstat(Fd(d), &s)); return (s.Mode & 0xF000) is not (0x8000 or 0x4000); }
        public static int lock0(object d, bool b, long p, long n, bool s) => 0; public static void release0(object d, long p, long n) { }
        public static void closeIntFD(int fd) => C.close(fd); public static long allocationGranularity0() => Environment.SystemPageSize; public static int setDirect0(object d) => -1;
    }
    public static class sun_nio_ch_FileDispatcherImpl { public static void init0() { } public static long transferTo0(object a, long p, long n, object b, bool ap) => -4; public static long transferFrom0(object a, object b, long p, long n, bool ap) => -4; }
    public static class sun_nio_ch_UnixDispatcher { public static void init() { } public static void close0(object d) { int f = Fd(d); if (f != -1) { F<int>(d, "fd") = -1; Ioe(C.close(f)); } } public static void preClose0(object d) { int f = Fd(d); if (f >= 0) PreClose(f); } }
    public static class sun_nio_ch_NativeThread { public static void init() { } public static bool supportPendingSignals0() => false; public static long current0() => 1; public static void signal0(long t) { } }
    public static class sun_nio_ch_IOUtil
    {
        public static int fdVal(object d) => Fd(d); public static void setfdVal(object d, int v) => F<int>(d, "fd") = v; public static int fdLimit() => 1 << 20; public static int iovMax() => 1024; public static long writevMax() => int.MaxValue;
        public static bool randomBytes(sbyte[] b) { System.Security.Cryptography.RandomNumberGenerator.Fill((byte[])(Array)b); return true; } public static void configureBlocking(object d, bool b) => Blocking(Fd(d), b); public static void initIDs() { }
        public static long makePipe(bool blocking) => Pipe(blocking); public static int write1(int fd, sbyte b) => (int)Io(C.write(fd, (byte*)&b, 1), false);
        public static bool drain(int fd) { var b = stackalloc byte[128]; bool any = false; while (true) { var n = C.read(fd, b, 128); if (n > 0) any = true; if (n < 128) return any; } }
        public static int drain1(int fd) { byte b; var n = C.read(fd, &b, 1); return n >= 0 ? (int)n : Errno == EAGAIN ? 0 : Errno == EINTR ? INTERRUPTED : throw new java.io.IOException(Err(Errno)); }
    }
    public static class sun_nio_ch_FileKey { public static void init(object k, object fd, long[] st) { St s; Ioe(C.fstat(Fd(fd), &s)); st[0] = s.Dev; st[1] = s.Ino; } }

    // ------------------------------------------------------------------ java.net name service (sockets: NativesNet.cs)
    public static class java_net_InetAddress { public static void init() { } public static bool isIPv4Available() => true; public static bool isIPv6Supported() => false; }
    public static class java_net_Inet4Address { public static void init() { } }
    public static class java_net_Inet6Address { public static void init() { } }
    public static class java_net_Inet4AddressImpl
    {
        public static string getLocalHostName(object o) => Environment.MachineName;
        public static object[] lookupAllHostAddr(object o, string host)
        {
            var ia = Rt.Refl.forName("java.net.InetAddress", true); System.Net.IPAddress[] l;
            try { l = System.Net.Dns.GetHostAddresses(host, System.Net.Sockets.AddressFamily.InterNetwork); } catch (System.Net.Sockets.SocketException) { l = Array.Empty<System.Net.IPAddress>(); }
            if (l.Length == 0) throw (java.lang.Throwable)Activator.CreateInstance(Rt.Refl.forName("java.net.UnknownHostException", true), host + ": Name or service not known")!;
            var mk = ia.GetMethod("getByAddress", new[] { typeof(string), typeof(sbyte[]) })!; var r = (object[])Array.CreateInstance(ia, l.Length);
            for (int i = 0; i < r.Length; i++) r[i] = mk.Invoke(null, new object[] { host, Rt.SB(l[i].GetAddressBytes())! })!;
            return r;
        }
        public static string getHostByAddr(object o, sbyte[] a) => System.Net.Dns.GetHostEntry(new System.Net.IPAddress((byte[])(Array)a)).HostName;
        public static bool isReachable0(object o, sbyte[] a, int t, sbyte[]? i, int ttl) => false;
    }
}
