// Native methods behind java.net and java.nio.channels sockets (full JDK mode, Linux) on libc. IPv4 only: the JDK is told that the
// machine has no IPv6, as with -Djava.net.preferIPv4Stack=true.
using System.Runtime.InteropServices;

namespace J2Net;

public static unsafe partial class Natives
{
    static class Sock
    {
        const string L = "libc";
        [DllImport(L, SetLastError = true)] public static extern int socket(int d, int t, int p);
        [DllImport(L, SetLastError = true)] public static extern int bind(int fd, byte* a, int n);
        [DllImport(L, SetLastError = true)] public static extern int listen(int fd, int n);
        [DllImport(L, SetLastError = true)] public static extern int connect(int fd, byte* a, int n);
        [DllImport(L, SetLastError = true)] public static extern int accept4(int fd, byte* a, int* n, int f);
        [DllImport(L, SetLastError = true)] public static extern int shutdown(int fd, int how);
        [DllImport(L, SetLastError = true)] public static extern int getsockname(int fd, byte* a, int* n);
        [DllImport(L, SetLastError = true)] public static extern int getpeername(int fd, byte* a, int* n);
        [DllImport(L, SetLastError = true)] public static extern int getsockopt(int fd, int l, int o, void* v, int* n);
        [DllImport(L, SetLastError = true)] public static extern int setsockopt(int fd, int l, int o, void* v, int n);
        [DllImport(L, SetLastError = true)] public static extern int poll(PollFd* f, nint n, int ms);
        [DllImport(L, SetLastError = true)] public static extern int fcntl(int fd, int c, int a);
        [DllImport(L, SetLastError = true)] public static extern int ioctl(int fd, nint r, int* v);
        [DllImport(L, SetLastError = true)] public static extern nint send(int fd, byte* b, nint n, int f);
        [DllImport(L, SetLastError = true)] public static extern nint recv(int fd, byte* b, nint n, int f);
        [DllImport(L, SetLastError = true)] public static extern nint sendto(int fd, byte* b, nint n, int f, byte* a, int al);
        [DllImport(L, SetLastError = true)] public static extern nint recvfrom(int fd, byte* b, nint n, int f, byte* a, int* al);
        [DllImport(L, SetLastError = true)] public static extern int pipe2(int* p, int f);
        [DllImport(L, SetLastError = true)] public static extern int dup3(int a, int b, int f);
        [DllImport(L, SetLastError = true)] public static extern int socketpair(int d, int t, int p, int* v);
        [DllImport(L, SetLastError = true)] public static extern int epoll_create1(int f);
        [DllImport(L, SetLastError = true)] public static extern int epoll_ctl(int e, int op, int fd, byte* ev);
        [DllImport(L, SetLastError = true)] public static extern int epoll_wait(int e, byte* ev, int n, int ms);
        [DllImport(L, SetLastError = true)] public static extern int eventfd(uint v, int f);
    }
    [StructLayout(LayoutKind.Sequential)] struct PollFd { public int Fd; public short Events, Revents; }

    const int EINTR = 4, EAGAIN = 11, EINPROGRESS = 115, NONBLOCK = 0x800, CLOEXEC = 0x80000;
    const int EOF_ = -1, UNAVAILABLE = -2, INTERRUPTED = -3;   // sun.nio.ch.IOStatus

    static java.lang.Throwable New(string cls, string? msg) => (java.lang.Throwable)Activator.CreateInstance(Rt.Refl.forName(cls, true), msg)!;
    static string Err(int e) => Marshal.PtrToStringUTF8((nint)C.strerror(e))!;
    /// the java.net exception for an errno
    static java.lang.Throwable NetEx(int e) => New(e switch
    {
        111 or 110 or 103 => "java.net.ConnectException", 113 => "java.net.NoRouteToHostException", 98 or 99 or 13 or 1 => "java.net.BindException",
        71 => "java.net.ProtocolException", _ => "java.net.SocketException",
    }, Err(e));
    static int N(int r) => r == -1 ? throw NetEx(Errno) : r;
    /// result of a transfer: bytes, or IOStatus for "would block" and "interrupted"
    static nint Io(nint r, bool read)
    {
        if (r > 0) return r;
        if (r == 0) return read ? EOF_ : 0;
        int e = Errno; if (e == EAGAIN) return UNAVAILABLE; if (e == EINTR) return INTERRUPTED;
        if (read && e == 104) throw New("sun.net.ConnectionResetException", "Connection reset");
        throw new java.io.IOException(Err(e));
    }

