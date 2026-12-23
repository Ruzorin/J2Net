import java.lang.reflect.*;
import java.util.*;
import java.util.random.RandomGenerator;

/** Oracle probes for PriorityQueue order, Random sequences and WeakHashMap bucket placement / order. */
public class ProbeMisc {
    static void p(String s) { System.out.println(s); }
    public static void main(String[] a) throws Exception {
        // PriorityQueue: array order after offers, polls, remove(Object), iterator remove, heapify
        PriorityQueue<Integer> q = new PriorityQueue<>();
        for (int x : new int[]{5, 3, 8, 1, 9, 2, 7, 3, 3, 0, 6}) q.offer(x);
        p("pq offer " + q);
        q.poll(); p("pq poll " + q);
        q.remove(8); p("pq remove 8 " + q);
        q.remove(3); p("pq remove 3 " + q);
        PriorityQueue<Integer> h = new PriorityQueue<>(List.of(9, 8, 7, 6, 5, 4, 3, 2, 1, 0));
        p("pq heapify " + h);
        PriorityQueue<Integer> hs = new PriorityQueue<>(new TreeSet<>(List.of(5, 1, 3)));
        p("pq from sorted " + hs + " fromPQ " + new PriorityQueue<>(q) + " cmp " + new PriorityQueue<>(q).comparator());
        PriorityQueue<Integer> rq = new PriorityQueue<>(Comparator.reverseOrder()); rq.addAll(List.of(1, 5, 2, 8, 3)); p("pq reverse " + rq);
        // iterator removal that pulls an element from behind the cursor
        PriorityQueue<Integer> it = new PriorityQueue<>();
        for (int x : new int[]{0, 10, 1, 11, 12, 2, 3, 13, 14, 15, 16, 4, 5, 6, 7}) it.offer(x);
        p("pq it before " + it);
        StringBuilder sb = new StringBuilder();
        for (Iterator<Integer> i = it.iterator(); i.hasNext(); ) { int x = i.next(); sb.append(x).append(' '); if (x == 11 || x == 13 || x == 1) i.remove(); }
        p("pq it seen " + sb + "-> " + it);
        // ties with equal keys distinguished by identity
        record E(int k, String n) {}
        PriorityQueue<E> t = new PriorityQueue<>(Comparator.comparingInt(E::k));
        for (int i = 0; i < 9; i++) t.offer(new E(i % 3, "e" + i));
        StringBuilder ts = new StringBuilder(); while (!t.isEmpty()) ts.append(t.poll().n()).append(' ');
        p("pq ties " + ts);
        // Random
        Random r = new Random(42);
        p("rnd ints " + r.nextInt() + " " + r.nextInt(10) + " " + r.nextInt(1 << 20) + " " + r.nextInt(1000000007) + " " + r.nextLong() + " " + r.nextBoolean() + " " + r.nextFloat() + " " + r.nextDouble() + " " + r.nextGaussian() + " " + r.nextGaussian());
        p("rnd ranged " + r.nextInt(5, 50) + " " + r.nextInt(-8, 8) + " " + r.nextInt(Integer.MIN_VALUE, Integer.MAX_VALUE) + " " + r.nextLong(1000) + " " + r.nextLong(-5, 5) + " " + r.nextLong(1L << 40) + " " + r.nextDouble(2.5) + " " + r.nextDouble(-1, 1) + " " + r.nextFloat(3f) + " " + r.nextFloat(1f, 2f));
        byte[] b = new byte[7]; r.nextBytes(b); p("rnd bytes " + Arrays.toString(b));
        p("rnd streams " + Arrays.toString(r.ints(3).toArray()) + Arrays.toString(r.ints(3, 0, 10).toArray()) + Arrays.toString(r.doubles(2).toArray()) + Arrays.toString(r.longs(2, 0, 100).toArray()));
        Random s = new Random(7); s.setSeed(42); p("rnd setSeed " + s.nextInt() + " exp " + s.nextExponential());
        // WeakHashMap: bucket index (reflection) and iteration order
        WeakHashMap<Integer, Integer> w = new WeakHashMap<>();
        Field tf = WeakHashMap.class.getDeclaredField("table"); tf.setAccessible(true);
        Field nf = Class.forName("java.util.WeakHashMap$Entry").getDeclaredField("next"); nf.setAccessible(true);
        Field hf = Class.forName("java.util.WeakHashMap$Entry").getDeclaredField("hash"); hf.setAccessible(true);
        Integer[] keys = new Integer[40]; for (int i = 0; i < 40; i++) keys[i] = 1000 + i * 37;
        for (int i = 0; i < 10; i++) w.put(keys[i], i);
        Object[] tab = (Object[]) tf.get(w); StringBuilder ws = new StringBuilder();
        for (int i = 0; i < tab.length; i++) { if (tab[i] == null) continue; ws.append(" [").append(i).append("]"); for (Object e = tab[i]; e != null; e = nf.get(e)) ws.append(((java.lang.ref.Reference<?>) e).get()).append("#").append(hf.get(e)).append(","); }
        p("whm buckets" + ws + "\nwhm iter " + w.keySet());
        for (int i = 10; i < 40; i++) w.put(keys[i], i);
        p("whm iter40 " + w.keySet());
        WeakHashMap<String, Integer> ww = new WeakHashMap<>(); for (String k : new String[]{"a", "bb", "Aa", "BB", "x", "hello", "world"}) ww.put(k, 1); ww.remove("x"); ww.put("x", 2);
        p("whm str " + ww);
    }
}
