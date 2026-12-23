// jars: commons-math3-3.6.1
import org.apache.commons.math3.linear.*; import org.apache.commons.math3.stat.descriptive.*; import org.apache.commons.math3.fraction.*; import org.apache.commons.math3.random.*; import org.apache.commons.math3.analysis.solvers.*; import org.apache.commons.math3.primes.*;

@SuppressWarnings({"unchecked", "rawtypes", "deprecation"})
public class CommonsMath3Smoke {
    static void p(Object o) { System.out.println(o); }
    public static void main(String[] args) throws Exception {
        var m = MatrixUtils.createRealMatrix(new double[][] {{4, 1}, {2, 3}}); p(new LUDecomposition(m).getSolver().getInverse()); p(new EigenDecomposition(m).getRealEigenvalue(0)); var s = new DescriptiveStatistics(); for (int i = 1; i < 10; i++) s.addValue(i * i); p(s.getMean() + " " + s.getStandardDeviation() + " " + s.getPercentile(50));
        p(new Fraction(3, 4).add(new Fraction(1, 6)) + "" + new MersenneTwister(5).nextInt(1000) + Primes.primeFactors(360) + new BrentSolver().solve(100, x -> x * x - 2, 0, 2));
    }
}