    static void PutAddress(byte* a, sbyte[] ip, int port) { new Span<byte>(a, 16).Clear(); *(short*)a = 2; a[2] = (byte)(port >> 8); a[3] = (byte)port; for (int i = 0; i < 4; i++) a[4 + i] = (byte)ip[ip.Length - 4 + i]; }
    static int PortOf(byte* a) => a[2] << 8 | a[3];
    static System.Reflection.MethodInfo? _mkAddr, _getAddr;
    static object AddressOf(byte* a) => (_mkAddr ??= Rt.Refl.forName("java.net.InetAddress", true).GetMethod("getByAddress", new[] { typeof(sbyte[]) })!).Invoke(null, new object[] { new[] { (sbyte)a[4], (sbyte)a[5], (sbyte)a[6], (sbyte)a[7] } })!;
    static sbyte[] IpOf(object ia) => (sbyte[])(_getAddr ??= Rt.Refl.forName("java.net.InetAddress", true).GetMethod("getAddress", Type.EmptyTypes)!).Invoke(ia, null)!;

    public static class sun_nio_ch_Net
    {
        public static void initIDs() { }
        public static bool isIPv6Available0() => false; public static bool isReusePortAvailable0() => true; public static int isExclusiveBindAvailable() => -1;
        public static bool shouldShutdownWriteBeforeClose0() => false; public static bool shouldSetBothIPv4AndIPv6Options0() => true;
        public static bool canIPv6SocketJoinIPv4Group0() => true; public static bool canJoin6WithIPv4Group0() => false; public static bool canUseIPv6OptionsWithIPv4LocalAddress0() => true;
        public static short pollinValue() => 1; public static short polloutValue() => 4; public static short pollerrValue() => 8; public static short pollhupValue() => 16; public static short pollnvalValue() => 32; public static short pollconnValue() => 4;

        public static int socket0(bool preferIPv6, bool stream, bool reuse, bool fastLoopback)
        {
            int fd = N(Sock.socket(2, (stream ? 1 : 2) | CLOEXEC, 0)), one = 1;
            if (reuse) N(Sock.setsockopt(fd, 1, 2, &one, 4));
            return fd;
        }
        public static void bind0(object d, bool preferIPv6, bool exclusive, object addr, int port) { var a = stackalloc byte[16]; PutAddress(a, IpOf(addr), port); N(Sock.bind(Fd(d), a, 16)); }
        public static void listen(object d, int backlog) => N(Sock.listen(Fd(d), backlog));
        public static int connect0(bool preferIPv6, object d, object remote, int port)
        {
            var a = stackalloc byte[16]; PutAddress(a, IpOf(remote), port);
            if (Sock.connect(Fd(d), a, 16) == 0) return 1;
            int e = Errno; return e == EINPROGRESS || e == EAGAIN ? UNAVAILABLE : e == EINTR ? INTERRUPTED : throw NetEx(e);
        }
        public static int accept(object d, object nd, object isaa)
        {
            var a = stackalloc byte[128]; int n = 128, fd;
            while (true)
            {
                fd = Sock.accept4(Fd(d), a, &n, CLOEXEC); if (fd >= 0) break;
                int e = Errno; if (e == 103) continue;   // ECONNABORTED: the peer gave up, wait for the next one
                return e == EAGAIN ? UNAVAILABLE : e == EINTR ? INTERRUPTED : throw NetEx(e);
            }
            F<int>(nd, "fd") = fd; ((object[])isaa)[0] = Activator.CreateInstance(Rt.Refl.forName("java.net.InetSocketAddress", true), AddressOf(a), PortOf(a))!;
            return 1;
        }
        public static void shutdown(object d, int how) { if (Sock.shutdown(Fd(d), how) != 0 && Errno != 107) throw NetEx(Errno); }
        public static int localPort(object d) { var a = stackalloc byte[128]; int n = 128; N(Sock.getsockname(Fd(d), a, &n)); return PortOf(a); }
        public static object localInetAddress(object d) { var a = stackalloc byte[128]; int n = 128; N(Sock.getsockname(Fd(d), a, &n)); return AddressOf(a); }
        public static int remotePort(object d) { var a = stackalloc byte[128]; int n = 128; N(Sock.getpeername(Fd(d), a, &n)); return PortOf(a); }
        public static object remoteInetAddress(object d) { var a = stackalloc byte[128]; int n = 128; N(Sock.getpeername(Fd(d), a, &n)); return AddressOf(a); }

