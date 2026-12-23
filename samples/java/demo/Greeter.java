package demo;

import java.util.*;

public class Greeter {
    public String greet(String name) { return "Hello, " + name + "!"; }
    public static long fib(int n) { return n < 2 ? n : fib(n - 1) + fib(n - 2); }
    public static String sorted(String csv) { var l = new ArrayList<>(List.of(csv.split(","))); Collections.sort(l); return String.join(",", l); }
}
