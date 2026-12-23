package j2net.glue;
public final class java_lang_Thread {
    private static final class Groups {
        static final ThreadGroup MAIN = make();
        static ThreadGroup make() {
            try { var c = ThreadGroup.class.getDeclaredConstructor(); c.setAccessible(true); return new ThreadGroup((ThreadGroup) c.newInstance(), "main"); }
            catch (ReflectiveOperationException e) { throw new InternalError(e); }
        }
    }
    public static ThreadGroup getThreadGroup(Thread t) { ThreadGroup g = t.getThreadGroup(); return g != null ? g : Groups.MAIN; }
    public static ClassLoader getContextClassLoader(Thread t) { ClassLoader l = t.getContextClassLoader(); return l != null ? l : Boot.loader(); }
    public static Thread.State getState(Thread t) { return t.isAlive() ? Thread.State.RUNNABLE : t.threadId() < 0 ? Thread.State.TERMINATED : Thread.State.NEW; }
    public static Thread.State threadState(Thread t) { return getState(t); }
}
