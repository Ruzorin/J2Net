package j2net.conformance;

import java.util.*;

/** Differential fuzz for PriorityQueue: array (iteration) order after offers, polls, removals by value and through the
 *  iterator, bulk removals, and construction from lists, sorted sets and other queues; several comparators with ties.
 *  args: [firstSeed] [seedCount] [opsPerRound] */
public final class PqFuzz {
    record E(int k, int id) { @Override public String toString() { return k + "." + id; } }
    static final StringBuilder OUT = new StringBuilder();
    static long checks;
    static void out(String s) { OUT.append(s).append('\n'); if (OUT.length() > 1 << 16) { System.out.print(OUT); OUT.setLength(0); } }
    static String dig(Object o) { checks++; return Integer.toHexString(String.valueOf(o).hashCode()); }

    static void runSeed(long seed, int ops) {
        Random r = new Random(seed);
        int range = 1 + r.nextInt(r.nextBoolean() ? 10 : 1000);
        Comparator<E> cmp = switch (r.nextInt(4)) {
            case 0 -> null;
            case 1 -> Comparator.comparingInt(E::k).reversed();
            case 2 -> Comparator.comparingInt((E e) -> e.k() % 7);
            default -> Comparator.comparingInt(E::k).thenComparingInt(E::id);
        };
        Comparator<E> nat = cmp != null ? cmp : Comparator.comparingInt(E::k);
        PriorityQueue<E> q = new PriorityQueue<>(nat);
        List<E> all = new ArrayList<>();
        int id = 0;
        StringBuilder line = new StringBuilder("s" + seed);
        for (int round = 0; round < 4; round++) {
            for (int op = 0; op < ops; op++) {
                int which = r.nextInt(12);
                switch (which) {
                    case 0, 1, 2, 3 -> { E e = new E(r.nextInt(range), id++); all.add(e); q.offer(e); }
                    case 4 -> q.poll();
                    case 5 -> { if (!all.isEmpty()) q.remove(all.get(r.nextInt(all.size()))); }
                    case 6 -> { // iterator walk with removals
                        int mod = 2 + r.nextInt(5); int n = 0; StringBuilder seen = new StringBuilder();
                        for (Iterator<E> it = q.iterator(); it.hasNext(); ) { E e = it.next(); seen.append(e).append(','); if (n++ % mod == 0) it.remove(); }
                        line.append(" w").append(dig(seen));
                    }
                    case 7 -> { int m = 2 + r.nextInt(6); int rem = r.nextInt(m); q.removeIf(e -> e.id() % m == rem); }
                    case 8 -> { List<E> l = new ArrayList<>(); for (int i = r.nextInt(8); i > 0; i--) { E e = new E(r.nextInt(range), id++); all.add(e); l.add(e); } q.addAll(l); }
                    case 9 -> { if (r.nextInt(8) == 0) q.clear(); else { E p = q.peek(); line.append(p == null ? "" : "").append(q.contains(p) ? "" : "-"); } }
                    case 10 -> { List<E> l = new ArrayList<>(); for (E e : q) if (r.nextInt(4) == 0) l.add(e); if (r.nextBoolean()) q.removeAll(l); else q.retainAll(l.isEmpty() ? List.copyOf(q) : l); }
                    default -> { Object[] a = q.toArray(); if (a.length > 0 && q.element() == null) line.append('!'); }
                }
            }
            line.append(" | ").append(q.size()).append(' ').append(dig(q));
            line.append(" c ").append(dig(new PriorityQueue<>(q)));
            TreeSet<E> ts = new TreeSet<>(Comparator.comparingInt(E::id)); ts.addAll(q); line.append(' ').append(dig(new PriorityQueue<>(ts)));
            List<E> shuffled = new ArrayList<>(q); Collections.shuffle(shuffled, new Random(seed + round));
            PriorityQueue<E> h = new PriorityQueue<>(nat); h.addAll(shuffled); line.append(' ').append(dig(h));
            PriorityQueue<Integer> ints = new PriorityQueue<>(shuffled.stream().map(E::k).toList()); line.append(' ').append(dig(ints));
            StringBuilder drain = new StringBuilder(); PriorityQueue<E> d = new PriorityQueue<>(q); while (!d.isEmpty()) drain.append(d.poll()).append(','); line.append(' ').append(dig(drain));
        }
        if (seed % 100 == 0) line.append("\n  ").append(q);
        out(line.toString());
    }

    public static void main(String[] a) {
        long first = a.length > 0 ? Long.parseLong(a[0]) : 0;
        int count = a.length > 1 ? Integer.parseInt(a[1]) : 60;
        int ops = a.length > 2 ? Integer.parseInt(a[2]) : 150;
        for (long s = first; s < first + count; s++) runSeed(s, ops);
        out("seeds " + count + " ops/round " + ops + " digests " + checks);
        System.out.print(OUT);
    }
}
