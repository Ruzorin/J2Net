// J2Net's own java.util.ServiceLoader for full JDK mode: providers come from META-INF/services of the application's jars and from
// the "provides" clauses of the JDK's modules.
package java.util;

import java.lang.reflect.*;
import java.util.function.Supplier;
import java.util.stream.Stream;

public final class ServiceLoader<S> implements Iterable<S> {
    public interface Provider<S> extends Supplier<S> { Class<? extends S> type(); S get(); }

    private final Class<S> service;
    private List<Provider<S>> found;
    private final List<S> made = new ArrayList<>();
    private int next;

    private ServiceLoader(Class<S> s) { service = Objects.requireNonNull(s, "Service interface cannot be null"); }
    public static <S> ServiceLoader<S> load(Class<S> s, ClassLoader l) { return new ServiceLoader<>(s); }
    public static <S> ServiceLoader<S> load(Class<S> s) { return new ServiceLoader<>(s); }
    public static <S> ServiceLoader<S> loadInstalled(Class<S> s) { return new ServiceLoader<>(s); }
    public static <S> ServiceLoader<S> load(ModuleLayer layer, Class<S> s) { return new ServiceLoader<>(s); }
    static <S> ServiceLoader<S> load(Class<S> s, ClassLoader l, Module m) { return new ServiceLoader<>(s); }

    private ServiceConfigurationError fail(String m, Throwable t) { return new ServiceConfigurationError(service.getName() + ": " + m, t); }

    private synchronized List<Provider<S>> providers() {
        if (found != null) return found;
        List<Provider<S>> l = new ArrayList<>();
        for (String n : j2net.glue.Boot.providers(service.getName())) l.add(new Provider<S>() {
            private Class<?> c;
            private Class<?> cls() {
                if (c == null) try { c = Class.forName(n, false, null); } catch (ClassNotFoundException e) { throw fail("Provider " + n + " not found", null); }
                return c;
            }
            @SuppressWarnings("unchecked") public Class<? extends S> type() { return (Class<? extends S>) cls(); }
            @SuppressWarnings("unchecked") public S get() {
                Class<?> k = cls();
                try {
                    try { Method m = k.getMethod("provider"); if (Modifier.isStatic(m.getModifiers())) return (S) m.invoke(null); } catch (NoSuchMethodException e) { }
                    if (!service.isAssignableFrom(k)) throw fail("Provider " + n + " not a subtype", null);
                    Constructor<?> ct = k.getDeclaredConstructor(); ct.setAccessible(true); return (S) ct.newInstance();
                } catch (InvocationTargetException e) { throw fail("Provider " + n + " could not be instantiated", e.getCause()); }
                catch (ReflectiveOperationException e) { throw fail("Provider " + n + " could not be instantiated", e); }
            }
        });
        return found = l;
    }
    public Iterator<S> iterator() {
        return new Iterator<S>() {
            int i = 0;
            public boolean hasNext() { return i < made.size() || next < providers().size(); }
            public S next() {
                if (i < made.size()) return made.get(i++);
                if (next >= providers().size()) throw new NoSuchElementException();
                S s = providers().get(next++).get(); made.add(s); i++; return s;
            }
        };
    }
    public Stream<Provider<S>> stream() { return providers().stream(); }
    public Optional<S> findFirst() { Iterator<S> it = iterator(); return it.hasNext() ? Optional.of(it.next()) : Optional.empty(); }
    public synchronized void reload() { found = null; made.clear(); next = 0; }
    @Override public String toString() { return "java.util.ServiceLoader[" + service.getName() + "]"; }
}
