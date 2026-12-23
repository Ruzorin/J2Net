// Child processes for full JDK mode on System.Diagnostics.Process.
package java.lang;
import java.io.*;
import java.util.Map;
import java.util.concurrent.TimeUnit;
final class ProcessImpl extends Process {
    static final boolean SUPPORTS_NORMAL_TERMINATION = false;
    private final Object p; private final OutputStream in; private final InputStream out, err;
    private static native Object start0(String[] cmd, String[] env, String dir, boolean mergeErr) throws IOException;
    private static native int read0(Object p, int which, byte[] b, int off, int len);
    private static native void write0(Object p, byte[] b, int off, int len);
    private static native void close0(Object p);
    private static native int wait0(Object p, long ms);   // exit code, or Integer.MIN_VALUE while it runs
    private static native void kill0(Object p);
    private static native long pid0(Object p);
    private ProcessImpl(Object p) {
        this.p = p;
        in = new BufferedOutputStream(new OutputStream() { public void write(int b) { write(new byte[] {(byte) b}, 0, 1); } @Override public void write(byte[] b, int o, int n) { write0(p, b, o, n); } @Override public void close() { close0(p); } });
        out = new BufferedInputStream(new Pipe(p, 1)); err = new BufferedInputStream(new Pipe(p, 2));
    }
    private static final class Pipe extends InputStream {
        final Object p; final int w;
        Pipe(Object p, int w) { this.p = p; this.w = w; }
        public int read() { byte[] b = new byte[1]; return read0(p, w, b, 0, 1) < 0 ? -1 : b[0] & 0xff; }
        @Override public int read(byte[] b, int o, int n) { return n == 0 ? 0 : read0(p, w, b, o, n); }
    }
    static Process start(String[] cmd, Map<String, String> env, String dir, ProcessBuilder.Redirect[] redirects, boolean mergeErr) throws IOException {
        String[] e = null;
        if (env != null) { e = new String[env.size() * 2]; int i = 0; for (Map.Entry<String, String> x : env.entrySet()) { e[i++] = x.getKey(); e[i++] = x.getValue(); } }
        if (redirects != null) for (ProcessBuilder.Redirect r : redirects) if (r != ProcessBuilder.Redirect.PIPE) throw new IOException("process redirects are not supported");
        return new ProcessImpl(start0(cmd, e, dir, mergeErr));
    }
    public OutputStream getOutputStream() { return in; }
    public InputStream getInputStream() { return out; }
    public InputStream getErrorStream() { return err; }
    public int waitFor() { return wait0(p, -1); }
    @Override public boolean waitFor(long t, TimeUnit u) { return wait0(p, Math.max(0, u.toMillis(t))) != Integer.MIN_VALUE; }
    public int exitValue() { int r = wait0(p, 0); if (r == Integer.MIN_VALUE) throw new IllegalThreadStateException("process hasn't exited"); return r; }
    public void destroy() { kill0(p); }
    @Override public Process destroyForcibly() { kill0(p); return this; }
    @Override public boolean isAlive() { return wait0(p, 0) == Integer.MIN_VALUE; }
    @Override public long pid() { return pid0(p); }
    @Override public String toString() { return "Process[pid=" + pid() + "]"; }
}
