package j2net.conformance;

import java.util.*;

/** Differential fuzz for java.util.Random: random call sequences with edge-case bounds and ranges (powers of two,
 *  extreme ints and longs, ranges wider than the type), setSeed in between, and the exception messages for bad arguments.
 *  args: [firstSeed] [seedCount] [callsPerSeed] */
public final class RandomFuzz {
    static final StringBuilder OUT = new StringBuilder();
    static long calls;
    static boolean TRACE;
    static void out(String s) { OUT.append(s).append('\n'); if (OUT.length() > 1 << 16) { System.out.print(OUT); OUT.setLength(0); } }
    static final int[] IB = {1, 2, 3, 5, 7, 10, 16, 100, 1 << 20, (1 << 30) + 1, 1 << 30, Integer.MAX_VALUE, 0, -1, -16, Integer.MIN_VALUE};
    static final long[] LB = {1, 2, 3, 10, 1L << 40, (1L << 62) + 1, Long.MAX_VALUE, 0, -5, Long.MIN_VALUE};

    static int ib(Random p) { return p.nextInt(3) == 0 ? p.nextInt() : IB[p.nextInt(IB.length)]; }
    static long lb(Random p) { return p.nextInt(3) == 0 ? p.nextLong() : LB[p.nextInt(LB.length)]; }

    static void runSeed(long seed, int n) {
        Random p = new Random(~seed);            // drives which calls are made
        Random r = new Random(seed);             // under test
        long h = 17;
        StringBuilder line = new StringBuilder("s" + seed);
        for (int i = 0; i < n; i++) {
            Object v;
            int which = p.nextInt(19);
            try {
                v = switch (which) {
                    case 0 -> r.nextInt();
                    case 1 -> r.nextInt(ib(p));
                    case 2 -> r.nextInt(ib(p), ib(p));
                    case 3 -> r.nextLong();
                    case 4 -> r.nextBoolean();
                    case 5 -> r.nextFloat();
                    case 6 -> r.nextDouble();
                    case 7 -> r.nextGaussian();
                    case 8 -> { byte[] b = new byte[p.nextInt(11)]; r.nextBytes(b); yield Arrays.toString(b); }
                    case 9 -> r.nextLong(lb(p));
                    case 10 -> r.nextLong(lb(p), lb(p));
                    case 11 -> r.nextDouble(p.nextInt(4) == 0 ? -1.5 : p.nextDouble() * 1e6);
                    case 12 -> r.nextDouble(p.nextInt(50) - 25, p.nextInt(4) == 0 ? Double.MAX_VALUE : p.nextInt(50));
                    case 13 -> r.nextFloat(p.nextInt(4) == 0 ? 0f : p.nextFloat() * 1e4f);
                    case 14 -> r.nextFloat(p.nextInt(20) - 10, p.nextInt(20));
                    case 15 -> { long s = p.nextLong(); r.setSeed(s); yield "seed"; }
                    case 16 -> r.nextInt(1 << p.nextInt(31));
                    case 17 -> r.nextInt(-(1 << p.nextInt(31)), 1 << p.nextInt(31));
                    default -> r.nextLong(1L << p.nextInt(63));
                };
            } catch (IllegalArgumentException e) { v = "IAE:" + e.getMessage(); }
            calls++;
            String s = String.valueOf(v);
            h = h * 31 + s.hashCode();
            if (TRACE || i < 12 || s.startsWith("IAE") && i < 200) line.append(' ').append(which).append('=').append(s);
        }
        line.append(" # ").append(Long.toHexString(h));
        out(line.toString());
    }

    public static void main(String[] a) {
        long first = a.length > 0 ? Long.parseLong(a[0]) : 0;
        int count = a.length > 1 ? Integer.parseInt(a[1]) : 100;
        int n = a.length > 2 ? Integer.parseInt(a[2]) : 200;
        TRACE = a.length > 3;
        for (long s = first; s < first + count; s++) runSeed(s, n);
        out("seeds " + count + " calls " + calls);
        System.out.print(OUT);
    }
}