        const int SOL = 1, LINGER = 13, SNDBUF = 7, RCVBUF = 8;
        public static int getIntOption0(object d, bool convert, int level, int opt)
        {
            var v = stackalloc int[2]; v[0] = v[1] = 0; int n = level == SOL && opt == LINGER ? 8 : 4;
            N(Sock.getsockopt(Fd(d), level, opt, v, &n));
            if (level == SOL && opt == LINGER) return v[0] != 0 ? v[1] : -1;
            if (n == 1) return *(byte*)v;
            return convert && level == SOL && opt is SNDBUF or RCVBUF ? v[0] / 2 : v[0];   // Linux reports twice the requested size
        }
        public static void setIntOption0(object d, bool convert, int level, int opt, int arg, bool ipv6)
        {
            var v = stackalloc int[2]; int n = 4; v[0] = arg;
            if (level == SOL && opt == LINGER) { n = 8; v[0] = arg >= 0 ? 1 : 0; v[1] = Math.Max(arg, 0); }
            else if (convert && level == SOL && opt == RCVBUF && arg < 1024) v[0] = 1024;
            N(Sock.setsockopt(Fd(d), level, opt, v, n));
        }

        public static int poll(object d, int events, long timeout)
        {
            PollFd p; p.Fd = Fd(d); p.Events = (short)events; p.Revents = 0;
            int r = Sock.poll(&p, 1, timeout < -1 ? -1 : (int)Math.Min(timeout, int.MaxValue));
            return r >= 0 ? p.Revents : Errno == EINTR ? 0 : throw new java.io.IOException(Err(Errno));
        }
        public static bool pollConnect(object d, long timeout)
        {
            PollFd p; p.Fd = Fd(d); p.Events = 4; p.Revents = 0;
            int r = Sock.poll(&p, 1, timeout < -1 ? -1 : (int)Math.Min(timeout, int.MaxValue));
            if (r < 0) return Errno == EINTR ? false : throw new java.io.IOException(Err(Errno));
            if (r == 0) return false;
            int e = 0, n = 4; N(Sock.getsockopt(p.Fd, SOL, 4, &e, &n));
            return e == 0 ? true : throw NetEx(e);
        }
        public static int available(object d) { int n = 0; N(Sock.ioctl(Fd(d), 0x541B, &n)); return n; }
        public static int sendOOB(object d, sbyte b) => (int)Io(Sock.send(Fd(d), (byte*)&b, 1, 0x4001), false);
        public static bool discardOOB(object d) => false;

        // struct ip_mreqn: group, local address, interface index (network byte order addresses)
        static int Group(object d, int opt, int group, int itf, int source)
        {
            var m = stackalloc int[3]; m[0] = System.Net.IPAddress.HostToNetworkOrder(group); m[1] = System.Net.IPAddress.HostToNetworkOrder(itf); m[2] = source == 0 ? 0 : System.Net.IPAddress.HostToNetworkOrder(source);
            if (Sock.setsockopt(Fd(d), 0, opt, m, source == 0 ? 8 : 12) == 0) return 0;
            return Errno == 92 ? UNAVAILABLE : throw NetEx(Errno);
        }
        public static int joinOrDrop4(bool join, object d, int group, int itf, int source) => source == 0 ? Group(d, join ? 35 : 36, group, itf, 0) : Group(d, join ? 39 : 40, group, itf, source);
        public static int blockOrUnblock4(bool block, object d, int group, int itf, int source) => Group(d, block ? 38 : 37, group, itf, source);
        public static void setInterface4(object d, int itf) { int v = System.Net.IPAddress.HostToNetworkOrder(itf); N(Sock.setsockopt(Fd(d), 0, 32, &v, 4)); }
        public static int getInterface4(object d) { int v = 0, n = 4; N(Sock.getsockopt(Fd(d), 0, 32, &v, &n)); return System.Net.IPAddress.NetworkToHostOrder(v); }
    }

