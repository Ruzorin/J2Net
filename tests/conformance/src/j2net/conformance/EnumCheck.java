package j2net.conformance;

import java.util.ArrayList;
import java.util.EnumMap;
import java.util.EnumSet;
import java.util.List;
import java.util.Map;

/** enums (values/valueOf/ordinal/name, constant bodies, fields, interfaces, switch, EnumMap/EnumSet). */
public final class EnumCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    enum Color { RED, GREEN, BLUE }

    interface Op { int apply(int a, int b); }
    enum Arith implements Op {
        ADD("+") { public int apply(int a, int b) { return a + b; } },
        SUB("-") { public int apply(int a, int b) { return a - b; } },
        MUL("*") { public int apply(int a, int b) { return a * b; } @Override public String toString() { return "times"; } };
        final String sym;
        Arith(String sym) { this.sym = sym; }
    }

    enum Planet {
        MERCURY(3.303e+23, 2.4397e6), EARTH(5.976e+24, 6.37814e6);
        private final double mass, radius;
        private static int created;
        Planet(double mass, double radius) { this.mass = mass; this.radius = radius; }
        double surfaceGravity() { return 6.67300E-11 * mass / (radius * radius); }
        static { created = values().length; }
    }

    enum Level { LOW, MID, HIGH; Level next() { return values()[(ordinal() + 1) % values().length]; } }

    static String classic(Color c) {
        switch (c) {
            case RED: return "r";
            case GREEN: return "g";
            default: return "other";
        }
    }
    static int arrow(Level l) {
        return switch (l) { case LOW -> 1; case MID -> 5; case HIGH -> { int x = 10; yield x * 2; } };
    }
    static String withNull(Color c) {
        return switch (c) { case null -> "null!"; case RED -> "R"; case GREEN, BLUE -> "GB"; };
    }

    static String shade(Shade s) {
        switch (s) {
            case DARK: return "d";
            case LIGHT: return "l";
        }
        return "n";
    }
    static int shadeArrow(Shade s) { return switch (s) { case LIGHT -> 1; case DARK -> 2; case NONE -> 3; }; }

    public static String run() {
        line("values " + java.util.Arrays.toString(Color.values()) + " " + Color.values().length);
        line("valueOf " + Color.valueOf("GREEN") + " " + Color.valueOf("BLUE").ordinal() + " " + Enum.valueOf(Color.class, "RED").name());
        try { Color.valueOf("PURPLE"); } catch (IllegalArgumentException e) { line("bad valueOf " + e.getMessage()); }
        try { Color.valueOf(null); } catch (NullPointerException e) { line("null valueOf " + e.getMessage()); }
        line("compare " + Color.RED.compareTo(Color.BLUE) + " " + Color.BLUE.compareTo(Color.RED) + " " + Color.GREEN.equals(Color.GREEN) + " " + (Color.RED == Color.valueOf("RED")));
        for (Arith a : Arith.values()) line("arith " + a + " " + a.name() + " " + a.sym + " " + a.apply(6, 3) + " " + a.ordinal() + " " + a.getDeclaringClass().getSimpleName() + " " + (a.getClass() == Arith.class));
        for (Planet p : Planet.values()) line(String.format("planet %s %.2f", p, p.surfaceGravity()));
        line("created " + Planet.created);
        line("next " + Level.LOW.next() + " " + Level.HIGH.next());
        StringBuilder sb = new StringBuilder();
        for (Color c : Color.values()) sb.append(classic(c)).append(withNull(c));
        for (Level l : Level.values()) sb.append(arrow(l));
        line("switch " + sb + " " + withNull(null));
        EnumMap<Color, Integer> em = new EnumMap<>(Color.class);
        em.put(Color.BLUE, 3); em.put(Color.RED, 1);
        em.merge(Color.BLUE, 10, Integer::sum);
        line("enummap " + em + " " + em.size() + " " + em.containsKey(Color.GREEN) + " " + em.get(Color.BLUE) + " " + em.keySet() + " " + em.values());
        Map<Level, String> em2 = new EnumMap<>(Level.class);
        em2.put(Level.HIGH, "h"); em2.put(Level.LOW, "l"); em2.remove(Level.HIGH); em2.put(Level.MID, null);
        line("enummap2 " + em2 + " " + em2.containsKey(Level.MID) + " " + em2.get(Level.MID));
        EnumSet<Color> es = EnumSet.of(Color.BLUE, Color.RED);
        line("enumset " + es + " " + EnumSet.allOf(Level.class) + " " + EnumSet.noneOf(Color.class) + " " + EnumSet.complementOf(es) + " " + EnumSet.range(Level.LOW, Level.MID) + " " + es.contains(Color.GREEN));
        List<String> names = new ArrayList<>();
        for (Color c : EnumSet.complementOf(EnumSet.of(Color.GREEN))) names.add(c.name().toLowerCase());
        line("names " + names);
        line("hash stable " + (Color.RED.hashCode() == Color.RED.hashCode()) + " toString " + Color.RED.toString() + " " + Arith.MUL);
        Object o = Color.GREEN;
        line("instanceof " + (o instanceof Enum) + " " + (o instanceof Color) + " " + (o instanceof Comparable));
        StringBuilder sh = new StringBuilder();
        for (Shade s : Shade.values()) sh.append(shade(s)).append(shadeArrow(s)).append(s.code());
        line("shade " + sh);
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
