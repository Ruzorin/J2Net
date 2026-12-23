// jars: joml-1.10.8
import org.joml.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class JomlSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(new Vector3d(1, 2, 3).cross(4, 5, 6).length());
        var m = new Matrix4d().translate(1, 2, 3).scale(2);
        p(m.transformPosition(new Vector3d(1, 1, 1)).x + " " + m.determinant());
        p(new Quaterniond().rotateX(1).normalize().w);
    }
}
