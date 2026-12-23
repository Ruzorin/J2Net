package jdk.internal.misc;
/** Platform constants that the JVM fills in; fixed values for .NET on 64-bit little-endian systems. */
final class UnsafeConstants {
    static final int ADDRESS_SIZE0 = v(8), PAGE_SIZE = v(4096), DATA_CACHE_LINE_FLUSH_SIZE = v(0);
    static final boolean BIG_ENDIAN = v(0) != 0, UNALIGNED_ACCESS = v(1) != 0;
    private static int v(int x) { return x; }
}
