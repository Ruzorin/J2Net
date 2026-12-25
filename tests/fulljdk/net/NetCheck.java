import java.io.*;
import java.net.*;
import java.net.http.*;
import java.nio.*;
import java.nio.channels.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.*;
import javax.net.ssl.*;

/** Sockets, channels, HTTP and TLS over loopback. "server <portfile>" and "client <portfile>" are the two halves of a run across two
 *  processes (JVM and j2net, both directions); "local" runs probes inside one process. Output holds no ports or times. */
public class NetCheck {
    static final Object OUT = new Object();
    static void p(String s) { synchronized (OUT) { System.out.println(s); } }
    interface Probe { Object run() throws Exception; }
    static void t(String name, Probe f) { String r; try { r = String.valueOf(f.run()); } catch (Throwable e) { r = "! " + e.getClass().getName() + ": " + e.getMessage(); } p(name + " = " + r); }
    static final InetAddress LO = InetAddress.getLoopbackAddress();
    static byte[] data(int n, long seed) { var b = new byte[n]; new Random(seed).nextBytes(b); return b; }
    static int sum(byte[] b) { return Arrays.hashCode(b); }

    // ---------------------------------------------------------------- the server half: one port per service
    static void echo(Socket s) { try (s) { var in = new DataInputStream(new BufferedInputStream(s.getInputStream())); var out = new DataOutputStream(new BufferedOutputStream(s.getOutputStream()));
        while (true) { int n; try { n = in.readInt(); } catch (EOFException e) { break; } var b = in.readNBytes(n); for (int i = 0; i < b.length; i++) b[i] ^= 0x55; out.writeInt(n); out.write(b); out.flush(); } } catch (IOException e) { p("echo " + e); } }
    static SSLContext tls(File store) throws Exception {
        var ks = java.security.KeyStore.getInstance("PKCS12"); try (var in = new FileInputStream(store)) { ks.load(in, "secret".toCharArray()); }
        var kmf = KeyManagerFactory.getInstance("PKIX"); kmf.init(ks, "secret".toCharArray()); var tmf = TrustManagerFactory.getInstance("PKIX"); tmf.init(ks);
        var c = SSLContext.getInstance("TLS"); c.init(kmf.getKeyManagers(), tmf.getTrustManagers(), null); return c;
    }
    static void http(com.sun.net.httpserver.HttpServer h) {
        h.createContext("/hello", x -> { var b = ("hello " + x.getRequestURI().getQuery() + " " + x.getRequestHeaders().getFirst("X-Test")).getBytes(); x.getResponseHeaders().add("X-Reply", "yes"); x.sendResponseHeaders(200, b.length); x.getResponseBody().write(b); x.close(); });
        h.createContext("/post", x -> { var in = x.getRequestBody().readAllBytes(); var b = (x.getRequestMethod() + " " + in.length + " " + sum(in)).getBytes(); x.sendResponseHeaders(201, 0); x.getResponseBody().write(b); x.close(); });
        h.createContext("/go", x -> { x.getResponseHeaders().add("Location", "/hello?moved"); x.sendResponseHeaders(302, -1); x.close(); });
        h.setExecutor(Executors.newCachedThreadPool(r -> { var th = new Thread(r); th.setDaemon(true); return th; }));
        h.start();
    }
    static void selectorEcho(ServerSocketChannel ssc) throws IOException {
        var sel = Selector.open(); ssc.configureBlocking(false); ssc.register(sel, SelectionKey.OP_ACCEPT);
        while (true) {
            sel.select(); var it = sel.selectedKeys().iterator();
            while (it.hasNext()) {
                var k = it.next(); it.remove();
                if (k.isAcceptable()) { var c = ssc.accept(); if (c != null) { c.configureBlocking(false); c.register(sel, SelectionKey.OP_READ, ByteBuffer.allocate(4096)); } }
                else if (k.isReadable()) { var c = (SocketChannel) k.channel(); var b = (ByteBuffer) k.attachment(); int n = c.read(b); if (n < 0) { c.close(); continue; } b.flip(); for (int i = 0; i < b.limit(); i++) b.put(i, (byte) Character.toUpperCase((char) b.get(i))); while (b.hasRemaining()) c.write(b); b.clear(); }
            }
        }
    }
    static void daemon(Probe f) { var th = new Thread(() -> { try { f.run(); } catch (Throwable e) { p("server " + e); } }); th.setDaemon(true); th.start(); }
    static int[] serve(File store) throws Exception {
        var ss = new ServerSocket(0, 50, LO); daemon(() -> { while (true) { var s = ss.accept(); new Thread(() -> echo(s)).start(); } });
        var ssc = ServerSocketChannel.open().bind(new InetSocketAddress(LO, 0)); daemon(() -> { selectorEcho(ssc); return 0; });
        var ds = new DatagramSocket(new InetSocketAddress(LO, 0)); daemon(() -> { while (true) { var q = new DatagramPacket(new byte[2000], 2000); ds.receive(q); ds.send(new DatagramPacket(q.getData(), q.getLength(), q.getSocketAddress())); } });
        var h = com.sun.net.httpserver.HttpServer.create(new InetSocketAddress(LO, 0), 0); http(h);
        var hs = com.sun.net.httpserver.HttpsServer.create(new InetSocketAddress(LO, 0), 0); hs.setHttpsConfigurator(new com.sun.net.httpserver.HttpsConfigurator(tls(store))); http(hs);
        var ts = (SSLServerSocket) tls(store).getServerSocketFactory().createServerSocket(0, 50, LO); daemon(() -> { while (true) { var s = ts.accept(); new Thread(() -> echo(s)).start(); } });
        return new int[] { ss.getLocalPort(), ((InetSocketAddress) ssc.getLocalAddress()).getPort(), ds.getLocalPort(), h.getAddress().getPort(), hs.getAddress().getPort(), ts.getLocalPort() };
    }
    static String roundTrips(Socket s, long seed) throws IOException {
        try (s) { s.setSoTimeout(20000); var out = new DataOutputStream(new BufferedOutputStream(s.getOutputStream())); var in = new DataInputStream(new BufferedInputStream(s.getInputStream())); int h = 0;
            for (int n : new int[] { 0, 1, 100, 5000, 200000 }) { var b = data(n, seed + n); out.writeInt(n); out.write(b); out.flush(); var r = in.readNBytes(in.readInt()); for (int i = 0; i < n; i++) if ((r[i] ^ 0x55) != b[i]) return "wrong at " + i; h = h * 31 + sum(r); }
            return "ok " + h; }
    }
    static void client(int[] port, File store) throws Exception {
        t("tcp", () -> roundTrips(new Socket(LO, port[0]), 1));
        t("tcp parallel", () -> { var ex = Executors.newFixedThreadPool(8); var l = new ArrayList<Future<String>>(); for (int i = 0; i < 8; i++) { int k = i; l.add(ex.submit(() -> roundTrips(new Socket(LO, port[0]), k))); } var sb = new StringBuilder(); for (var f : l) sb.append(f.get()).append(' '); ex.shutdown(); return sb; });
        t("channel to selector", () -> { try (var c = SocketChannel.open(new InetSocketAddress(LO, port[1]))) { c.write(ByteBuffer.wrap("hello selector".getBytes())); var b = ByteBuffer.allocate(14); while (b.hasRemaining() && c.read(b) >= 0) { } return new String(b.array()); } });
        t("non-blocking client", () -> { try (var sel = Selector.open(); var c = SocketChannel.open()) { c.configureBlocking(false); boolean now = c.connect(new InetSocketAddress(LO, port[1])); c.register(sel, now ? SelectionKey.OP_WRITE : SelectionKey.OP_CONNECT); var in = ByteBuffer.allocate(64); var log = new StringBuilder();
            while (in.position() < 9) { sel.select(5000); for (var k : sel.selectedKeys()) { if (k.isConnectable()) { c.finishConnect(); k.interestOps(SelectionKey.OP_WRITE); } else if (k.isWritable()) { c.write(ByteBuffer.wrap("nonblock!".getBytes())); k.interestOps(SelectionKey.OP_READ); } else if (k.isReadable()) c.read(in); } sel.selectedKeys().clear(); }
            return log + new String(in.array(), 0, in.position()); } });
        t("udp", () -> { try (var s = new DatagramSocket()) { s.setSoTimeout(5000); var b = data(1200, 7); s.send(new DatagramPacket(b, b.length, LO, port[2])); var r = new DatagramPacket(new byte[2000], 2000); s.receive(r); return r.getLength() + " " + (sum(Arrays.copyOf(r.getData(), r.getLength())) == sum(b)) + " " + (r.getPort() == port[2]) + " " + r.getAddress(); } });
        t("udp channel", () -> { try (var c = DatagramChannel.open()) { c.connect(new InetSocketAddress(LO, port[2])); c.write(ByteBuffer.wrap("dgram".getBytes())); var b = ByteBuffer.allocate(100); int n = c.read(b); return n + new String(b.array(), 0, n); } });
        t("HttpURLConnection", () -> { var c = (HttpURLConnection) URI.create("http://127.0.0.1:" + port[3] + "/hello?a=1").toURL().openConnection(); c.setRequestProperty("X-Test", "t1"); return c.getResponseCode() + " " + c.getHeaderField("X-Reply") + " " + new String(c.getInputStream().readAllBytes()); });
        t("HttpURLConnection post", () -> { var c = (HttpURLConnection) URI.create("http://127.0.0.1:" + port[3] + "/post").toURL().openConnection(); c.setDoOutput(true); c.getOutputStream().write(data(30000, 3)); return c.getResponseCode() + " " + new String(c.getInputStream().readAllBytes()); });
        t("HttpURLConnection redirect", () -> { var c = (HttpURLConnection) URI.create("http://127.0.0.1:" + port[3] + "/go").toURL().openConnection(); return c.getResponseCode() + " " + new String(c.getInputStream().readAllBytes()) + " " + c.getURL().getPath(); });
        t("HttpURLConnection 404", () -> { var c = (HttpURLConnection) URI.create("http://127.0.0.1:" + port[3] + "/none").toURL().openConnection(); int code = c.getResponseCode(); try { c.getInputStream(); } catch (FileNotFoundException e) { return code + " FileNotFoundException"; } return code; });
        var hc = HttpClient.newBuilder().version(HttpClient.Version.HTTP_1_1).followRedirects(HttpClient.Redirect.NORMAL).build();
        t("HttpClient", () -> { var r = hc.send(HttpRequest.newBuilder(URI.create("http://127.0.0.1:" + port[3] + "/hello?b=2")).header("X-Test", "t2").build(), HttpResponse.BodyHandlers.ofString()); return r.statusCode() + " " + r.body() + " " + r.headers().firstValue("x-reply") + " " + r.version(); });
        t("HttpClient post", () -> { var r = hc.send(HttpRequest.newBuilder(URI.create("http://127.0.0.1:" + port[3] + "/post")).POST(HttpRequest.BodyPublishers.ofByteArray(data(100000, 4))).build(), HttpResponse.BodyHandlers.ofString()); return r.statusCode() + " " + r.body(); });
        t("HttpClient async, redirect", () -> { var l = new ArrayList<CompletableFuture<String>>(); for (int i = 0; i < 6; i++) l.add(hc.sendAsync(HttpRequest.newBuilder(URI.create("http://127.0.0.1:" + port[3] + (i % 2 == 0 ? "/go" : "/hello?" + i))).build(), HttpResponse.BodyHandlers.ofString()).thenApply(HttpResponse::body)); var sb = new StringBuilder(); for (var f : l) sb.append(f.get(20, TimeUnit.SECONDS)).append("; "); return sb; });
        var ctx = tls(store);
        t("TLS socket", () -> { var s = (SSLSocket) ctx.getSocketFactory().createSocket(LO, port[5]); s.startHandshake(); var ses = s.getSession(); return ses.getProtocol() + " " + ses.getCipherSuite() + " " + ((java.security.cert.X509Certificate) ses.getPeerCertificates()[0]).getSubjectX500Principal() + " " + roundTrips(s, 5); });
        t("HttpsURLConnection", () -> { var c = (HttpsURLConnection) URI.create("https://localhost:" + port[4] + "/hello?tls").toURL().openConnection(); c.setSSLSocketFactory(ctx.getSocketFactory()); return c.getResponseCode() + " " + new String(c.getInputStream().readAllBytes()); });
        t("HttpClient https", () -> { var c = HttpClient.newBuilder().sslContext(ctx).build(); var r = c.send(HttpRequest.newBuilder(URI.create("https://localhost:" + port[4] + "/hello?tls2")).build(), HttpResponse.BodyHandlers.ofString()); return r.statusCode() + " " + r.body(); });
        t("untrusted certificate", () -> { var c = (HttpsURLConnection) URI.create("https://localhost:" + port[4] + "/hello").toURL().openConnection(); try { return c.getResponseCode(); } catch (SSLHandshakeException e) { return "SSLHandshakeException " + e.getMessage(); } });
    }
    static void local() throws Exception {
        t("refused", () -> { int port; try (var s = new ServerSocket(0, 1, LO)) { port = s.getLocalPort(); } return new Socket(LO, port); });
        t("refused channel", () -> { int port; try (var s = new ServerSocket(0, 1, LO)) { port = s.getLocalPort(); } return SocketChannel.open(new InetSocketAddress(LO, port)); });
        t("in use", () -> { try (var s = new ServerSocket(0, 1, LO)) { return new ServerSocket(s.getLocalPort(), 1, LO); } });
        t("accept timeout", () -> { try (var s = new ServerSocket(0, 1, LO)) { s.setSoTimeout(50); return s.accept(); } });
        t("read timeout", () -> { try (var s = new ServerSocket(0, 1, LO); var c = new Socket(LO, s.getLocalPort()); var a = s.accept()) { c.setSoTimeout(50); return c.getInputStream().read(); } });
        t("udp timeout", () -> { try (var s = new DatagramSocket(0, LO)) { s.setSoTimeout(50); s.receive(new DatagramPacket(new byte[1], 1)); return "?"; } });
        t("udp cut", () -> { try (var a = new DatagramSocket(0, LO); var b = new DatagramSocket(0, LO)) { a.send(new DatagramPacket(data(50, 1), 50, LO, b.getLocalPort())); var q = new DatagramPacket(new byte[10], 10); b.receive(q); return q.getLength(); } });
        t("close wakes accept", () -> { var s = new ServerSocket(0, 1, LO); var f = CompletableFuture.supplyAsync(() -> { try { return "" + s.accept(); } catch (IOException e) { return e.toString(); } }); Thread.sleep(200); s.close(); return f.get(5, TimeUnit.SECONDS); });
        t("close wakes read", () -> { try (var s = new ServerSocket(0, 1, LO)) { var c = new Socket(LO, s.getLocalPort()); var a = s.accept(); var f = CompletableFuture.supplyAsync(() -> { try { return "" + c.getInputStream().read(); } catch (IOException e) { return e.toString(); } }); Thread.sleep(200); c.close(); a.close(); return f.get(5, TimeUnit.SECONDS); } });
        t("close wakes channel", () -> { try (var s = ServerSocketChannel.open().bind(new InetSocketAddress(LO, 0))) { var c = SocketChannel.open(s.getLocalAddress()); var a = s.accept(); var f = CompletableFuture.supplyAsync(() -> { try { return "" + c.read(ByteBuffer.allocate(1)); } catch (IOException e) { return e.toString(); } }); Thread.sleep(200); c.close(); a.close(); return f.get(5, TimeUnit.SECONDS); } });
        t("close wakes udp", () -> { var s = new DatagramSocket(0, LO); var f = CompletableFuture.supplyAsync(() -> { try { s.receive(new DatagramPacket(new byte[1], 1)); return "?"; } catch (IOException e) { return e.toString(); } }); Thread.sleep(200); s.close(); return f.get(5, TimeUnit.SECONDS); });
        t("wakeup", () -> { try (var sel = Selector.open()) { var f = CompletableFuture.supplyAsync(() -> { try { return sel.select(5000); } catch (IOException e) { return -9; } }); Thread.sleep(100); sel.wakeup(); return f.get(3, TimeUnit.SECONDS) + " " + sel.selectNow(); } });
        t("peer reset", () -> { try (var s = new ServerSocket(0, 1, LO); var c = new Socket(LO, s.getLocalPort())) { var a = s.accept(); a.setSoLinger(true, 0); a.close(); Thread.sleep(50); return c.getInputStream().read(); } });
        t("half close", () -> { try (var s = new ServerSocket(0, 1, LO); var c = new Socket(LO, s.getLocalPort()); var a = s.accept()) { c.getOutputStream().write("abc".getBytes()); c.shutdownOutput(); var r = new String(a.getInputStream().readAllBytes()); a.getOutputStream().write(7); return r + c.getInputStream().read() + c.isOutputShutdown() + c.isInputShutdown(); } });
        t("options", () -> { try (var s = new Socket()) { s.setTcpNoDelay(true); s.setKeepAlive(true); s.setReuseAddress(true); s.setReceiveBufferSize(20000); s.setSendBufferSize(30000); s.setSoLinger(true, 5); s.setTrafficClass(8); return s.getTcpNoDelay() + " " + s.getKeepAlive() + " " + s.getReuseAddress() + " " + s.getReceiveBufferSize() + " " + s.getSendBufferSize() + " " + s.getSoLinger() + " " + s.getTrafficClass(); } });
        t("gather scatter", () -> { try (var s = ServerSocketChannel.open().bind(new InetSocketAddress(LO, 0)); var c = SocketChannel.open(s.getLocalAddress()); var a = s.accept()) { c.write(new ByteBuffer[] { ByteBuffer.wrap("ab".getBytes()), ByteBuffer.wrap("cdef".getBytes()) }); var x = ByteBuffer.allocate(3); var y = ByteBuffer.allocateDirect(3); while (y.hasRemaining()) a.read(new ByteBuffer[] { x, y }); y.flip(); return new String(x.array()) + "|" + StandardCharsets.US_ASCII.decode(y); } });
        t("pipe", () -> { var q = Pipe.open(); q.sink().write(ByteBuffer.wrap("pipe".getBytes())); var b = ByteBuffer.allocate(4); q.source().read(b); q.sink().close(); return new String(b.array()) + q.source().read(ByteBuffer.allocate(1)); });
        t("async channel", () -> { try (var s = AsynchronousServerSocketChannel.open().bind(new InetSocketAddress(LO, 0)); var c = AsynchronousSocketChannel.open()) { var f = s.accept(); c.connect(s.getLocalAddress()).get(5, TimeUnit.SECONDS); var a = f.get(5, TimeUnit.SECONDS); a.write(ByteBuffer.wrap("async".getBytes())).get(5, TimeUnit.SECONDS); var b = ByteBuffer.allocate(5); c.read(b).get(5, TimeUnit.SECONDS); a.close(); return new String(b.array()); } });
        t("addresses", () -> InetAddress.getByName("127.0.0.1") + " " + InetAddress.getByAddress("x", new byte[] { 10, 0, 0, 1 }) + " " + InetAddress.getByName("10.1.2.3").isSiteLocalAddress() + " " + LO.isLoopbackAddress() + " " + InetAddress.getByName("localhost") + " " + new InetSocketAddress("127.0.0.1", 80));
        t("unknown host", () -> { try { return InetAddress.getByName("no-such-host.invalid"); } catch (UnknownHostException e) { return "UnknownHostException"; } });
        t("interfaces", () -> { var l = NetworkInterface.getByName("lo"); return l.getName() + l.isLoopback() + l.isUp() + l.getInterfaceAddresses().stream().filter(x -> x.getAddress() instanceof Inet4Address).toList() + (NetworkInterface.getByInetAddress(LO).equals(l)); });
    }
    public static void main(String[] a) throws Exception {
        var store = new File(a[1]);
        switch (a[0]) {
            case "local" -> { local(); client(serve(store), store); }
            case "server" -> { var pf = java.nio.file.Path.of(a[2]); var sb = new StringBuilder(); for (int x : serve(store)) sb.append(x).append(' '); java.nio.file.Files.writeString(java.nio.file.Path.of(a[2] + ".tmp"), sb.toString().trim()); java.nio.file.Files.move(java.nio.file.Path.of(a[2] + ".tmp"), pf, java.nio.file.StandardCopyOption.REPLACE_EXISTING); Thread.sleep(Long.parseLong(a[3])); }
            case "client" -> client(Arrays.stream(java.nio.file.Files.readString(java.nio.file.Path.of(a[2])).trim().split(" ")).mapToInt(Integer::parseInt).toArray(), store);
        }
        System.exit(0);
    }
}
