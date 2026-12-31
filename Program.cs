using System;
using System.Numerics;
using System.Numerics.Tensors;
using System.Numerics.Tensors.Tests;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Xunit;

Console.WriteLine($"SIMD 128={Vector128.IsHardwareAccelerated}, 256={Vector256.IsHardwareAccelerated}, 512={Vector512.IsHardwareAccelerated}");
if (args is ["baseline"])
{
    float[] mixed = [1f, float.NaN, 2f];
    Assert.True(float.IsNaN(TensorPrimitives.MinNumber<float>(mixed)));
    Assert.True(float.IsNaN(TensorPrimitives.MaxNumber<float>(mixed)));
    Assert.True(float.IsNaN(TensorPrimitives.MinMagnitudeNumber<float>(mixed)));
    Assert.True(float.IsNaN(TensorPrimitives.MaxMagnitudeNumber<float>(mixed)));
    var tests = new Regressions<float>();
    tests.NumberAggregates_AllLengths();
    var failure = Assert.Throws<Xunit.Sdk.AllException>(tests.NumberAggregates_IgnoreNaN_AllLengths);
    Assert.Contains("NaN", failure.Message);
    Console.WriteLine("Confirmed the four NaN failures on main and the float regression assertion.");
    return;
}

Check<float>();
Check<double>();
Check<Half>();
Check<NFloat>();

static void Check<T>() where T : unmanaged, IFloatingPointIeee754<T>
{
    var tests = new Regressions<T>();
    tests.NumberAggregates_AllLengths();
    tests.NumberAggregates_IgnoreNaN_AllLengths();
    int cases = 0;
    foreach (int n in Helpers.TensorLengths)
    {
        T[] x = new T[n];
        for (int i = 0; i < n; i++)
        {
            x[i] = i % 5 == 0 ? T.NaN : T.CreateChecked((i * 37 % 83) - 41);
        }
        if (n > 2) x[n - 1] = T.NaN;
        T lo = x[0], hi = x[0], small = x[0], big = x[0];
        foreach (T v in x.AsSpan(1))
        {
            lo = T.MinNumber(lo, v);
            hi = T.MaxNumber(hi, v);
            small = T.MinMagnitudeNumber(small, v);
            big = T.MaxMagnitudeNumber(big, v);
        }
        Assert.Equal(lo, TensorPrimitives.MinNumber<T>(x));
        Assert.Equal(hi, TensorPrimitives.MaxNumber<T>(x));
        Assert.Equal(small, TensorPrimitives.MinMagnitudeNumber<T>(x));
        Assert.Equal(big, TensorPrimitives.MaxMagnitudeNumber<T>(x));
        Assert.True(T.IsNaN(TensorPrimitives.Min<T>(x)));
        Assert.True(T.IsNaN(TensorPrimitives.Max<T>(x)));
        Assert.True(T.IsNaN(TensorPrimitives.MinMagnitude<T>(x)));
        Assert.True(T.IsNaN(TensorPrimitives.MaxMagnitude<T>(x)));
        cases++;
    }
    Assert.Equal(256, cases);
    Console.WriteLine($"{typeof(T).Name}: both regressions passed, {cases} mixed-sign comparisons and ordinary propagation checks passed.");
}