    public static class sun_nio_ch_SocketDispatcher
    {
        // read/write, not recv/send: pipe channels come here too. .NET ignores SIGPIPE.
        public static int read0(object d, long a, int n) => (int)Io(C.read(Fd(d), P(a), n), true);
        public static long readv0(object d, long a, int n) => Io(C.readv(Fd(d), P(a), n), true);
        public static int write0(object d, long a, int n) => (int)Io(C.write(Fd(d), P(a), n), false);
        public static long writev0(object d, long a, int n) => Io(C.writev(Fd(d), P(a), n), false);
    }
    public static class sun_nio_ch_DatagramDispatcher
    {
        static nint Dg(nint r) { if (r >= 0) return r; int e = Errno; return e == EAGAIN ? UNAVAILABLE : e == EINTR ? INTERRUPTED : throw (e == 111 ? New("java.net.PortUnreachableException", null) : NetEx(e)); }
        public static int read0(object d, long a, int n) => (int)Dg(Sock.recv(Fd(d), P(a), n, 0));
        public static long readv0(object d, long a, int n) => Dg(C.readv(Fd(d), P(a), n));
        public static int write0(object d, long a, int n) => (int)Dg(Sock.send(Fd(d), P(a), n, 0x4000));
        public static long writev0(object d, long a, int n) => Dg(C.writev(Fd(d), P(a), n));
        public static void dup0(object a, object b) => Ioe(Sock.dup3(Fd(a), Fd(b), CLOEXEC));
        internal static int Result(nint r) => (int)Dg(r);
    }
    public static class sun_nio_ch_DatagramChannelImpl
    {
        public static void disconnect0(object d, bool ipv6) { var a = stackalloc byte[16]; new Span<byte>(a, 16).Clear(); if (Sock.connect(Fd(d), a, 16) != 0 && Errno != 97) throw NetEx(Errno); }
        public static int receive0(object d, long buf, int len, long sender, bool connected)
        {
            while (true)
            {
                int n = 16; var r = Sock.recvfrom(Fd(d), P(buf), Math.Min(len, 65536), 0x20, P(sender), &n);   // MSG_TRUNC: the rest of a long packet is dropped
                if (r < 0 && Errno == 111 && !connected) continue;   // an ICMP answer to an earlier packet
                return Math.Min(sun_nio_ch_DatagramDispatcher.Result(r), len);
            }
        }
        public static int send0(object d, long buf, int len, long target, int tlen) => sun_nio_ch_DatagramDispatcher.Result(Sock.sendto(Fd(d), P(buf), len, 0x4000, P(target), tlen));
    }
    public static class sun_nio_ch_UnixAsynchronousSocketChannelImpl { public static void checkConnect(int fd) { int e = 0, n = 4; N(Sock.getsockopt(fd, 1, 4, &e, &n)); if (e != 0) throw NetEx(e); } }
    public static class sun_nio_ch_NativeSocketAddress
    {
        public static int AFINET() => 2; public static int AFINET6() => 10; public static int sizeofSockAddr4() => 16; public static int sizeofSockAddr6() => 28; public static int sizeofFamily() => 2; public static int offsetFamily() => 0;
        public static int offsetSin4Port() => 2; public static int offsetSin4Addr() => 4; public static int offsetSin6Port() => 2; public static int offsetSin6Addr() => 8; public static int offsetSin6ScopeId() => 24; public static int offsetSin6FlowInfo() => 4;
    }

