// jars: curvesapi-1.08
import com.graphbuilder.math.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CurvesapiSmoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        p(ExpressionTree.parse("2*(3+4)^2-4/2").eval(new VarMap(), new FuncMap()) + "");
    }
}
