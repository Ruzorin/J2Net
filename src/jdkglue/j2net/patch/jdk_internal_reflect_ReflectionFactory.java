package j2net.patch;
import java.io.Serializable;
import java.lang.reflect.Constructor;
import jdk.internal.reflect.ReflectionFactory;
public final class jdk_internal_reflect_ReflectionFactory {
    private static native Constructor<?> ctor0(Class<?> c, Constructor<?> sup);
    public static Constructor<?> newConstructorForSerialization(ReflectionFactory f, Class<?> c) {
        Class<?> s = c;
        while (s != null && Serializable.class.isAssignableFrom(s)) s = s.getSuperclass();
        if (s == null) return null;
        if (s == Object.class) return ctor0(c, null);
        try { return ctor0(c, s.getDeclaredConstructor()); } catch (NoSuchMethodException e) { return null; }
    }
    public static Constructor<?> newConstructorForSerialization(ReflectionFactory f, Class<?> c, Constructor<?> k) { return ctor0(c, k.getDeclaringClass() == Object.class ? null : k); }
}
