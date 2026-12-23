package j2net.conformance;

import java.util.List;
import java.util.Map;

/** pattern-matching switch (SwitchBootstraps.typeSwitch), guards, record patterns, instanceof patterns. */
public final class PatternCheck {
    static final StringBuilder OUT = new StringBuilder();
    static void line(String s) { OUT.append(s).append('\n'); }

    sealed interface Shape permits Circle, Rect, Tri {}
    record Circle(double r) implements Shape {}
    record Rect(int w, int h) implements Shape {}
    record Tri(int a, int b, int c) implements Shape {}
    record Pair(Object left, Object right) {}
    record Box<T>(T value) {}
    enum Dir { N, E, S, W }
    sealed interface Cmd permits Move, Say, Quit {}
    record Move(Dir d, int steps) implements Cmd {}
    record Say(String text) implements Cmd {}
    enum Quit implements Cmd { NOW, LATER }

    static String describe(Object o) {
        return switch (o) {
            case null -> "null";
            case Integer i when i > 100 -> "big int " + i;
            case Integer i -> "int " + i;
            case Long l -> "long " + l;
            case String s when s.isEmpty() -> "empty string";
            case String s -> "string " + s.length();
            case int[] arr -> "int[] " + arr.length;
            case Circle c -> "circle " + c.r();
            case Rect(int w, int h) when w == h -> "square " + w;
            case Rect(int w, int h) -> "rect " + (w * h);
            case Pair(String a, Integer b) -> "pair str/int " + a + b;
            case Pair(Pair(var x, var y), var z) -> "nested pair " + x + y + z;
            case Pair p -> "pair " + p;
            case Dir d -> "dir " + d.ordinal();
            case CharSequence cs -> "chars " + cs.length();
            case Number n -> "number " + n.intValue();
            default -> "other " + o.getClass().getSimpleName();
        };
    }

    static double area(Shape s) {
        return switch (s) {
            case Circle c -> Math.PI * c.r() * c.r();
            case Rect(var w, var h) -> w * h;
            case Tri(int a, int b, int c) -> { double p = (a + b + c) / 2.0; yield Math.sqrt(p * (p - a) * (p - b) * (p - c)); }
        };
    }

    static String run(Cmd c) {
        return switch (c) {
            case Move(Dir d, int n) when d == Dir.N && n > 5 -> "far north";
            case Move(var d, var n) -> "move " + d + " " + n;
            case Say(String t) -> "say " + t;
            case Quit.NOW -> "quit now";
            case Quit.LATER -> "quit later";
        };
    }

    static String strSwitch(String s) {
        return switch (s) { case "a", "b" -> "ab"; case "Aa", "BB" -> "collide " + s; default -> "?" + s; };
    }

    static String dirSwitch(Dir d) {
        return switch (d) { case N, S -> "vertical"; case E -> "east"; case W -> "west"; };
    }

    static String instanceofs(Object o) {
        StringBuilder sb = new StringBuilder();
        if (o instanceof String s && s.length() > 2) sb.append("long string ").append(s);
        if (o instanceof Box<?>(String v)) sb.append("box of string ").append(v);
        if (o instanceof Box<?>(Integer v) && v > 1) sb.append("box of int>1 ").append(v);
        if (!(o instanceof Number n)) sb.append(" not number");
        else sb.append(" number ").append(n);
        return sb.toString();
    }

    public static String run() {
        Object[] samples = { null, 7, 500, 9L, "", "hello", new int[3], new Circle(2), new Rect(3, 3), new Rect(2, 5),
            new Pair("k", 1), new Pair(new Pair(1, 2), 3), new Pair(1.5, null), Dir.W, new StringBuilder("abcd"), 2.75, new java.util.ArrayList<String>(), Boolean.TRUE, new Object() };
        for (Object o : samples) line(describe(o));
        for (Shape s : new Shape[] { new Circle(1), new Rect(2, 3), new Tri(3, 4, 5) }) line(String.format("area %.4f", area(s)));
        for (Cmd c : new Cmd[] { new Move(Dir.N, 9), new Move(Dir.S, 2), new Say("hi"), Quit.NOW, Quit.LATER }) line(run(c));
        line(strSwitch("a") + strSwitch("BB") + strSwitch("Aa") + strSwitch("z"));
        for (Dir d : Dir.values()) line(d + " " + dirSwitch(d));
        for (Object o : new Object[] { "xyz", "x", new Box<>("in"), new Box<>(5), new Box<>(1), 3 }) line("io " + instanceofs(o));
        try { area(null); } catch (NullPointerException e) { line("npe on null selector"); }
        return OUT.toString();
    }

    public static void main(String[] args) { System.out.print(run()); }
}
