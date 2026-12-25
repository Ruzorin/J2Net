package j2net.conformance;

import java.util.*;

/** Differential fuzzer for TreeMap/TreeSet: seeded operations on the map and on its live views (sub-maps, descending maps, key sets,
 *  iterators), with natural order and with a comparator that records its calls. Prints a digest per seed block.
 *  Arguments: [seeds] [operations per seed] [keys]. */
public final class TreeFuzz {
    static long h; static boolean record;   // the calls count for operations on the map itself, not on its views
    static void mix(Object o) { h = h * 1000003 + Objects.hashCode(o); }
    static final class Counting implements Comparator<Integer> {
        final boolean flip; Counting(boolean flip) { this.flip = flip; }
        public int compare(Integer a, Integer b) { if (record) h = h * 31 + a * 7 + b; return flip ? Integer.compare(b >> 1, a >> 1) : Integer.compare(a, b); }
    }
    static void dump(NavigableMap<Integer, Integer> m) {
        for (var e : m.entrySet()) { mix(e.getKey()); mix(e.getValue()); }
        mix(m.size()); mix(m.isEmpty() ? null : m.firstKey()); mix(m.isEmpty() ? null : m.lastKey());
        for (var it = m.descendingKeySet().iterator(); it.hasNext(); ) mix(it.next());
        for (var v : m.values()) mix(v);
    }
    static void step(Random r, NavigableMap<Integer, Integer> m, int keys, int depth) {
        int k = r.nextInt(keys), j = r.nextInt(keys); boolean x = r.nextBoolean(), y = r.nextBoolean();
        int op = r.nextInt(30); record = depth == 0 && op <= 20;
        try {
            switch (op) {
                case 0, 1, 2, 3, 4, 5, 6, 7 -> mix(m.put(k, j));
                case 8, 9, 10, 11 -> mix(m.remove(k));
                case 12 -> mix(m.get(k));
                case 13 -> mix(m.floorEntry(k));
                case 14 -> mix(m.ceilingEntry(k));
                case 15 -> mix(m.lowerKey(k));
                case 16 -> mix(m.higherKey(k));
                case 17 -> mix(x ? m.pollFirstEntry() : m.pollLastEntry());
                case 18 -> mix(m.putIfAbsent(k, j));
                case 19 -> mix(m.merge(k, j, Integer::sum));
                case 20 -> mix(m.computeIfPresent(k, (a, b) -> b % 3 == 0 ? null : b + 1));
                case 21 -> { for (var it = x ? m.keySet().iterator() : m.descendingKeySet().iterator(); it.hasNext(); ) { int v = it.next(); if (v % 5 == k % 5) it.remove(); } }
                case 22 -> { for (var e : m.entrySet()) if (e.getKey() % 4 == 0) e.setValue(j); }
                case 23 -> mix(m.entrySet().contains(Map.entry(k, j)));
                case 24, 25 -> { if (depth < 3) { var s = m.subMap(k, x, j, y); for (int i = 0; i < 4; i++) step(r, s, keys, depth + 1); dump(s); } }
                case 26 -> { if (depth < 3) { var s = m.headMap(k, x); step(r, s, keys, depth + 1); dump(s); } }
                case 27 -> { if (depth < 3) { var s = m.tailMap(k, x); step(r, s, keys, depth + 1); dump(s); } }
                case 28 -> { if (depth < 3) { var s = m.descendingMap(); step(r, s, keys, depth + 1); dump(s); } }
                case 29 -> { if (k < 3) { mix(m.keySet().retainAll(Set.of(j, j + 1))); } else mix(m.equals(new HashMap<>(m)) + "" + m.hashCode()); }
            }
        } catch (IllegalArgumentException | NoSuchElementException | ConcurrentModificationException e) { mix(e.getClass().getName() + e.getMessage()); }
        record = false;
    }
    static void views() {
        var m = new TreeMap<String, Integer>(); for (String s : "pear apple fig kiwi lime date plum".split(" ")) m.put(s, s.length());
        var head = m.headMap("kiwi"); var tail = m.tailMap("kiwi", false); var desc = m.descendingMap(); var keys = m.navigableKeySet();
        System.out.println(head + " " + tail + " " + desc + " " + keys);
        m.put("cherry", 6); m.remove("plum"); head.remove("apple"); tail.put("melon", 5);
        System.out.println(m + " " + head + " " + tail + " " + desc + " " + keys + " " + head.size() + " " + tail.firstKey() + " " + desc.firstEntry());
        try { head.put("zoo", 1); } catch (IllegalArgumentException e) { System.out.println(e.getMessage()); }
        try { m.subMap("z", "a"); } catch (IllegalArgumentException e) { System.out.println(e.getMessage()); }
        try { head.subMap("a", "z"); } catch (IllegalArgumentException e) { System.out.println(e.getMessage()); }
        try { keys.add("x"); } catch (UnsupportedOperationException e) { System.out.println("no add"); }
        try { m.put(null, 1); } catch (NullPointerException e) { System.out.println("no null"); }
        try { new TreeMap<Object, Object>().firstKey(); } catch (NoSuchElementException e) { System.out.println("empty " + e.getMessage()); }
        try { for (var k : m.keySet()) m.remove(k); } catch (ConcurrentModificationException e) { System.out.println("cme"); }
        // live views: changes behind the back of an iterator, and bounds
        var q = new TreeMap<Integer, String>(); for (int i = 0; i < 20; i++) q.put(i, "v" + i); var mid = q.subMap(5, true, 10, false); var back = mid.descendingMap();
        for (NavigableMap<Integer, String> v : List.of(mid, back, q.tailMap(15, false))) {
            try { for (var k : v.keySet()) q.remove(k + 1); System.out.println("no cme"); } catch (ConcurrentModificationException e) { System.out.println("cme " + v); }
            try { var it = v.entrySet().iterator(); it.next(); q.put(100 + q.size(), "n"); it.remove(); } catch (ConcurrentModificationException e) { System.out.println("cme remove " + v); }
            try { v.keySet().iterator().remove(); } catch (IllegalStateException e) { System.out.println("ise"); }
            for (int k : new int[] { 4, 5, 9, 10, 15, 16 }) { try { v.put(k, "w"); System.out.print(k + " "); } catch (IllegalArgumentException e) { System.out.print(k + ":" + e.getMessage() + " "); } }
            for (int k : new int[] { 4, 5, 10, 11 }) for (boolean in : new boolean[] { true, false }) {
                try { System.out.print(v.headMap(k, in).size() + " "); } catch (IllegalArgumentException e) { System.out.print("h" + k + in + ":" + e.getMessage() + " "); }
                try { System.out.print(v.tailMap(k, in).size() + " "); } catch (IllegalArgumentException e) { System.out.print("t" + k + in + ":" + e.getMessage() + " "); }
            }
            System.out.println(v.size() + " " + v);
        }
        var s = new TreeSet<>(List.of(5, 1, 9, 3, 7)); var sub = s.subSet(2, true, 8, true); var rev = s.descendingSet();
        s.add(4); s.remove(3); sub.add(6); System.out.println(s + " " + sub + " " + rev + " " + sub.first() + " " + rev.headSet(5) + " " + s.clone() + " " + s.reversed());
        sub.clear(); System.out.println(s + " " + sub + " " + sub.isEmpty() + " " + sub.pollFirst());
        System.out.println(new TreeMap<>(m).equals(m) + " " + m.clone() + " " + desc.comparator().compare("a", "b"));
    }
    public static void main(String[] a) {
        int seeds = a.length > 0 ? Integer.parseInt(a[0]) : 120, ops = a.length > 1 ? Integer.parseInt(a[1]) : 300, keys = a.length > 2 ? Integer.parseInt(a[2]) : 60;
        views();
        for (int s = 0; s < seeds; s++) {
            var r = new Random(s); h = s;
            NavigableMap<Integer, Integer> m = switch (s % 3) { case 0 -> new TreeMap<>(); case 1 -> new TreeMap<>(new Counting(false)); default -> new TreeMap<>(new Counting(true)); };
            int range = s % 7 == 0 ? keys * 50 : keys;
            for (int i = 0; i < ops; i++) { step(r, m, range, 0); if (i % 50 == 0) dump(m); if (i == ops / 2) m = new TreeMap<>((SortedMap<Integer, Integer>) m); }
            dump(m);
            if (seeds <= 200 || s % (seeds / 100) == 0) System.out.println(s + " " + m.size() + " " + Long.toHexString(h));
        }
        System.out.println(Long.toHexString(h));
    }
}
