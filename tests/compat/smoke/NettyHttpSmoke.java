// jars: netty-codec-http-4.2.9.Final netty-codec-base-4.2.9.Final netty-codec-compression-4.2.9.Final netty-transport-4.2.9.Final netty-handler-4.2.9.Final netty-buffer-4.2.9.Final netty-common-4.2.9.Final netty-resolver-4.2.9.Final
import io.netty.handler.codec.http.*; import io.netty.channel.embedded.*; import io.netty.buffer.*; import io.netty.util.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class NettyHttpSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var c = new EmbeddedChannel(new HttpRequestDecoder());
        c.writeInbound(Unpooled.copiedBuffer("GET /a?b=1 HTTP/1.1\r\nHost: x\r\n\r\n", CharsetUtil.US_ASCII));
        HttpRequest r = c.readInbound();
        p(r.method() + r.uri() + r.headers().get("host") + new QueryStringDecoder(r.uri()).parameters());
    }
}
