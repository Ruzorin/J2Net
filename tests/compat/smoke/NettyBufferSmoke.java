// jars: netty-buffer-4.2.9.Final netty-common-4.2.9.Final
import io.netty.buffer.*; import io.netty.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class NettyBufferSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var b = Unpooled.buffer(8);
        b.writeInt(258).writeShortLE(3).writeCharSequence("h\u00e9", CharsetUtil.UTF_8);
        p(ByteBufUtil.hexDump(b) + b.readableBytes() + b.readInt());
        b.release();
        p(b.refCnt() + "" + AsciiString.of("AbC").toLowerCase());
        var q = PooledByteBufAllocator.DEFAULT.heapBuffer(64);
        q.writeLong(7);
        p(q.getLong(0));
        q.release();
    }
}