    public static class sun_nio_ch_EPoll
    {
        static readonly bool Packed = RuntimeInformation.ProcessArchitecture == Architecture.X64;   // struct epoll_event
        public static int eventSize() => Packed ? 12 : 16; public static int eventsOffset() => 0; public static int dataOffset() => Packed ? 4 : 8;
        public static int create() => (int)Ioe(Sock.epoll_create1(CLOEXEC));
        public static int ctl(int e, int op, int fd, int events) { var v = stackalloc byte[16]; new Span<byte>(v, 16).Clear(); *(int*)v = events; *(int*)(v + dataOffset()) = fd; return Sock.epoll_ctl(e, op, fd, v) == 0 ? 0 : Errno; }
        public static int wait(int e, long events, int n, int timeout) { int r = Sock.epoll_wait(e, P(events), n, timeout); return r >= 0 ? r : Errno == EINTR ? INTERRUPTED : throw new java.io.IOException(Err(Errno)); }
    }
    public static class sun_nio_ch_EventFD
    {
        public static int eventfd0() => (int)Ioe(Sock.eventfd(0, 0)); public static int set0(int fd) { long one = 1; return (int)Io(C.write(fd, (byte*)&one, 8), false); }
    }
    public static class sun_nio_ch_PollSelectorImpl { public static int poll(long a, int n, int timeout) { int r = Sock.poll((PollFd*)a, n, timeout); return r >= 0 ? r : Errno == EINTR ? INTERRUPTED : throw new java.io.IOException(Err(Errno)); } }

    static void Blocking(int fd, bool on) { int f = (int)Ioe(Sock.fcntl(fd, 3, 0)), g = on ? f & ~NONBLOCK : f | NONBLOCK; if (f != g) Ioe(Sock.fcntl(fd, 4, g)); }
    static long Pipe(bool blocking) { var p = stackalloc int[2]; Ioe(Sock.pipe2(p, CLOEXEC | (blocking ? 0 : NONBLOCK))); return (long)p[0] << 32 | (uint)p[1]; }

    // closing a socket that another thread is blocked in: the connection is shut down (this wakes the thread), then the descriptor is
    // pointed at a dead socket until the last user is gone, so that its number cannot be reused too early
    static int _dead = -1;
    static void PreClose(int fd)
    {
        if (_dead < 0) { var p = stackalloc int[2]; if (Sock.socketpair(1, 1 | CLOEXEC, 0, p) == 0) { C.close(p[1]); _dead = p[0]; } }
        int t = 0, n = 4; if (Sock.getsockopt(fd, 1, 3, &t, &n) == 0) Sock.shutdown(fd, 2);
        if (_dead >= 0) Sock.dup3(_dead, fd, CLOEXEC);
    }

