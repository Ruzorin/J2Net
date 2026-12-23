package j2net.patch;
import java.nio.ByteBuffer;
import jdk.internal.perf.Perf;
public final class jdk_internal_perf_Perf { public static ByteBuffer createLong(Perf p, String name, int variability, int units, long value) { return ByteBuffer.allocateDirect(8); } }
