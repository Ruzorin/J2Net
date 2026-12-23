// Natural logarithm with the exact results of Java's StrictMath.log, which the Java SE specification defines as the
// results of the fdlibm algorithm. Used where the Java spec requires StrictMath (java.util.Random.nextGaussian).
//
// This follows the published fdlibm e_log.c method: argument reduction x = 2^k * (1+f), s = f/(2+f), and a degree-14
// minimax polynomial in s with the fdlibm coefficients. fdlibm carries this notice, which is preserved here:
//   Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
//   Developed at SunSoft, a Sun Microsystems, Inc. business.
//   Permission to use, copy, modify, and distribute this software is freely granted, provided that this notice
//   is preserved.
// Verified bit-for-bit against the JVM's StrictMath.log (see PROVENANCE.md).
namespace J2Net
{
    internal static class FdLog
    {
        const double Ln2Hi = 6.93147180369123816490e-01, Ln2Lo = 1.90821492927058770002e-10, Two54 = 1.80143985094819840000e+16;
        const double C1 = 6.666666666666735130e-01, C2 = 3.999999999940941908e-01, C3 = 2.857142874366239149e-01,
            C4 = 2.222219843214978396e-01, C5 = 1.818357216161805012e-01, C6 = 1.531383769920937332e-01, C7 = 1.479819860511658591e-01;

        static int High(double x) => (int)(BitConverter.DoubleToInt64Bits(x) >> 32);
        static double WithHigh(double x, int hi) => BitConverter.Int64BitsToDouble(((long)hi << 32) | (BitConverter.DoubleToInt64Bits(x) & 0xffffffffL));

        internal static double Log(double x)
        {
            int hi = High(x), exp = 0;
            uint lo = (uint)BitConverter.DoubleToInt64Bits(x);
            if (hi < 0x00100000)
            {
                if (((hi & 0x7fffffff) | (int)lo) == 0) return double.NegativeInfinity;
                if (hi < 0) return double.NaN;
                exp -= 54; x *= Two54; hi = High(x);   // subnormal: scale up
            }
            if (hi >= 0x7ff00000) return x + x;
            exp += (hi >> 20) - 1023;
            hi &= 0x000fffff;
            int half = (hi + 0x95f64) & 0x100000;       // pick x or x/2 so that 1+f lies in [sqrt(2)/2, sqrt(2))
            x = WithHigh(x, hi | (half ^ 0x3ff00000));
            exp += half >> 20;
            double f = x - 1.0, dk = exp;
            if ((0x000fffff & (2 + hi)) < 3)
            {
                if (f == 0.0) return exp == 0 ? 0.0 : dk * Ln2Hi + dk * Ln2Lo;
                double r0 = f * f * (0.5 - 0.33333333333333333 * f);
                return exp == 0 ? f - r0 : dk * Ln2Hi - ((r0 - dk * Ln2Lo) - f);
            }
            double s = f / (2.0 + f), z = s * s, w = z * z;
            double odd = w * (C2 + w * (C4 + w * C6)), even = z * (C1 + w * (C3 + w * (C5 + w * C7)));
            double r = even + odd;
            if (((hi - 0x6147a) | (0x6b851 - hi)) > 0)
            {
                double hfsq = 0.5 * f * f;
                return exp == 0 ? f - (hfsq - s * (hfsq + r)) : dk * Ln2Hi - ((hfsq - (s * (hfsq + r) + dk * Ln2Lo)) - f);
            }
            return exp == 0 ? f - s * (f - r) : dk * Ln2Hi - ((s * (f - r) - dk * Ln2Lo) - f);
        }
    }
}
