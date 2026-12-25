package demo;

import java.util.*;
import java.util.stream.*;

/** A small game library: a cave map from a seed, monster names, and the shortest path through the cave (A*). Same seed, same cave,
 *  on the JVM and wherever the translated dll runs. */
public final class Dungeon {
    public record Pos(int x, int y) { }
    public record Monster(String name, int level, Pos at, double strength) { }
    sealed interface Tile permits Wall, Floor, Gold { }
    record Wall() implements Tile { }
    record Floor() implements Tile { }
    record Gold(int amount) implements Tile { }
    private record Step(Pos at, int cost, int guess) { }

    private final int w, h;
    private final Tile[][] map;
    private final List<Monster> monsters = new ArrayList<>();
    private final List<Pos> path;
    private final long seed;

    public Dungeon(long seed, int w, int h) {
        this.seed = seed; this.w = w; this.h = h;
        var r = new Random(seed);
        boolean[][] solid = new boolean[h][w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) solid[y][x] = edge(x, y) || r.nextInt(100) < 42;
        for (int round = 0; round < 4; round++) solid = smooth(solid);
        solid[1][1] = solid[h - 2][w - 2] = false;
        map = new Tile[h][w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) map[y][x] = solid[y][x] ? new Wall() : r.nextInt(40) == 0 ? new Gold(1 + r.nextInt(50)) : new Floor();
        for (int i = 0; i < 6; i++) {
            var p = new Pos(1 + r.nextInt(w - 2), 1 + r.nextInt(h - 2));
            if (map[p.y()][p.x()] instanceof Floor) monsters.add(new Monster(name(r), 1 + r.nextInt(9), p, 10 + 3 * r.nextGaussian()));
        }
        path = findPath(new Pos(1, 1), new Pos(w - 2, h - 2));
    }
    private boolean edge(int x, int y) { return x == 0 || y == 0 || x == w - 1 || y == h - 1; }
    private boolean[][] smooth(boolean[][] s) {
        var n = new boolean[h][w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int walls = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (y + dy < 0 || x + dx < 0 || y + dy >= h || x + dx >= w || s[y + dy][x + dx]) walls++;
                n[y][x] = edge(x, y) || walls >= 5;
            }
        return n;
    }
    static String name(Random r) {
        String[] a = "gra mor zu kel tha rin os bel ur dra".split(" "), b = "gor nak lin thos ra dun mir zal".split(" ");
        var s = Stream.generate(() -> a[r.nextInt(a.length)]).limit(1 + r.nextInt(2)).collect(Collectors.joining()) + b[r.nextInt(b.length)];
        return Character.toUpperCase(s.charAt(0)) + s.substring(1);
    }
    /** Walls can be dug through at a price, so there always is a way. */
    static int cost(Tile t) { return switch (t) { case Wall _ -> 12; case Floor _ -> 2; case Gold g when g.amount() > 25 -> 0; case Gold _ -> 1; }; }
    private List<Pos> findPath(Pos from, Pos to) {
        var open = new PriorityQueue<Step>(Comparator.comparingInt((Step s) -> s.cost() + s.guess()).thenComparingInt(Step::guess));
        var best = new HashMap<Pos, Integer>(); var before = new HashMap<Pos, Pos>();
        open.add(new Step(from, 0, 0)); best.put(from, 0);
        while (!open.isEmpty()) {
            var s = open.poll(); var p = s.at();
            if (p.equals(to)) break;
            if (s.cost() > best.get(p)) continue;
            for (int d = 0; d < 4; d++) {
                var q = new Pos(p.x() + (d == 0 ? 1 : d == 1 ? -1 : 0), p.y() + (d == 2 ? 1 : d == 3 ? -1 : 0));
                if (edge(q.x(), q.y())) continue;
                int c = s.cost() + 1 + cost(map[q.y()][q.x()]);
                if (c < best.getOrDefault(q, Integer.MAX_VALUE)) { best.put(q, c); before.put(q, p); open.add(new Step(q, c, Math.abs(q.x() - to.x()) + Math.abs(q.y() - to.y()))); }
            }
        }
        var way = new LinkedList<Pos>(); for (Pos p = to; p != null; p = before.get(p)) way.addFirst(p);
        return way;
    }

    public int width() { return w; }
    public int height() { return h; }
    /** '#' wall, '.' floor, '$' gold, 'M' monster, '*' path */
    public char at(int x, int y) {
        for (var m : monsters) if (m.at().equals(new Pos(x, y))) return 'M';
        if (path.contains(new Pos(x, y))) return '*';
        return switch (map[y][x]) { case Wall _ -> '#'; case Floor _ -> '.'; case Gold _ -> '$'; };
    }
    public String monsterLine() { return monsters.stream().map(m -> String.format(Locale.ROOT, "%s (level %d, %.2f)", m.name(), m.level(), m.strength())).collect(Collectors.joining(", ")); }
    /** Everything as text; this is what gets compared with the JVM. */
    public String report() {
        var sb = new StringBuilder("seed " + seed + " " + w + "x" + h + " path " + path.size() + "\n");
        for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) sb.append(at(x, y)); sb.append('\n'); }
        int gold = Arrays.stream(map).flatMap(Arrays::stream).mapToInt(t -> t instanceof Gold g ? g.amount() : 0).sum();
        var names = new HashMap<String, Integer>(); for (var m : monsters) names.merge(m.name(), m.level(), Integer::sum);
        return sb.append(monsterLine()).append('\n').append(names).append(" gold ").append(gold).append(" hash ").append(Integer.toHexString(sb.toString().hashCode())).append('\n').toString();
    }
    public static String reports(int count) { var sb = new StringBuilder(); for (int s = 1; s <= count; s++) sb.append(new Dungeon(s, 64, 36).report()); return sb.toString(); }
    public static void main(String[] a) { System.out.print(reports(a.length > 0 ? Integer.parseInt(a[0]) : 20)); }
}
