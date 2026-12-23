import java.io.PrintWriter;
import java.sql.Connection;
import java.util.logging.Logger;

/** The interface (module java.sql) names java.util.logging.Logger in a method signature only. 0.1.0 could not load the class that
 *  implements it and uses Logger itself. */
public class DescCheck implements javax.sql.DataSource {
    public Connection getConnection() { return null; } public Connection getConnection(String u, String p) { return null; }
    public PrintWriter getLogWriter() { return null; } public void setLogWriter(PrintWriter w) { } public void setLoginTimeout(int s) { } public int getLoginTimeout() { return 3; }
    public Logger getParentLogger() { return Logger.getLogger("parent"); }
    public <T> T unwrap(Class<T> c) { return null; } public boolean isWrapperFor(Class<?> c) { return false; }
    public static void main(String[] a) throws Exception {
        javax.sql.CommonDataSource d = new DescCheck();
        System.out.println(d.getParentLogger().getName() + " " + new DescCheck().getParentLogger().getName() + " " + d.getLoginTimeout());
    }
}
