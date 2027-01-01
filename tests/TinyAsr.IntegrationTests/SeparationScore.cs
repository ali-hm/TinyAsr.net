namespace TinyAsr.NET.Speakers;

internal static class SeparationScore
{
    internal sealed record Quality(double BeforeA, double BeforeB, double AfterA, double AfterB,
        double ImprovementDb, bool Swapped);

    internal static Quality Measure(float[] a, float[] b, float[] mixed, float[] first, float[] second)
    {
        double baseA = Ratio(a, mixed), baseB = Ratio(b, mixed);
        double aa = Ratio(a, first), bb = Ratio(b, second);
        double ab = Ratio(a, second), ba = Ratio(b, first);
        bool swap = ab + ba > aa + bb;
        var afterA = swap ? ab : aa;
        var afterB = swap ? ba : bb;
        return new(baseA, baseB, afterA, afterB, (afterA + afterB - baseA - baseB) / 2, swap);
    }

    private static double Ratio(float[] target, float[] estimate)
    {
        if (target.Length != estimate.Length) throw new InvalidDataException("Mismatched audio lengths.");
        double reference = 0, product = 0;
        for (int i = 0; i < target.Length; i++)
        {
            reference += (double)target[i] * target[i];
            product += (double)target[i] * estimate[i];
        }
        if (reference == 0) throw new InvalidDataException("Cannot score a silent reference.");
        var scale = product / reference;
        double residual = 0;
        for (int i = 0; i < target.Length; i++)
        {
            var error = estimate[i] - target[i] * scale;
            residual += error * error;
        }
        return 10 * Math.Log10(Math.Max(1e-20, scale * scale * reference) / Math.Max(1e-20, residual));
    }
}
