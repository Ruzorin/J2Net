package j2net.conformance;

import java.util.*;
import java.util.concurrent.ConcurrentHashMap;

/** Differential fuzz for ConcurrentHashMap (single thread, so the result is deterministic): random operations over
 *  colliding key families, presizing constructors and putAll, tree buckets, and iteration while the map grows,
 *  shrinks and is rewritten under the iterator (weakly consistent traversal across growth).
 *  args: [firstSeed] [seedCount] [opsPerRound] [trace] */
public final class ChmFuzz {
    static final StringBuilder OUT = new StringBuilder();
    static long checks;
    static boolean TRACE;
    static void out(String s) { OUT.append(s).append('\n'); if (OUT.length() > 1 << 16) { System.out.print(OUT); OUT.setLength(0); } }
    static String dig(Object o) { checks++; return Integer.toHexString(String.valueOf(o).hashCode()); }

    static Object key(Random r, int fam) {
        Object k = HashFuzz.key(r, fam == 6 ? 2 : fam);
        return k;
    }

    static ConcurrentHashMap<Object, Object> make(Random r) {
        return switch (r.nextInt(6)) {
            case 0 -> new ConcurrentHashMap<>();
            case 1 -> new ConcurrentHashMap<>(r.nextInt(40));
            case 2 -> new ConcurrentHashMap<>(r.nextInt(40), new float[]{0.5f, 0.75f, 1f, 2f}[r.nextInt(4)]);
            case 3 -> new ConcurrentHashMap<>(r.nextInt(20), 0.75f, 1 + r.nextInt(64));
            case 4 -> { Map<Object, Object> src = new HashMap<>(); for (int i = r.nextInt(30); i > 0; i--) src.put(i * 7, i); yield new ConcurrentHashMap<>(src); }
            default -> { var m = new ConcurrentHashMap<Object, Object>(); for (int i = r.nextInt(12); i > 0; i--) m.put(-i, i); yield m; }
        };
    }

    static void runSeed(long seed, int ops) {
        Random r = new Random(seed);
        int fam = (int) (seed % 8);
        ConcurrentHashMap<Object, Object> m = make(r);
        StringBuilder line = new StringBuilder("s" + seed + " f" + fam + " " + dig(m));
        for (int round = 0; round < 4; round++) {
            for (int op = 0; op < ops; op++) {
                Object k = key(r, fam);
                int v = r.nextInt(50);
                int which = r.nextInt(20);
                switch (which) {
                    case 0, 1, 2, 3 -> m.put(k, v);
                    case 4, 5 -> m.remove(k);
                    case 6 -> m.putIfAbsent(k, v);
                    case 7 -> m.computeIfAbsent(k, x -> v % 4 == 0 ? null : v);
                    case 8 -> m.computeIfPresent(k, (x, o) -> v % 3 == 0 ? null : v);
                    case 9 -> m.compute(k, (x, o) -> o == null ? (Object) v : ((Integer) o % 3 == 0 ? null : (Object) ((Integer) o + 1)));
                    case 10 -> m.merge(k, v, (a, b) -> (Integer) a % 4 == 0 ? null : (Integer) a + (Integer) b);
                    case 11 -> m.replace(k, v);
                    case 12 -> m.replace(k, v, v + 1);
                    case 13 -> m.remove(k, v);
                    case 14 -> { if (v < 2) m.clear(); else m.keySet().remove(k); }
                    case 15 -> { if (v < 25) m.values().remove(v); else m.entrySet().remove(Map.entry(k, v)); }
                    case 16 -> { Map<Object, Object> o = new LinkedHashMap<>(); for (int i = 0; i < v % 9; i++) o.put(key(r, fam), i); m.putAll(o); }
                    case 17 -> { // iterate while writing: growth, removal of entries ahead of and behind the cursor
                        StringBuilder seen = new StringBuilder();
                        int n = 0;
                        for (Iterator<Map.Entry<Object, Object>> it = m.entrySet().iterator(); it.hasNext(); ) {
                            Map.Entry<Object, Object> e = it.next();
                            seen.append(e.getKey()).append('=').append(e.getValue()).append(',');
                            if (n % 5 == 1) { Object pk = key(r, fam); m.put(pk, n); if (TRACE) out("    put " + pk + " -> " + m + " seen " + seen); }
                            if (n % 7 == 3) m.remove(key(r, fam));
                            if (n % 11 == 4) it.remove();
                            if (n % 13 == 6) e.setValue(-n);
                            if (++n > 400) break;
                        }
                        line.append(" i").append(dig(seen)); if (TRACE) out("  seen " + seen);
                    }
                    case 18 -> { // bulk growth inside an iteration
                        StringBuilder seen = new StringBuilder();
                        int n = 0;
                        for (Object x : m.keySet()) {
                            seen.append(x).append(',');
                            if (n++ < 3) for (int j = 0; j < 20 + v; j++) m.put(key(r, fam), j);
                            if (n > 600) break;
                        }
                        line.append(" g").append(dig(seen));
                    }
                    default -> { m.get(k); m.containsKey(k); m.getOrDefault(k, 0); m.containsValue(v); }
                }
                if (TRACE) out("  op " + which + " " + k + " " + v + " -> " + m);
            }
            line.append(" | ").append(m.size()).append(':').append(dig(m)).append(' ').append(dig(m.values())).append(' ').append(m.hashCode());
            line.append(" cp ").append(dig(new ConcurrentHashMap<>(m))).append(' ');
            ConcurrentHashMap<Object, Object> pa = make(r); pa.putAll(m); line.append(dig(pa));
            StringBuilder fe = new StringBuilder(); m.forEach((a, b) -> fe.append(a).append(b)); line.append(' ').append(dig(fe));
            Enumeration<Object> en = m.keys(); int c = 0; while (en.hasMoreElements()) { en.nextElement(); c++; } line.append(' ').append(c);
        }
        var ks = ConcurrentHashMap.newKeySet(); for (Object x : m.keySet()) ks.add(x); line.append(" ks ").append(dig(ks));
        if (seed % 50 == 0) line.append("\n  ").append(m);
        out(line.toString());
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
