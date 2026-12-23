/** Generic signatures of core classes, and the HashMap order that depends on them. */
import java.util.*;
public class GenCheck {
    public static void main(String[] a) {
        for (Class<?> c : new Class<?>[] { Long.class, Integer.class, Short.class, Byte.class, Character.class, Boolean.class, Double.class, Float.class, String.class, Enum.class, Comparable.class, Iterable.class, Thread.class })
            System.out.println(c.getName() + " " + Arrays.toString(c.getGenericInterfaces()) + " " + Arrays.toString(c.getTypeParameters()));
        Map<Object, Integer> m = new HashMap<>(); Random r = new Random(5);
        for (int i = 0; i < 400; i++) { long n = r.nextInt(500); m.put(n << 32 | n, i); m.put((double) (n % 9) * 0x1p-30 , i); m.put(n + "x", i); if (i % 5 == 0) m.remove(n << 32 | n); }
        System.out.println(m.toString().hashCode() + " " + m.size());
        System.out.println(new java.util.concurrent.ConcurrentHashMap<>(m).toString().hashCode());
    }
}
