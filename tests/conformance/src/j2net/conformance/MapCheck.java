package j2net.conformance;

import java.util.*;
import java.util.stream.Collectors;

/** Java HashMap/HashSet/LinkedHashMap/TreeMap iteration order, hashing, treeified bins. */
public final class MapCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    /** strings that all share one hashCode ("Aa" and "BB" have equal hashes) */
    static List<String> colliding(int blocks) {
        List<String> r = new ArrayList<>();
        for (int m = 0; m < (1 << blocks); m++) {
            StringBuilder sb = new StringBuilder();
            for (int b = 0; b < blocks; b++) sb.append((m >> b & 1) == 0 ? "Aa" : "BB");
            r.add(sb.toString());
        }
        return r;
    }

    record Pos(int x, int z) {}
    static final class Key implements Comparable<Key> {
        final int id;
        Key(int id) { this.id = id; }
        @Override public int hashCode() { return 42; }
        @Override public boolean equals(Object o) { return o instanceof Key k && k.id == id; }
        @Override public int compareTo(Key o) { return Integer.compare(id, o.id); }
        @Override public String toString() { return "K" + id; }
    }
    static final class Pt {
        final int x, y;
        Pt(int x, int y) { this.x = x; this.y = y; }
        @Override public int hashCode() { return x * 1000 + y; }
        @Override public boolean equals(Object o) { return o instanceof Pt p && p.x == x && p.y == y; }
        @Override public String toString() { return "(" + x + "," + y + ")"; }
    }

    static String order(Iterable<?> it) {
        StringBuilder sb = new StringBuilder();
        for (Object o : it) sb.append(o).append(' ');
        String s = sb.toString();
        return s.length() > 160 ? s.substring(0, 80) + "..." + s.substring(s.length() - 60) + " #" + s.hashCode() : s;
    }

    public static String run() {
        Map<String, Integer> m = new HashMap<>();
        String[] words = { "zeta", "alpha", "beta", "gamma", "delta", "epsilon", "eta", "theta", "iota", "kappa", "lambda", "mu", "nu", "xi", "omicron", "pi", "rho", "sigma", "tau", "upsilon" };
        for (int i = 0; i < words.length; i++) { m.put(words[i], i); if (i == 11 || i == 12 || i == 13) line("grow " + i + " " + m); }
        line("words " + m);
        line("keys " + m.keySet());
        line("values " + m.values());
        m.remove("beta"); m.remove("pi"); m.put("beta", 99); m.put(null, -1);
        line("after remove " + m + " get(null)=" + m.get(null));
        Map<Integer, String> im = new HashMap<>();
        int[] ints = { 100, -1, 17, 65536, 1 << 20, 3, Integer.MIN_VALUE, Integer.MAX_VALUE, 33, 49, 16, 0, -100 };
        for (int k : ints) im.put(k, "v" + k);
        line("ints " + im);
        Map<Long, Integer> lm = new HashMap<>();
        for (int x = -3; x <= 3; x++) for (int z = -2; z <= 2; z += 2) lm.put(((long) x << 32) | (z & 0xffffffffL), x * 10 + z);
        line("longs " + order(lm.entrySet()));
        Map<Object, String> mixed = new HashMap<>();
        mixed.put(1.5, "d"); mixed.put('c', "ch"); mixed.put(true, "t"); mixed.put(false, "f"); mixed.put(7L, "l"); mixed.put(7, "i"); mixed.put("7", "s"); mixed.put(-0.0, "nz"); mixed.put(0.0, "z"); mixed.put(Double.NaN, "nan"); mixed.put((short) 3, "sh"); mixed.put((byte) 4, "by"); mixed.put(2.5f, "fl");
        line("mixed " + mixed);
        // computeIfAbsent / compute / merge insert at the bin head; put appends
        Map<String, Integer> heads = new HashMap<>();
        heads.put("Aa", 1); heads.computeIfAbsent("BB", k -> 2); heads.merge("C#", 3, Integer::sum); heads.compute("Bb", (k, v) -> 4); heads.put("AaAa", 5); heads.computeIfAbsent("BBBB", k -> 6);
        line("heads " + heads);
        Map<String, Integer> ci = new HashMap<>();
        for (int i = 0; i < 40; i++) ci.computeIfAbsent("k" + (i * 7 % 40), k -> k.length());
        line("computeIfAbsent grow " + order(ci.keySet()));
        // treeified bins: 16 equal-hash strings (comparable) and constant-hash Keys
        Map<String, Integer> tm = new HashMap<>();
        List<String> col = colliding(5);
        for (int i = 0; i < col.size(); i++) tm.put(col.get(i), i);
        for (int i = 0; i < 20; i++) tm.put("x" + i, i);
        line("treeified " + order(tm.keySet()));
        for (int i = 0; i < col.size(); i += 3) tm.remove(col.get(i));
        line("tree removed " + order(tm.keySet()) + " size " + tm.size() + " " + tm.get(col.get(4)) + " " + tm.containsKey(col.get(3)));
        Map<Key, Integer> km = new HashMap<>();
        for (int i = 0; i < 30; i++) km.put(new Key((i * 13) % 30), i);
        line("const hash " + order(km.keySet()) + " get " + km.get(new Key(7)));
        for (int i = 0; i < 30; i += 2) km.remove(new Key(i));
        line("const hash removed " + order(km.keySet()));
        Map<Pos, Integer> pm = new HashMap<>();
        for (int x = 0; x < 6; x++) for (int z = 0; z < 6; z++) pm.put(new Pos(x * 31, z), x + z);
        line("records " + order(pm.keySet()));
        Map<Pt, Integer> ptm = new HashMap<>();
        for (int i = 0; i < 25; i++) ptm.put(new Pt(i % 5, i / 5), i);
        line("pts " + order(ptm.entrySet()));
        // capacity constructors / copies
        Map<String, Integer> sized = new HashMap<>(4);
        for (String w : words) sized.put(w, w.length());
        line("sized " + order(sized.keySet()));
        Map<String, Integer> big = new HashMap<>(1000);
        for (String w : words) big.put(w, 1);
        line("big cap " + order(big.keySet()));
        line("copy " + order(new HashMap<>(m).keySet()));
        @SuppressWarnings("unchecked") HashMap<String, Integer> cl = (HashMap<String, Integer>) ((HashMap<String, Integer>) m).clone();
        line("clone " + order(cl.keySet()));
        Map<String, Integer> pa = new HashMap<>(); pa.put("first", 1); pa.putAll(m);
        line("putAll " + order(pa.keySet()));
        // HashSet
        Set<String> hs = new HashSet<>(Arrays.asList(words));
        line("hashset " + hs);
        Set<String> hs2 = new HashSet<>(); for (String w : words) hs2.add(w.toUpperCase());
        line("hashset2 " + hs2);
        Set<Integer> is = new HashSet<>(); for (int i = 0; i < 50; i++) is.add(i * i * 37 % 1001);
        line("intset " + order(is));
        hs.retainAll(Set.of("alpha", "pi", "rho", "zzz")); line("retain " + hs);
        // iterator remove / entry setValue
        Iterator<Map.Entry<String, Integer>> it = m.entrySet().iterator();
        while (it.hasNext()) { Map.Entry<String, Integer> e = it.next(); if (e.getKey() != null && e.getKey().length() <= 3) it.remove(); else e.setValue(e.getValue() == null ? 0 : e.getValue() * 2); }
        line("iter remove " + m);
        Map<String, Object> self = new HashMap<>(); self.put("me", self); line("self " + self);
        line("equals " + new HashMap<>(Map.of("a", 1)).equals(Map.of("a", 1)) + " hash " + m.hashCode() + " " + hs.hashCode() + " " + im.hashCode());
        // LinkedHashMap, access order, LRU
        LinkedHashMap<String, Integer> lhm = new LinkedHashMap<>();
        for (String w : words) lhm.put(w, w.length());
        lhm.remove("gamma"); lhm.put("alpha", 0); lhm.put("gamma", 3);
        line("linked " + order(lhm.keySet()));
        LinkedHashMap<String, Integer> lru = new LinkedHashMap<>(16, 0.75f, true) {
            @Override protected boolean removeEldestEntry(Map.Entry<String, Integer> eldest) { return size() > 4; }
        };
        for (String w : words) { lru.put(w, 1); lru.get("zeta"); }
        line("lru " + lru);
        Set<String> lhs = new LinkedHashSet<>(); for (String w : words) lhs.add(w.substring(0, 1)); line("linkedset " + lhs);
        // TreeMap / TreeSet
        TreeMap<String, Integer> tr = new TreeMap<>(m.keySet().stream().filter(Objects::nonNull).collect(Collectors.toMap(k -> k, String::length)));
        line("treemap " + tr + " first " + tr.firstKey() + " last " + tr.lastKey() + " floor(m) " + tr.floorKey("m") + " ceil(m) " + tr.ceilingKey("m") + " head(g) " + tr.headMap("g") + " tail(t) " + tr.tailMap("t"));
        TreeMap<Integer, String> rev = new TreeMap<>(Comparator.reverseOrder()); for (int k : ints) rev.put(k, "" + k);
        line("reverse " + rev.keySet() + " " + rev.firstEntry() + " " + rev.pollLastEntry() + " " + rev.higherKey(17) + " " + rev.lowerKey(17));
        TreeSet<String> ts = new TreeSet<>(String.CASE_INSENSITIVE_ORDER); ts.addAll(List.of("b", "A", "c", "B", "a")); line("treeset ci " + ts + " " + ts.descendingSet());
        // collectors
        Map<Integer, List<String>> byLen = Arrays.stream(words).collect(Collectors.groupingBy(String::length));
        line("groupingBy " + byLen);
        Map<Character, Long> counts = Arrays.stream(words).collect(Collectors.groupingBy(w -> w.charAt(0), Collectors.counting()));
        line("counting " + counts);
        line("toSet " + Arrays.stream(words).map(w -> w.substring(1)).collect(Collectors.toSet()));
        line("partition " + Arrays.stream(words).collect(Collectors.partitioningBy(w -> w.length() > 4)));
        line("distinct " + Arrays.stream(words).map(String::length).distinct().collect(Collectors.toList()));
        line("joining " + Arrays.stream(words).sorted(Comparator.comparing(String::length).thenComparing(Comparator.reverseOrder())).collect(Collectors.joining(",", "<", ">")));
        // many int keys with removals
        Map<Integer, Integer> many = new HashMap<>();
        for (int i = 0; i < 3000; i++) many.put(i * 7919 % 100003 - 50000, i);
        for (int i = 0; i < 3000; i += 3) many.remove(i * 7919 % 100003 - 50000);
        line("many " + order(many.keySet()));
        Set<String> strs = new HashSet<>(); for (int i = 0; i < 2000; i++) strs.add(Integer.toString(i * 31, 36));
        line("strs " + order(strs));
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
