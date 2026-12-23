package j2net.conformance;

import java.util.*;
import java.util.function.*;

/** Differential fuzz for HashMap / LinkedHashMap (insertion, access order, eviction) / HashSet / LinkedHashSet.
 *  Random operation sequences over key families that force collisions, tree buckets of comparable, non-comparable and
 *  mixed-class keys, null keys, growth and shrink-by-removal; after every round the full iteration order is digested.
 *  The JVM's output is the oracle: J2Net must print the same bytes.
 *  args: [firstSeed] [seedCount] [opsPerRound] */
public final class HashFuzz {
    static final class K implements Comparable<K> {
        final int id, h; K(int id, int h) { this.id = id; this.h = h; }
        @Override public int hashCode() { return h; }
        @Override public boolean equals(Object o) { return o instanceof K k && k.id == id; }
        @Override public int compareTo(K o) { return Integer.compare(id, o.id); }
        @Override public String toString() { return "k" + id; }
    }
    /** not Comparable: tree order comes from the hash alone (all hashes distinct, low bits collide) */
    static final class N {
        final int id; N(int id) { this.id = id; }
        @Override public int hashCode() { return (id << 16) | 5; }
        @Override public boolean equals(Object o) { return o instanceof N n && n.id == id; }
        @Override public String toString() { return "n" + id; }
    }
    static final class Evict<A, B> extends LinkedHashMap<A, B> {
        final int max; int calls;
        Evict(int max, boolean access) { super(8, 0.75f, access); this.max = max; }
        @Override protected boolean removeEldestEntry(Map.Entry<A, B> e) { calls++; return size() > max; }
    }

    static Object key(Random r, int fam) {
        int n = r.nextInt(fam == 6 ? 60 : 300);
        return switch (fam) {
            case 0 -> n;                                     // small ints: no collisions
            case 1 -> n * 1024;                              // identical low bits: chains, growth splits
            case 2 -> new K(n, n % 5 * 64);                  // 5 hashes, comparable: tree buckets ordered by id
            case 3 -> new N(n);                              // non-comparable, distinct hashes in few buckets
            case 4 -> switch (n % 3) { case 0 -> (Object) (n % 40 * 128); case 1 -> (long) (n % 40 * 128); default -> new K(n, n % 40 * 128); }; // mixed classes, equal hashes
            case 5 -> (n % 2 == 0 ? "Aa" : "BB") + (n % 4 < 2 ? "Aa" : "BB") + (n % 8 < 4 ? "AaAa" : "BBBB") + n / 8;   // String hash collisions
            case 6 -> n == 0 ? null : new K(n, n % 3 == 0 ? 0 : n);   // null key among hash-0 keys
            default -> new K(n, n * 0x10000 + (n & 1));     // hashes spread only by the high bits
        };
    }

    static final StringBuilder OUT = new StringBuilder();
    static long checks;
    static boolean TRACE;
    static void out(String s) { OUT.append(s).append('\n'); if (OUT.length() > 1 << 16) { System.out.print(OUT); OUT.setLength(0); } }
    static int dig(Object o) { checks++; return String.valueOf(o).hashCode(); }
    static String state(Map<?, ?> m) { return m.size() + ":" + Integer.toHexString(dig(m)); }

