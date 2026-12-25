package j2net.conformance;

import java.util.concurrent.atomic.AtomicInteger;

/** A volatile write is seen before every later volatile read of the same thread (JLS 17.4): "write my flag, then read yours". Locks and
 *  queues are built on this. Without a full memory fence both threads can miss the other's flag. */
public final class VolatileCheck {
    static final class Pair { volatile int x, y; final AtomicInteger ax = new AtomicInteger(), ay = new AtomicInteger(); }
    static volatile int sideA, sideB;
    static final int ROUNDS = 300_000;
    static final Pair[] PAIRS = new Pair[64];
    static final int[] SEEN_A = new int[ROUNDS], SEEN_B = new int[ROUNDS];
    static void meet(boolean a, int round) {
        if (a) sideA = round; else sideB = round;
        for (int spins = 0; (a ? sideB : sideA) < round; spins++) if (spins > 2000) Thread.yield();
    }
    /** both threads set their own flag and look at the other's; at least one must see the other */
    static int missed(boolean atomic) throws InterruptedException {
        sideA = sideB = 0; for (int i = 0; i < PAIRS.length; i++) PAIRS[i] = new Pair();
        Thread t = new Thread(() -> { for (int i = 0; i < ROUNDS; i++) { Pair p = PAIRS[i & 63]; meet(false, 2 * i + 1); if (atomic) { p.ay.set(i + 1); SEEN_B[i] = p.ax.get(); } else { p.y = i + 1; SEEN_B[i] = p.x; } meet(false, 2 * i + 2); } });
        t.start();
        for (int i = 0; i < ROUNDS; i++) { Pair p = PAIRS[i & 63]; meet(true, 2 * i + 1); if (atomic) { p.ax.set(i + 1); SEEN_A[i] = p.ay.get(); } else { p.x = i + 1; SEEN_A[i] = p.y; } meet(true, 2 * i + 2); }
        t.join();
        int n = 0; for (int i = 0; i < ROUNDS; i++) if (SEEN_A[i] != i + 1 && SEEN_B[i] != i + 1) n++;
        return n;
    }
    /** Peterson's lock: mutual exclusion from volatile fields alone */
    static volatile boolean wantA, wantB; static volatile int turn; static int counter;
    static void work(boolean a, int n) {
        for (int i = 0; i < n; i++) {
            if (a) { wantA = true; turn = 1; for (int s = 0; wantB && turn == 1; s++) if (s > 2000) Thread.yield(); }
            else { wantB = true; turn = 0; for (int s = 0; wantA && turn == 0; s++) if (s > 2000) Thread.yield(); }
            counter++;
            if (a) wantA = false; else wantB = false;
        }
    }
    public static void main(String[] args) throws InterruptedException {
        System.out.println("volatile fields, both missed the other's flag: " + missed(false));
        System.out.println("AtomicInteger, both missed the other's flag: " + missed(true));
        Thread t = new Thread(() -> work(false, 1_000_000)); t.start(); work(true, 1_000_000); t.join();
        System.out.println("counted under Peterson's lock: " + counter);
    }
}
