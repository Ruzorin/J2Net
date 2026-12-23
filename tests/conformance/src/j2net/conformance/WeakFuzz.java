package j2net.conformance;

import java.util.*;

/** Differential fuzz for WeakHashMap order (keys are kept strongly reachable, so nothing is expunged): random puts,
 *  removals, iterator removal, putAll and the constructors, over colliding key families.
 *  args: [firstSeed] [seedCount] [opsPerRound] */
public final class WeakFuzz {
    static final StringBuilder OUT = new StringBuilder();
    static long checks;
    static void out(String s) { OUT.append(s).append('\n'); if (OUT.length() > 1 << 16) { System.out.print(OUT); OUT.setLength(0); } }
    static String dig(Object o) { checks++; return Integer.toHexString(String.valueOf(o).hashCode()); }

    static void runSeed(long seed, int ops) {
        Random r = new Random(seed);
        int fam = (int) (seed % 6);
        List<Object> hold = new ArrayList<>();
        WeakHashMap<Object, Object> m = switch (r.nextInt(4)) {
            case 0 -> new WeakHashMap<>();
            case 1 -> new WeakHashMap<>(r.nextInt(50));
            case 2 -> new WeakHashMap<>(r.nextInt(50), new float[]{0.5f, 0.75f, 1f, 2f}[r.nextInt(4)]);
            default -> { Map<Object, Object> src = new HashMap<>(); for (int i = r.nextInt(40); i > 0; i--) src.put("p" + i, i); hold.addAll(src.keySet()); yield new WeakHashMap<>(src); }
        };
        StringBuilder line = new StringBuilder("s" + seed + " f" + fam + " " + dig(m));
        for (int round = 0; round < 4; round++) {
            for (int op = 0; op < ops; op++) {
                Object k = fam == 5 ? "w" + r.nextInt(300) : HashFuzz.key(r, fam == 3 ? 7 : fam);
                hold.add(k);
                int v = r.nextInt(50);
                switch (r.nextInt(10)) {
                    case 0, 1, 2, 3 -> m.put(k, v);
                    case 4, 5 -> m.remove(k);
                    case 6 -> { m.get(k); m.containsKey(k); m.containsValue(v); }
                    case 7 -> { Map<Object, Object> o = new LinkedHashMap<>(); for (int i = v % 6; i > 0; i--) { Object x = "q" + r.nextInt(100); hold.add(x); o.put(x, i); } m.putAll(o); }
                    case 8 -> { int n = 0; for (Iterator<Map.Entry<Object, Object>> it = m.entrySet().iterator(); it.hasNext(); ) { var e = it.next(); if (n++ % 4 == v % 4) it.remove(); else if (n % 3 == 0) e.setValue(-n); } }
                    default -> { if (v == 0) m.clear(); else m.keySet().remove(k); }
                }
            }
            line.append(" | ").append(m.size()).append(':').append(dig(m)).append(' ').append(dig(m.keySet())).append(' ').append(dig(m.values()));
        }
        // batch insertion into a map that is small relative to its threshold (growth that is undone)
        for (int t = 0; t < 4; t++) {
            WeakHashMap<Object, Object> w = r.nextBoolean() ? new WeakHashMap<>() : new WeakHashMap<>(r.nextInt(64), new float[]{0.5f, 0.75f, 1f}[r.nextInt(3)]);
            for (int i = r.nextInt(14); i > 0; i--) { Object k = 1 + i * 16 + r.nextInt(3); hold.add(k); w.put(k, i); }
            Map<Object, Object> src = new LinkedHashMap<>();
            for (int i = r.nextInt(60); i > 0; i--) { Object k = 1000 + r.nextInt(500) * 7; hold.add(k); src.put(k, i); }
            w.putAll(src);
            line.append(" pa").append(w.size()).append(':').append(dig(w));
        }
        if (seed % 50 == 0) line.append("\n  ").append(m);
        out(line.toString());
        hold.clear();
    }

    public static void main(String[] a) {
        long first = a.length > 0 ? Long.parseLong(a[0]) : 0;
        int count = a.length > 1 ? Integer.parseInt(a[1]) : 40;
        int ops = a.length > 2 ? Integer.parseInt(a[2]) : 150;
        for (long s = first; s < first + count; s++) runSeed(s, ops);
        out("seeds " + count + " ops/round " + ops + " digests " + checks);
        System.out.print(OUT);
    }
}