    @SuppressWarnings({"unchecked", "rawtypes"})
    static void runSeed(long seed, int ops) {
        Random r = new Random(seed);
        int fam = (int) (seed % 8);
        int cap = r.nextInt(4) == 0 ? r.nextInt(70) : -1;
        float lf = r.nextInt(3) == 0 ? new float[]{0.5f, 0.6f, 1f, 2f, 0.3f}[r.nextInt(5)] : 0.75f;
        List<Map<Object, Object>> maps = new ArrayList<>();
        maps.add(cap < 0 ? new HashMap<>() : new HashMap<>(cap, lf));
        maps.add(cap < 0 ? new LinkedHashMap<>() : new LinkedHashMap<>(cap, lf));
        maps.add(new LinkedHashMap<>(cap < 0 ? 16 : cap, lf, true));
        maps.add(new Evict<>(20 + r.nextInt(60), r.nextBoolean()));
        Set<Object> hs = cap < 0 ? new HashSet<>() : new HashSet<>(cap, lf);
        Set<Object> ls = new LinkedHashSet<>();
        StringBuilder line = new StringBuilder("s" + seed + " f" + fam);
        for (int round = 0; round < 4; round++) {
            for (int op = 0; op < ops; op++) {
                Object k = key(r, fam);
                int v = r.nextInt(50);
                int which = r.nextInt(22);
                for (Map<Object, Object> m : maps) {
                    try { apply(m, which, k, v, r.nextInt(7), fam, seed); }
                    catch (ConcurrentModificationException e) { line.append(" CME").append(which); }
                }
                if (TRACE) out("  op " + which + " " + k + " " + v + " -> " + maps);
                switch (which % 4) {
                    case 0, 1 -> { hs.add(k); ls.add(k); }
                    case 2 -> { hs.remove(k); ls.remove(k); }
                    default -> { if (v < 5) { hs.removeIf(x -> String.valueOf(x).length() % 3 == v % 3); ls.removeIf(x -> String.valueOf(x).length() % 3 == v % 3); } else { hs.contains(k); } }
                }
            }
            line.append(" |");
            for (Map<Object, Object> m : maps) line.append(' ').append(state(m));
            line.append(' ').append(hs.size()).append(':').append(Integer.toHexString(dig(hs))).append(' ').append(Integer.toHexString(dig(ls)));
            // iterator removal (tree buckets keep their root position), then copies and clones of every kind
            Map<Object, Object> hm = maps.get(0);
            int i = 0;
            for (Iterator<Object> it = hm.keySet().iterator(); it.hasNext(); ) { it.next(); if (i++ % (3 + round) == 0) it.remove(); }
            for (Iterator<Map.Entry<Object, Object>> it = maps.get(2).entrySet().iterator(); it.hasNext(); ) { var e = it.next(); if (e.getValue() instanceof Integer x && x % 4 == 0) it.remove(); }
            line.append(" it ").append(state(hm)).append(' ').append(state(maps.get(2)));
            line.append(" cp ").append(Integer.toHexString(dig(new HashMap<>(hm)))).append(' ').append(Integer.toHexString(dig(((HashMap<Object, Object>) hm).clone())))
                .append(' ').append(Integer.toHexString(dig(new LinkedHashMap<>(maps.get(2))))).append(' ').append(Integer.toHexString(dig(new HashSet<>(hm.keySet()))))
                .append(' ').append(Integer.toHexString(dig(new LinkedHashSet<>(hm.values()))));
            HashMap<Object, Object> pa = new HashMap<>(r.nextInt(40)); pa.put(key(r, fam), 1); pa.putAll(hm); line.append(' ').append(state(pa));
        }
        Evict<Object, Object> ev = (Evict<Object, Object>) maps.get(3);
        line.append(" evict ").append(ev.calls);
        if (seed % 50 == 0) line.append("\n  ").append(maps.get(0)).append("\n  ").append(maps.get(2).keySet());
        out(line.toString());
    }

    @SuppressWarnings({"unchecked", "rawtypes"})
    static void apply(Map<Object, Object> m, int which, Object k, int v, int sub, int fam, long seed) {
        switch (which) {
            case 0, 1, 2, 3 -> m.put(k, v);
            case 4 -> m.remove(k);
            case 5 -> m.putIfAbsent(k, v);
            case 6 -> m.computeIfAbsent(k, x -> v % 4 == 0 ? null : v);
            case 7 -> m.computeIfPresent(k, (x, o) -> v % 3 == 0 ? null : v);
            case 8 -> m.compute(k, (x, o) -> o == null ? (Object) v : ((Integer) o % 3 == 0 ? null : (Object) ((Integer) o + 1)));
            case 9 -> m.merge(k, v, (a, b) -> (Integer) a % 4 == 0 ? null : (Integer) a + (Integer) b);
            case 10 -> m.get(k);
            case 11 -> m.getOrDefault(k, -1);
            case 12 -> m.replace(k, v);
            case 13 -> m.replace(k, v, v + 1);
            case 14 -> m.remove(k, v);
            case 15 -> m.keySet().remove(k);
            case 16 -> m.entrySet().remove(Map.entry(k == null ? "x" : k, v));
            case 17 -> m.values().remove(v);
            case 18 -> { if (sub == 0) m.keySet().removeIf(x -> x != null && (x.hashCode() & 7) == (v & 7)); else if (sub == 1) m.replaceAll((a, b) -> (Integer) b + 1); else m.containsValue(v); }
            case 19 -> { if (sub == 0 && v < 3) m.clear(); else if (sub < 3) { Map<Object, Object> o = new LinkedHashMap<>(); o.put(k, v); o.put(v, v * 2); m.putAll(o); } }
            case 20 -> { // modification during iteration: fail-fast behaviour
                int n = 0;
                try { for (Object x : m.keySet()) { if (n++ == v % 7) m.put(new K(1000 + v, v), v); } }
                catch (ConcurrentModificationException e) { m.remove(new K(1000 + v, v)); throw e; }
                m.remove(new K(1000 + v, v));
            }
            default -> { // held entries across tree conversion
                Iterator<Map.Entry<Object, Object>> it = m.entrySet().iterator();
                if (it.hasNext()) { Map.Entry<Object, Object> e = it.next(); m.put(k, v); e.setValue(-v); }
            }
        }
    }

    public static void main(String[] a) {
        long first = a.length > 0 ? Long.parseLong(a[0]) : 0;
        int count = a.length > 1 ? Integer.parseInt(a[1]) : 40;
        int ops = a.length > 2 ? Integer.parseInt(a[2]) : 150;
        TRACE = a.length > 3;
        for (long s = first; s < first + count; s++) runSeed(s, ops);
        out("seeds " + count + " ops/round " + ops + " digests " + checks);
        System.out.print(OUT);
    }
}