    public static class java_net_NetworkInterface
    {
        static Type T => Rt.Refl.forName("java.net.NetworkInterface", true);
        static object Make(System.Net.NetworkInformation.NetworkInterface i)
        {
            var o = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T);
            var ips = i.GetIPProperties().UnicastAddresses.Where(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).ToList();
            var ia = Rt.Refl.forName("java.net.InetAddress", true); var ba = Rt.Refl.forName("java.net.InterfaceAddress", true);
            var addrs = Array.CreateInstance(ia, ips.Count); var binds = Array.CreateInstance(ba, ips.Count); var a = stackalloc byte[16];
            for (int k = 0; k < ips.Count; k++)
            {
                PutAddress(a, Rt.SB(ips[k].Address.GetAddressBytes())!, 0); var ad = AddressOf(a); addrs.SetValue(ad, k);
                var b = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(ba); F<object?>(b, "address") = ad; F<short>(b, "maskLength") = (short)ips[k].PrefixLength; binds.SetValue(b, k);
            }
            F<object?>(o, "name") = i.Name; F<object?>(o, "displayName") = i.Name; F<int>(o, "index") = Index(i); F<object?>(o, "addrs") = addrs; F<object?>(o, "bindings") = binds; F<object?>(o, "childs") = Array.CreateInstance(T, 0);
            return o;
        }
        static int Index(System.Net.NetworkInformation.NetworkInterface i) { try { return i.GetIPProperties().GetIPv4Properties().Index; } catch (Exception) { return 0; } }
        static System.Net.NetworkInformation.NetworkInterface[] All() => System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
        static System.Net.NetworkInformation.NetworkInterface? By(string n) => All().FirstOrDefault(i => i.Name == n);
        static object? First(Func<System.Net.NetworkInformation.NetworkInterface, bool> f) => All().FirstOrDefault(f) is { } i ? Make(i) : null;
        static bool Has(System.Net.NetworkInformation.NetworkInterface i, object ia) { var b = (byte[])(Array)IpOf(ia); return i.GetIPProperties().UnicastAddresses.Any(u => u.Address.GetAddressBytes().AsSpan().SequenceEqual(b)); }
        public static void init() { }
        public static object[]? getAll() { var l = All(); if (l.Length == 0) return null; var r = (object[])Array.CreateInstance(T, l.Length); for (int i = 0; i < l.Length; i++) r[i] = Make(l[i]); return r; }
        public static object? getByName0(string n) => First(i => i.Name == n); public static object? getByIndex0(int n) => First(i => Index(i) == n); public static object? getByInetAddress0(object a) => First(i => Has(i, a));
        public static bool boundInetAddress0(object a) => All().Any(i => Has(i, a));
        public static bool isUp0(string n, int x) => By(n) is { } i && (i.OperationalStatus is System.Net.NetworkInformation.OperationalStatus.Up || i.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback);
        public static bool isLoopback0(string n, int x) => By(n)?.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback;
        public static bool supportsMulticast0(string n, int x) => By(n)?.SupportsMulticast ?? false; public static bool isP2P0(string n, int x) => By(n)?.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ppp;
        public static sbyte[]? getMacAddr0(sbyte[] a, string n, int x) => By(n)?.GetPhysicalAddress().GetAddressBytes() is { Length: > 0 } b && b.Any(v => v != 0) ? Rt.SB(b) : null;
        public static int getMTU0(string n, int x) { try { return By(n)?.GetIPProperties().GetIPv4Properties().Mtu ?? 0; } catch (Exception) { return 0; } }
    }
    public static class sun_net_spi_DefaultProxySelector { public static bool init() => false; public static object[]? getSystemProxies(object o, string p, string h) => null; }
    public static class sun_net_PortConfig
    {
        static int Range(int k) { try { return int.Parse(File.ReadAllText("/proc/sys/net/ipv4/ip_local_port_range").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[k]); } catch (Exception) { return -1; } }
        public static int getLower0() => Range(0); public static int getUpper0() => Range(1);
    }
    public static class sun_net_dns_ResolverConfigurationImpl { public static string fallbackDomain0() => ""; }
    public static class sun_nio_ch_UnixDomainSockets { public static bool init() => false; }   // not offered
    public static class jdk_net_LinuxSocketOptions
    {
        static int Get(int fd, int o) { int v = 0, n = 4; N(Sock.getsockopt(fd, 6, o, &v, &n)); return v; }
        static void Set(int fd, int o, int v) => N(Sock.setsockopt(fd, 6, o, &v, 4));
        public static bool keepAliveOptionsSupported0() => true; public static bool quickAckSupported0() => true; public static bool incomingNapiIdSupported0() => false;
        public static void setTcpKeepAliveProbes0(int fd, int v) => Set(fd, 6, v); public static void setTcpKeepAliveTime0(int fd, int v) => Set(fd, 4, v); public static void setTcpKeepAliveIntvl0(int fd, int v) => Set(fd, 5, v);
        public static int getTcpKeepAliveProbes0(int fd) => Get(fd, 6); public static int getTcpKeepAliveTime0(int fd) => Get(fd, 4); public static int getTcpKeepAliveIntvl0(int fd) => Get(fd, 5);
        public static void setQuickAck0(int fd, bool v) => Set(fd, 12, v ? 1 : 0); public static bool getQuickAck0(int fd) => Get(fd, 12) != 0;
        public static void setIpDontFragment0(int fd, bool v, bool ipv6) { int x = v ? 2 : 0; N(Sock.setsockopt(fd, 0, 10, &x, 4)); }
        public static bool getIpDontFragment0(int fd, bool ipv6) { int v = 0, n = 4; N(Sock.getsockopt(fd, 0, 10, &v, &n)); return v == 2; }
    }
}
