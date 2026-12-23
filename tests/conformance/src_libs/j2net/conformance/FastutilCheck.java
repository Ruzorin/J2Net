package j2net.conformance;

import java.util.*;
import it.unimi.dsi.fastutil.ints.*;
import it.unimi.dsi.fastutil.longs.*;
import it.unimi.dsi.fastutil.objects.*;

/** Library jar test (fastutil 8.5.12 translated as a library assembly via --lib): common members, iteration order of the
 *  open hash maps/sets (murmur mixing), java.util views, toString, sorting. */
public class FastutilCheck {
    public static String run() {
        StringBuilder sb = new StringBuilder();
        Int2ObjectOpenHashMap<String> im = new Int2ObjectOpenHashMap<>();
        for (int i = 0; i < 40; i++) im.put(i * 37 - 200, "v" + i);
        im.remove(-200); im.remove(33);
        sb.append("i2o ").append(im.size()).append(' ').append(im.get(-163)).append(' ').append(im.containsKey(-126)).append(' ').append(im.get(5)).append('\n');
        StringBuilder o = new StringBuilder();
        for (Int2ObjectMap.Entry<String> e : im.int2ObjectEntrySet()) o.append(e.getIntKey()).append('=').append(e.getValue()).append(' ');
        sb.append("i2o order ").append(o).append('\n');
        sb.append("i2o keys ").append(im.keySet()).append('\n');
        sb.append("i2o toString ").append(new Int2ObjectOpenHashMap<>(Map.of(1, "a"))).append('\n');
        Int2ObjectMap<String> copy = new Int2ObjectOpenHashMap<>(im);
        sb.append("copy eq ").append(copy.equals(im)).append(' ').append(copy.hashCode() == im.hashCode()).append(' ').append(copy.values().size()).append('\n');
        Map<Integer, String> asMap = im;   // java.util.Map view (boxed)
        asMap.put(999, "boxed");
        sb.append("boxed ").append(asMap.get(999)).append(' ').append(asMap.containsKey(999)).append(' ').append(im.get(999)).append('\n');
        Long2ObjectOpenHashMap<int[]> lm = new Long2ObjectOpenHashMap<>();
        for (long k = 0; k < 30; k++) lm.put((k << 32) | (k * 7), new int[]{(int) k});
        StringBuilder lo = new StringBuilder();
        for (Long2ObjectMap.Entry<int[]> e : lm.long2ObjectEntrySet()) lo.append(e.getLongKey()).append(':').append(e.getValue()[0]).append(' ');
        sb.append("l2o ").append(lo).append('\n');
        sb.append("l2o get ").append(lm.get((5L << 32) | 35)[0]).append(' ').append(lm.containsKey(3L)).append(' ').append(lm.remove((2L << 32) | 14)[0]).append('\n');
        Long2IntOpenHashMap li = new Long2IntOpenHashMap();
        li.defaultReturnValue(-1);
        for (int i = 0; i < 20; i++) li.addTo(i % 7, i);
        sb.append("l2i ").append(li).append(' ').append(li.get(99)).append(' ').append(li.remove(3)).append('\n');
        LongOpenHashSet ls = new LongOpenHashSet(new long[]{5, 9, -1, 1L << 40, 77, 9});
        ls.add(123456789012L); ls.remove(77);
        StringBuilder lso = new StringBuilder();
        for (LongIterator it = ls.iterator(); it.hasNext(); ) lso.append(it.nextLong()).append(' ');
        sb.append("lset ").append(ls.size()).append(' ').append(lso).append(ls.contains(-1)).append('\n');
        LongArrayList la = new LongArrayList();
        for (int i = 0; i < 10; i++) la.add((long) (i * i - 20));
        la.sort(null);
        sb.append("llist ").append(la).append(' ').append(la.getLong(3)).append(' ').append(Arrays.toString(la.toLongArray())).append('\n');
        IntArrayList ia = IntArrayList.wrap(new int[]{5, 3, 9, 1, 3});
        ia.unstableSort(null);
        IntOpenHashSet is = new IntOpenHashSet(ia);
        is.retainAll(IntArrayList.wrap(new int[]{3, 9, 42}));
        sb.append("ilist ").append(ia).append(' ').append(is).append(' ').append(ia.indexOf(9)).append('\n');
        Object2IntOpenHashMap<String> oi = new Object2IntOpenHashMap<>();
        for (String w : "the quick brown fox jumps over the lazy dog the end".split(" ")) oi.addTo(w, 1);
        sb.append("o2i ").append(oi).append(' ').append(oi.getInt("the")).append(' ').append(oi.getInt("cat")).append('\n');
        Object2ObjectOpenHashMap<String, Integer> oo = new Object2ObjectOpenHashMap<>();
        oo.putAll(Map.of("a", 1)); oo.put("zz", 26); oo.put("m", 13);
        sb.append("o2o ").append(oo).append('\n');
        ObjectArrayList<String> ol = new ObjectArrayList<>(List.of("d", "a", "c"));
        ol.add("b"); ol.sort(Comparator.naturalOrder());
        sb.append("olist ").append(ol).append(' ').append(ol.get(1)).append(' ').append(ol.contains("c")).append('\n');
        Object2FloatOpenHashMap<String> of = new Object2FloatOpenHashMap<>();
        of.put("x", 1.5f); of.put("y", -0.25f);
        sb.append("o2f ").append(of).append(' ').append(of.keySet()).append('\n');
        Reference2FloatOpenHashMap<String> rf = new Reference2FloatOpenHashMap<>();
        rf.put("k", 2f);
        sb.append("r2f ").append(rf.size()).append(' ').append(rf.getFloat("k")).append('\n');
        Int2FloatOpenHashMap ifm = new Int2FloatOpenHashMap();
        ifm.put(3, 0.5f); ifm.put(-4, 2f);
        sb.append("i2f ").append(ifm.get(3)).append(' ').append(ifm.remove(-4)).append(' ').append(ifm.containsKey(-4)).append(' ').append(ifm).append('\n');
        it.unimi.dsi.fastutil.Pair<String, Integer> p = it.unimi.dsi.fastutil.Pair.of("L", 7);
        sb.append("pair ").append(p.left()).append(' ').append(p.second()).append(' ').append(p).append('\n');
        IntSet big = new IntOpenHashSet();
        for (int i = 0; i < 5000; i++) big.add(i * 7919 % 10007);
        int h = 0; for (int x : big) h = h * 31 + x;
        sb.append("big ").append(big.size()).append(' ').append(h).append('\n');
        return sb.toString();
    }
    public static void main(String[] a) { System.out.print(run()); }
}
