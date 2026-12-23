import java.lang.reflect.*;
import java.util.*;
import java.util.concurrent.*;

/** Grey-box oracle for ConcurrentHashMap bin order (reflection on the live JDK object). */
public class ProbeChm {
    static final class K implements Comparable<K> {
        final int id, h; K(int id, int h) { this.id = id; this.h = h; }
        public int hashCode() { return h; }
        public boolean equals(Object o) { return o instanceof K k && k.id == id; }
        public int compareTo(K o) { return Integer.compare(id, o.id); }
        public String toString() { return "" + id; }
    }
    static Field fld(String cls, String n) { try { Field f = Class.forName(cls).getDeclaredField(n); f.setAccessible(true); return f; } catch (Exception e) { throw new RuntimeException(e); } }
    static final String C = "java.util.concurrent.ConcurrentHashMap";
    static final Field TABLE = fld(C, "table"), NEXT = fld(C + "$Node", "next"), KEY = fld(C + "$Node", "key"), FIRST = fld(C + "$TreeBin", "first");
    static Object g(Field f, Object o) { try { return f.get(o); } catch (Exception e) { throw new RuntimeException(e); } }
    static String dump(ConcurrentHashMap<?, ?> m) {
        Object[] t = (Object[]) g(TABLE, m); if (t == null) return "[no table]";
        StringBuilder sb = new StringBuilder("cap" + t.length + ":");
        for (int i = 0; i < t.length; i++) {
            if (t[i] == null) continue;
            boolean tree = t[i].getClass().getSimpleName().equals("TreeBin");
            sb.append(" [").append(i).append(tree ? "T]" : "]");
            List<String> chain = new ArrayList<>();
            for (Object e = tree ? g(FIRST, t[i]) : t[i]; e != null; e = g(NEXT, e)) chain.add(String.valueOf(g(KEY, e)));
            sb.append(String.join(",", chain));
        }
        return sb.toString();
    }
    static void p(String s) { System.out.println(s); }
    public static void main(String[] a) {
        // 1. append order for put / computeIfAbsent / compute / merge
        ConcurrentHashMap<K, Integer> m = new ConcurrentHashMap<>();
        for (int i = 0; i < 3; i++) m.put(new K(i, 5), i);
        m.computeIfAbsent(new K(10, 5), k -> 1); m.compute(new K(11, 5), (k, v) -> 1); m.merge(new K(12, 5), 1, Integer::sum); m.putIfAbsent(new K(13, 5), 1);
        p("1 " + dump(m));
        // 2. transfer: bin with lo/hi pattern, lastRun rule
        for (String pat : new String[]{"LHLHLL", "LLLHHH", "HHHLLL", "LHHLHH", "HLLLLH", "LLLLLL", "HLHLHL"}) {
            m = new ConcurrentHashMap<>();
            for (int i = 0; i < pat.length(); i++) m.put(new K(i, pat.charAt(i) == 'L' ? 5 : 21), i);
            String b = dump(m);
            for (int i = 0; i < 12; i++) m.put(new K(100 + i, 100 + i * 16 + 3), 0);   // fill (bucket 3/19...) until resize
            p("2 " + pat + " before " + b + " after " + dump(m));
        }
        // 3. treebin: in 64 table, insertion at front, no root move
        m = new ConcurrentHashMap<>(48);
        for (int i = 0; i < 12; i++) { m.put(new K(i, 7), i); if (i >= 7) p("3 n=" + (i + 1) + " " + dump(m)); }
        for (int r : new int[]{3, 0, 7, 1, 11, 5}) { m.remove(new K(r, 7)); p("3 remove " + r + ": " + dump(m)); }
        // 4. tree bin split at transfer
        for (int lo : new int[]{0, 4, 6, 7, 13, 14}) {
            m = new ConcurrentHashMap<>(32);
            for (int i = 0; i < 20; i++) m.put(new K(i, i < lo ? 3 : 67), i);
            String b = dump(m);
            for (int i = 0; i < 40; i++) m.put(new K(1000 + i, 1000 + i), 0);
            p("4 lo=" + lo + " before " + b.replaceAll(" \\[\\d+\\]10\\d\\d", "") + "\n    after " + dump(m).replaceAll(" \\[\\d+\\]1\\d\\d\\d(?= |$)", ""));
        }
        // 5. iteration while the map grows (single thread): forwarding semantics
        for (int start : new int[]{2, 4, 16}) {
            ConcurrentHashMap<Integer, Integer> c = new ConcurrentHashMap<>(start);
            for (int i = 0; i < start / 2 + 1; i++) c.put(i * 3, i);
            StringBuilder sb = new StringBuilder();
            int added = 0;
            for (Integer k : c.keySet()) { sb.append(k).append(' '); if (added < 40) { for (int j = 0; j < 7; j++) c.put(1000 + added * 7 + j, 0); added++; } }
            p("5 start=" + start + " seen " + sb.toString().trim().split(" ").length + ": " + sb.toString().trim());
        }
        // 6. iteration with removals
        ConcurrentHashMap<Integer, Integer> c = new ConcurrentHashMap<>();
        for (int i = 0; i < 30; i++) c.put(i, i);
        StringBuilder sb = new StringBuilder();
        for (Integer k : c.keySet()) { sb.append(k).append(' '); c.remove(k + 1); c.remove(k + 5); c.put(k + 100, 0); }
        p("6 " + sb + " -> " + c.keySet());
        // 7. untreeify via iterator remove
        m = new ConcurrentHashMap<>(48);
        for (int i = 0; i < 12; i++) m.put(new K(i, 7), i);
        Iterator<K> it = m.keySet().iterator(); int n = 0;
        while (it.hasNext()) { K k = it.next(); if (n++ % 2 == 0) { it.remove(); p("7 itremove " + k + ": " + dump(m)); } }
        // 8. keySet(default)/newKeySet, toString/hashCode of entry
        var ks = ConcurrentHashMap.<String>newKeySet(); ks.add("x"); ks.add("y");
        var kv = new ConcurrentHashMap<String, Integer>().keySet(5); kv.add("q");
        p("8 " + ks + " " + kv.getMap() + " " + kv.getMappedValue());
    }
}
