package j2net.conformance;

import java.util.concurrent.atomic.AtomicBoolean;
import java.util.concurrent.atomic.AtomicInteger;

/** A thread that ends while an interrupt is still pending ends alone: the report of its uncaught exception must not stop the program. */
public final class InterruptCheck {
    public static void main(String[] a) throws Exception {
        // System.err is kept busy (without writing anything), so that the dying threads have to wait for it
        AtomicBoolean stop = new AtomicBoolean(); Thread[] noise = new Thread[3];
        for (int i = 0; i < noise.length; i++) { noise[i] = new Thread(() -> { while (!stop.get()) System.err.print(""); }); noise[i].start(); }
        AtomicInteger ran = new AtomicInteger(); int alive = 0;
        for (int round = 0; round < 40; round++) {
            Thread[] ts = new Thread[8];
            for (int i = 0; i < ts.length; i++) {
                final int k = i;
                ts[i] = new Thread(() -> { ran.incrementAndGet(); Thread.currentThread().interrupt(); if (k % 4 != 3) throw new IllegalStateException("end " + k); }, "t" + i);
                ts[i].start();
            }
            for (Thread t : ts) { t.join(); if (t.isAlive()) alive++; }
        }
        stop.set(true); for (Thread t : noise) t.join();
        System.out.println(ran.get() + " threads ran, " + alive + " alive");
        Thread s = new Thread(() -> { try { Thread.sleep(60_000); } catch (InterruptedException e) { System.out.println("woken " + Thread.currentThread().isInterrupted()); Thread.currentThread().interrupt(); } throw new IllegalArgumentException("after"); });
        s.start(); Thread.sleep(50); s.interrupt(); s.join(); System.out.println("still here");
        Thread c = new Thread(() -> { Thread.currentThread().interrupt(); System.out.println(Thread.interrupted() + " " + Thread.interrupted()); try { Thread.sleep(20); System.out.println("slept"); } catch (InterruptedException e) { System.out.println("woken although cleared"); } });
        c.start(); c.join();
    }
}
