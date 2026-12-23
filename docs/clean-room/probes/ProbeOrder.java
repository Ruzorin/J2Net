import java.lang.reflect.*;
import java.util.*;
import java.util.function.*;

/** Grey-box oracle for HashMap/LinkedHashMap bin order: dumps each bucket's chain and (for tree bins) the
 *  red-black shape of the live JDK object, via reflection (--add-opens java.base/java.util). */
public class ProbeOrder {
    /** key with a chosen hashCode; ordered by id (implements Comparable<K> directly) */
    static final class K implements Comparable<K> {
        final int id, h; K(int id, int h) { this.id = id; this.h = h; }
        public int hashCode() { return h; }
        public boolean equals(Object o) { return o instanceof K k && k.id == id; }
        public int compareTo(K o) { return Integer.compare(id, o.id); }
        public String toString() { return "" + id; }
    }
    static Field fld(String cls, String n) { try { Field f = Class.forName(cls).getDeclaredField(n); f.setAccessible(true); return f; } catch (Exception e) { throw new RuntimeException(e); } }
    static final Field TABLE = fld("java.util.HashMap", "table"), NEXT = fld("java.util.HashMap$Node", "next"), KEY = fld("java.util.HashMap$Node", "key");
    static final Field PARENT = fld("java.util.HashMap$TreeNode", "parent"), LEFT = fld("java.util.HashMap$TreeNode", "left"), RIGHT = fld("java.util.HashMap$TreeNode", "right"), RED = fld("java.util.HashMap$TreeNode", "red");
    static Object g(Field f, Object o) { try { return f.get(o); } catch (Exception e) { throw new RuntimeException(e); } }

    static String shape(Object n) {
        if (n == null) return ".";
        Object l = g(LEFT, n), r = g(RIGHT, n);
        String s = g(KEY, n) + ((Boolean) g(RED, n) ? "r" : "b");
        return l == null && r == null ? s : "(" + shape(l) + " " + s + " " + shape(r) + ")";
    }
    static String dump(HashMap<?, ?> m) {
        Object[] t = (Object[]) g(TABLE, m); if (t == null) return "[no table]";
        StringBuilder sb = new StringBuilder("cap" + t.length + ":");
        for (int i = 0; i < t.length; i++) {
            if (t[i] == null) continue;
            sb.append(" [").append(i).append("]");
            boolean tree = t[i].getClass().getSimpleName().equals("TreeNode");
            List<String> chain = new ArrayList<>();
            for (Object e = t[i]; e != null; e = g(NEXT, e)) chain.add(String.valueOf(g(KEY, e)));
            sb.append(String.join(",", chain));
            if (tree) { Object root = t[i]; while (g(PARENT, root) != null) root = g(PARENT, root); sb.append(" tree=").append(shape(root)).append(root == t[i] ? "" : " ROOT-NOT-FIRST"); }
        }
        return sb.toString();
    }
    static void p(String s) { System.out.println(s); }

