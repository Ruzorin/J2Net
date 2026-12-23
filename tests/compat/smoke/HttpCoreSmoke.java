// jars: httpcore-4.4.16
import org.apache.http.message.*; import org.apache.http.*;

public class HttpCoreSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var h = new BasicHeader("Content-Type", "text/html; charset=UTF-8; q=\"a b\"");
        p(h.getElements()[0].getName() + h.getElements()[0].getParameterByName("q").getValue());
        p(BasicLineParser.parseRequestLine("GET / HTTP/1.1", null).getProtocolVersion());
        p(new BasicStatusLine(HttpVersion.HTTP_1_1, 200, "OK"));
    }
}
