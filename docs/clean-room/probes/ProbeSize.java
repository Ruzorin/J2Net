import java.lang.reflect.*;
import java.util.*;
import java.util.concurrent.*;

/** Grey-box oracle: reads the table length of live JDK maps via reflection (--add-opens), to observe sizing rules. */
public class ProbeSize {
    static Field f(Class<?> c, String n) throws Exception { Field x = c.getDeclaredField(n); x.setAccessible(true); return x; }
    static int cap(Object m) throws Exception {
        Class<?> c = m instanceof ConcurrentHashMap ? ConcurrentHashMap.class : m instanceof WeakHashMap ? WeakHashMap.class : HashMap.class;
        Object[] t = (Object[]) f(c, "table").get(m);
        return t == null ? 0 : t.length;
    }
    static String growth(Map<Integer, Integer> m, int n) throws Exception {
        StringBuilder sb = new StringBuilder(); int last = cap(m);
        sb.append("init=").append(last);
        for (int i = 0; i < n; i++) { m.put(i, i); int c = cap(m); if (c != last) { sb.append(" size").append(m.size()).append("->").append(c); last = c; } }
        return sb.toString();
    }
    public static void main(String[] a) throws Exception {
        System.out.println("HM default: " + growth(new HashMap<>(), 200));
        for (int c : new int[]{0, 1, 2, 3, 5, 12, 13, 16, 17, 33, 100})
            System.out.println("HM(" + c + "): " + growth(new HashMap<>(c), 200));
        for (float lf : new float[]{0.5f, 0.6f, 1f, 2f, 0.3f})
            for (int c : new int[]{1, 16, 10})
                System.out.println("HM(" + c + "," + lf + "): " + growth(new HashMap<>(c, lf), 300));
        for (int s : new int[]{0, 1, 5, 6, 11, 12, 13, 24, 25, 48, 49, 100}) {
            Map<Integer, Integer> src = new HashMap<>(); for (int i = 0; i < s; i++) src.put(i, i);
            HashMap<Integer, Integer> cp = new HashMap<>(src);
            HashMap<Integer, Integer> pa = new HashMap<>(); pa.putAll(src);
            HashMap<Integer, Integer> pa64 = new HashMap<>(64); pa64.putAll(src);
            HashMap<Integer, Integer> pre = new HashMap<>(); for (int i = 0; i < 12; i++) pre.put(1000 + i, 0); pre.putAll(src);
            HashMap<Integer, Integer> dup = new HashMap<>(); for (int i = 0; i < 12; i++) dup.put(i, 0); dup.putAll(src);
            @SuppressWarnings("unchecked") HashMap<Integer, Integer> cl = (HashMap<Integer, Integer>) new HashMap<Integer, Integer>(256).clone();
            HashMap<Integer, Integer> big = new HashMap<>(256); big.putAll(src);
            @SuppressWarnings("unchecked") HashMap<Integer, Integer> cl2 = (HashMap<Integer, Integer>) big.clone();
            System.out.println("copy s=" + s + " ctor=" + cap(cp) + " putAll=" + cap(pa) + " putAll64=" + cap(pa64) + " pre12+putAll=" + cap(pre) + " dup12+putAll=" + cap(dup) + " cloneEmpty=" + cap(cl) + " clone256=" + cap(cl2)
                + " newHashMap=" + cap(fill(HashMap.newHashMap(s), s)) + " HS(coll)=" + cap(f(HashSet.class, "map").get(new HashSet<>(src.keySet())))
                + " LHS(coll)=" + cap(f(HashSet.class, "map").get(new LinkedHashSet<>(src.keySet()))) + " HS.newHashSet=" + cap(f(HashSet.class, "map").get(fill(HashSet.newHashSet(s), s))));
        }
        // clear keeps capacity?
        HashMap<Integer, Integer> c = new HashMap<>(); for (int i = 0; i < 100; i++) c.put(i, i); c.clear(); System.out.println("after clear cap=" + cap(c));
        // computeIfAbsent / merge / compute resize timing
        for (String op : new String[]{"put", "cia", "merge", "compute", "cianull"}) {
            HashMap<Integer, Integer> m = new HashMap<>(); StringBuilder sb = new StringBuilder(op + ":"); int last = 0;
            for (int i = 0; i < 60; i++) {
                switch (op) {
                    case "put" -> m.put(i, i);
                    case "cia" -> m.computeIfAbsent(i, x -> 1);
                    case "merge" -> m.merge(i, 1, Integer::sum);
                    case "compute" -> m.compute(i, (k, v) -> 1);
                    default -> { if (i < 13) m.put(i, i); else m.computeIfAbsent(i, x -> null); }
                }
                if (cap(m) != last) { last = cap(m); sb.append(" size").append(m.size()).append("->").append(last); }
            }
            System.out.println(op + " " + sb);
        }
        // CHM
        System.out.println("CHM default: " + growth(new ConcurrentHashMap<>(), 300));
        for (int cc : new int[]{0, 1, 2, 5, 10, 11, 12, 16, 20, 40, 100})
            System.out.println("CHM(" + cc + "): " + growth(new ConcurrentHashMap<>(cc), 300));
        for (float lf : new float[]{0.5f, 1f, 2f})
            System.out.println("CHM(16," + lf + "): " + growth(new ConcurrentHashMap<>(16, lf), 300) + " | CHM(16," + lf + ",8): " + growth(new ConcurrentHashMap<>(16, lf, 64), 300));
        for (int s : new int[]{0, 1, 5, 6, 7, 10, 11, 12, 13, 21, 22, 24, 43, 44, 100}) {
            Map<Integer, Integer> src = new HashMap<>(); for (int i = 0; i < s; i++) src.put(i, i);
            ConcurrentHashMap<Integer, Integer> pa = new ConcurrentHashMap<>(); pa.putAll(src);
            ConcurrentHashMap<Integer, Integer> pre = new ConcurrentHashMap<>(); for (int i = 0; i < 6; i++) pre.put(1000 + i, 0); pre.putAll(src);
            System.out.println("CHM copy s=" + s + " ctor=" + cap(new ConcurrentHashMap<>(src)) + " putAll=" + cap(pa) + " pre6+putAll=" + cap(pre));
        }
        // CHM: colliding keys, table size when treeify triggers
        for (int start : new int[]{16, 32, 64}) {
            ConcurrentHashMap<Integer, Integer> m = new ConcurrentHashMap<>(start * 3 / 4 - 1 > 0 ? (start / 2) : 1);
            StringBuilder sb = new StringBuilder("init=" + cap(m)); int last = -1;
            for (int i = 0; i < 12; i++) { m.put(i * 1024, i); if (cap(m) != last) { last = cap(m); sb.append(" n").append(i + 1).append("->").append(last); } }
            System.out.println("CHM collide " + sb);
        }
        // HashMap: colliding keys, table size when treeify triggers
        for (int ic : new int[]{16, 32, 64}) {
            HashMap<Integer, Integer> m = new HashMap<>(ic); StringBuilder sb = new StringBuilder(); int last = -1;
            for (int i = 0; i < 12; i++) { m.put(i * 1024, i); if (cap(m) != last) { last = cap(m); sb.append(" n").append(i + 1).append("->").append(last); } }
            HashMap<Integer, Integer> m2 = new HashMap<>(ic); StringBuilder sb2 = new StringBuilder(); last = -1;
            for (int i = 0; i < 12; i++) { m2.computeIfAbsent(i * 1024, x -> 1); if (cap(m2) != last) { last = cap(m2); sb2.append(" n").append(i + 1).append("->").append(last); } }
            System.out.println("HM collide(" + ic + ") put:" + sb + " | cia:" + sb2);
        }
        // WeakHashMap sizing
        System.out.println("WHM default: " + growth(new WeakHashMap<>(), 200));
        for (int cc : new int[]{0, 1, 3, 17}) System.out.println("WHM(" + cc + "): " + growth(new WeakHashMap<>(cc), 100));
        System.out.println("WHM(4,0.5): " + growth(new WeakHashMap<>(4, 0.5f), 100));
    }
    @SuppressWarnings({"unchecked", "rawtypes"}) static <T> T fill(T o, int n) {
        if (o instanceof Map m) for (int i = 0; i < n; i++) m.put(i, i); else for (int i = 0; i < n; i++) ((Set) o).add(i);
        return o;
    }
}
