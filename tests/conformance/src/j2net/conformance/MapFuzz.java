package j2net.conformance;

import java.util.*;

/** seeded random operation sequences on HashMap / LinkedHashMap / HashSet (incl. heavy hash collisions
 *  that treeify bins), printing an order digest after each round. Also checks java.util.Random sequences. */
public final class MapFuzz {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    static final class Weak implements Comparable<Weak> {
        final int id;
        Weak(int id) { this.id = id; }
        @Override public int hashCode() { return id % 7 * 64; }
        @Override public boolean equals(Object o) { return o instanceof Weak w && w.id == id; }
        @Override public int compareTo(Weak o) { return Integer.compare(id, o.id); }
        @Override public String toString() { return "w" + id; }
    }

    static int digest(Iterable<?> it) { int h = 1; for (Object o : it) h = 31 * h + String.valueOf(o).hashCode(); return h; }

    static Object key(Random r, int kind) {
        int n = r.nextInt(400);
        return switch (kind) {
            case 0 -> "k" + n;
            case 1 -> n * 1024;                               // same low bits: many collisions before spreading
            case 2 -> ((long) (n % 20) << 32) | (n % 20);     // packed coordinates x == z: hash 0
            case 3 -> new Weak(n);                            // 7 distinct hashes: treeified bins
            default -> (n % 2 == 0 ? "Aa" : "BB") + (n % 3 == 0 ? "Aa" : "BB") + (n % 5 == 0 ? "AaAa" : "BBBB") + n / 30;
        };
    }

    public static String run() {
        Random rr = new Random(12345);
        line("random " + rr.nextInt() + " " + rr.nextInt(100) + " " + rr.nextLong() + " " + rr.nextDouble() + " " + rr.nextFloat() + " " + rr.nextBoolean() + " " + rr.nextInt(5, 50) + " " + rr.nextInt(1 << 20));
        for (int kind = 0; kind < 5; kind++) {
            Random r = new Random(1000 + kind);
            Map<Object, Integer> hm = new HashMap<>();
            Map<Object, Integer> lm = new LinkedHashMap<>();
            Set<Object> hs = new HashSet<>();
            java.util.concurrent.ConcurrentHashMap<Object, Integer> cm = new java.util.concurrent.ConcurrentHashMap<>(kind * 10);
            StringBuilder sb = new StringBuilder("kind " + kind + ":");
            for (int round = 0; round < 6; round++) {
                for (int op = 0; op < 300; op++) {
                    Object k = key(r, kind);
                    switch (r.nextInt(8)) {
                        case 0, 1, 2 -> { hm.put(k, op); lm.put(k, op); hs.add(k); cm.put(k, op); }
                        case 3 -> { hm.remove(k); lm.remove(k); hs.remove(k); cm.remove(k); }
                        case 4 -> { hm.computeIfAbsent(k, x -> 7); lm.computeIfAbsent(k, x -> 7); cm.computeIfAbsent(k, x -> 7); }
                        case 5 -> { hm.merge(k, 1, Integer::sum); lm.merge(k, 1, Integer::sum); cm.merge(k, 1, Integer::sum); }
                        case 6 -> { hm.compute(k, (x, v) -> v == null ? Integer.valueOf(1) : (v % 3 == 0 ? (Integer) null : Integer.valueOf(v + 1))); cm.compute(k, (x, v) -> v == null ? Integer.valueOf(1) : (v % 3 == 0 ? (Integer) null : Integer.valueOf(v + 1))); }
                        default -> { hm.putIfAbsent(k, -op); Object k2 = key(r, kind); hs.remove(k2); cm.putIfAbsent(k2, op); }
                    }
                }
                sb.append(' ').append(hm.size()).append('/').append(digest(hm.entrySet())).append('/').append(digest(lm.keySet())).append('/').append(digest(hs)).append('/').append(digest(cm.entrySet()));
            }
            line(sb.toString());
            Iterator<Object> it = hm.keySet().iterator();
            int i = 0;
            while (it.hasNext()) { it.next(); if (i++ % 3 == 0) it.remove(); }
            line("  after iterator.remove " + hm.size() + " " + digest(hm.keySet()) + " first " + hm.keySet().stream().limit(5).toList());
            Map<Object, Integer> copy = new HashMap<>(hm);
            line("  chm " + cm.size() + " " + digest(cm.keySet()) + " copy " + digest(new java.util.concurrent.ConcurrentHashMap<>(cm).keySet()) + " " + digest(new java.util.concurrent.ConcurrentHashMap<>(hm).keySet()));
            line("  copy " + digest(copy.keySet()) + " set " + digest(new HashSet<>(hm.keySet())) + " linkedset " + digest(new LinkedHashSet<>(hm.keySet())));
        }
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