    public static void main(String[] a) {
        // 1. chain order: append for put, head for computeIfAbsent/compute/merge
        HashMap<K, Integer> m = new HashMap<>();
        for (int i = 0; i < 4; i++) m.put(new K(i, 5), i);
        m.computeIfAbsent(new K(10, 5), k -> 1); m.compute(new K(11, 5), (k, v) -> 1); m.merge(new K(12, 5), 1, Integer::sum); m.putIfAbsent(new K(13, 5), 1);
        p("1 chain: " + dump(m) + " iter=" + m.keySet());
        // 2. resize split: hash 5 vs 21 share bucket 5 in 16, split to 5 and 21 in 32
        m = new HashMap<>();
        for (int i = 0; i < 6; i++) m.put(new K(i, i % 2 == 0 ? 5 : 21), i);
        p("2 before: " + dump(m));
        for (int i = 100; i < 112; i++) m.put(new K(i, i), 0);
        p("2 after : " + dump(m));
        // 3. treeify in a 64-table: 9th colliding put; tree insertion order
        for (int n = 8; n <= 14; n++) {
            m = new HashMap<>(64);
            for (int i = 0; i < n; i++) m.put(new K(i, 7), i);
            p("3 put n=" + n + ": " + dump(m));
        }
        m = new HashMap<>(64);
        int[] ids = {50, 20, 80, 10, 30, 70, 90, 60, 40, 35, 65, 15, 85, 25, 55};
        for (int id : ids) { m.put(new K(id, 7 + 64 * (id % 3)), id); }
        p("3b shuffled: " + dump(m));
        m = new HashMap<>(64);
        for (int id : ids) { m.computeIfAbsent(new K(id, 7), k -> 1); }
        p("3c cia shuffled: " + dump(m));
        // 4. removal from tree bins: movable (map.remove) vs iterator remove
        m = new HashMap<>(64);
        for (int i = 0; i < 12; i++) m.put(new K(i, 9), i);
        p("4 start: " + dump(m));
        for (int r : new int[]{3, 0, 7, 1, 11, 5, 2}) { m.remove(new K(r, 9)); p("4 remove " + r + ": " + dump(m)); }
        m = new HashMap<>(64);
        for (int i = 0; i < 12; i++) m.put(new K(i, 9), i);
        Iterator<K> it = m.keySet().iterator(); int c = 0;
        while (it.hasNext()) { K k = it.next(); if (c++ % 2 == 0) { it.remove(); p("4 itremove " + k + ": " + dump(m)); } }
        // 5. split of a tree bin at resize
        for (int lo : new int[]{0, 4, 6, 7, 10, 13, 14}) {
            m = new HashMap<>(64);
            for (int i = 0; i < 20; i++) m.put(new K(i, i < lo ? 3 : 67), i);
            String b = dump(m);
            for (int i = 0; i < 40; i++) m.put(new K(1000 + i, 1000 + i), 0);
            p("5 lo=" + lo + " before " + b + "\n    after " + dump(m));
        }
        // 6. entry identity across treeify
        HashMap<K, Integer> d = new HashMap<>(64);
        for (int i = 0; i < 8; i++) d.put(new K(i, 1), i);
        Map.Entry<K, Integer> held = d.entrySet().iterator().next();
        d.put(new K(8, 1), 8);
        held.setValue(999);
        p("6 after treeify setValue on old entry: get=" + d.get(new K(0, 1)) + " held=" + held);
        // 7. LinkedHashMap access order: which operations move the entry
        String[] ops = {"get", "getOrDefault", "put", "putIfAbsent", "replace2", "replace3", "cia", "cip", "compute", "merge", "containsKey", "entryIter", "putAll", "replaceAll", "forEach", "ciaNullVal", "getOrDefaultMissing", "entrySetValue"};
        for (String op : ops) {
            LinkedHashMap<String, Integer> l = new LinkedHashMap<>(16, .75f, true);
            for (String s : new String[]{"a", "b", "c", "d"}) l.put(s, s.equals("a") && op.equals("ciaNullVal") ? null : 1);
            switch (op) {
                case "get" -> l.get("a"); case "getOrDefault" -> l.getOrDefault("a", 0); case "put" -> l.put("a", 2);
                case "putIfAbsent" -> l.putIfAbsent("a", 2); case "replace2" -> l.replace("a", 2); case "replace3" -> l.replace("a", 1, 2);
                case "cia" -> l.computeIfAbsent("a", k -> 5); case "cip" -> l.computeIfPresent("a", (k, v) -> 5);
                case "compute" -> l.compute("a", (k, v) -> 5); case "merge" -> l.merge("a", 5, Integer::sum);
                case "containsKey" -> l.containsKey("a"); case "entryIter" -> { for (var e : l.entrySet()) e.getValue(); }
                case "putAll" -> l.putAll(Map.of("a", 3)); case "replaceAll" -> l.replaceAll((k, v) -> v + 1);
                case "forEach" -> l.forEach((k, v) -> {}); case "ciaNullVal" -> l.computeIfAbsent("a", k -> 5);
                case "entrySetValue" -> l.entrySet().iterator().next().setValue(9);
                default -> l.getOrDefault("zz", 0);
            }
            p("7 " + op + ": " + l.keySet());
        }
        // 8. removeEldestEntry
        List<String> log = new ArrayList<>();
        class L extends LinkedHashMap<String, Integer> {
            L() { super(); } L(Map<String, Integer> m) { super(m); }
            protected boolean removeEldestEntry(Map.Entry<String, Integer> e) { log.add(e.getKey() + "@" + size()); return size() > 3; }
        }
        L l = new L();
        for (String s : new String[]{"a", "b", "c", "d"}) l.put(s, 1);
        l.put("d", 2); l.putIfAbsent("e", 1); l.computeIfAbsent("f", k -> 1); l.compute("g", (k, v) -> 1); l.merge("h", 1, Integer::sum);
        l.putAll(Map.of("i", 1)); l.computeIfAbsent("j", k -> null);
        p("8 log=" + log + " map=" + l); log.clear();
        L l2 = new L(new LinkedHashMap<>(Map.of("x", 1))); p("8 ctor log=" + log + " " + l2);
        // 9. LinkedHashMap sequenced methods
        LinkedHashMap<String, Integer> s9 = new LinkedHashMap<>(); s9.put("a", 1); s9.put("b", 2);
        var fe = s9.firstEntry(); try { fe.setValue(5); p("9 setValue ok"); } catch (UnsupportedOperationException e) { p("9 firstEntry setValue UOE " + e.getMessage()); }
        p("9 " + fe + " " + s9.pollLastEntry() + " " + s9 + " " + new LinkedHashMap<>().firstEntry());
        // 10. clone order vs original (original big table)
        HashMap<Integer, Integer> big = new HashMap<>(256); for (int i : new int[]{1, 17, 33, 2, 18}) big.put(i, i);
        p("10 orig " + big.keySet() + " clone " + ((HashMap<?, ?>) big.clone()).keySet());
    }
}
