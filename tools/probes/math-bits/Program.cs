// Whether the functions of mathematics the platform gives, which it takes
// from each system's own library, give the same bits on every system: the
// sine, the exponential and their like, in double and in single precision,
// each over values made the same way everywhere. It says a fingerprint of
// what each function gave, which the comparison holds against every other
// runner's, and writes the bits themselves to a file beside it, so that
// two systems that differ can be counted value by value afterwards.
// It asks as well whether the platform's call for a sine and a cosine at
// once gives what the two calls give, and what it is worth; and what the
// platform's own functions over vectors give, which are no system's.
// It reads nothing of the machine but what its processor can do, and
// nothing of the library checked out beside it, which a probe has to name
// one of.
using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

const int Count = 50_000;

Console.WriteLine("same probe math-bits 1");
Console.WriteLine($"system {RuntimeInformation.RuntimeIdentifier} {RuntimeInformation.ProcessArchitecture} {RuntimeInformation.FrameworkDescription}");
Console.WriteLine($"processor-can fma:{Fma.IsSupported} avx2:{Avx2.IsSupported} avx512:{Avx512F.IsSupported} neon:{AdvSimd.IsSupported}");

(string Name, Func<double, double, double> Function, Func<Values, (double X, double Y)> Take)[] ofDouble =
[
    ("sin", (x, _) => Math.Sin(x), values => (values.Between(-10, 10), 0)),
    ("sin-far", (x, _) => Math.Sin(x), values => (values.Between(-1e6, 1e6), 0)),
    ("sin-huge", (x, _) => Math.Sin(x), values => (values.AcrossMagnitudes(1e6, 1e300), 0)),
    ("cos", (x, _) => Math.Cos(x), values => (values.Between(-10, 10), 0)),
    ("cos-far", (x, _) => Math.Cos(x), values => (values.Between(-1e6, 1e6), 0)),
    ("tan", (x, _) => Math.Tan(x), values => (values.Between(-10, 10), 0)),
    ("asin", (x, _) => Math.Asin(x), values => (values.Between(-1, 1), 0)),
    ("acos", (x, _) => Math.Acos(x), values => (values.Between(-1, 1), 0)),
    ("atan", (x, _) => Math.Atan(x), values => (values.AcrossMagnitudes(1e-6, 1e6), 0)),
    ("atan2", Math.Atan2, values => (values.AcrossMagnitudes(1e-6, 1e6), values.AcrossMagnitudes(1e-6, 1e6))),
    ("exp", (x, _) => Math.Exp(x), values => (values.Between(-700, 700), 0)),
    ("exp-near", (x, _) => Math.Exp(x), values => (values.Between(-2, 2), 0)),
    ("log", (x, _) => Math.Log(x), values => (Math.Abs(values.AcrossMagnitudes(1e-300, 1e300)), 0)),
    ("log-near", (x, _) => Math.Log(x), values => (values.Between(0.5, 2), 0)),
    ("log10", (x, _) => Math.Log10(x), values => (Math.Abs(values.AcrossMagnitudes(1e-300, 1e300)), 0)),
    ("pow", Math.Pow, values => (values.Between(0.01, 100), values.Between(-20, 20))),
    ("pow-squares", Math.Pow, values => (values.Between(-1e3, 1e3), 2)),
    ("sinh", (x, _) => Math.Sinh(x), values => (values.Between(-20, 20), 0)),
    ("cosh", (x, _) => Math.Cosh(x), values => (values.Between(-20, 20), 0)),
    ("tanh", (x, _) => Math.Tanh(x), values => (values.Between(-20, 20), 0)),
    ("sqrt", (x, _) => Math.Sqrt(x), values => (Math.Abs(values.AcrossMagnitudes(1e-300, 1e300)), 0)),
    ("cbrt", (x, _) => Math.Cbrt(x), values => (values.AcrossMagnitudes(1e-300, 1e300), 0)),
    ("sincos-sin", (x, _) => Math.SinCos(x).Sin, values => (values.Between(-10, 10), 0)),
    ("sincos-cos", (x, _) => Math.SinCos(x).Cos, values => (values.Between(-10, 10), 0)),
    ("vector-sin", (x, _) => Vector128.Sin(Vector128.Create(x)).ToScalar(), values => (values.Between(-10, 10), 0)),
    ("vector-cos", (x, _) => Vector128.Cos(Vector128.Create(x)).ToScalar(), values => (values.Between(-10, 10), 0)),
    ("vector-exp", (x, _) => Vector128.Exp(Vector128.Create(x)).ToScalar(), values => (values.Between(-700, 700), 0)),
    ("vector-log", (x, _) => Vector128.Log(Vector128.Create(x)).ToScalar(), values => (Math.Abs(values.AcrossMagnitudes(1e-300, 1e300)), 0)),
];

(string Name, Func<float, float, float> Function, Func<Values, (double X, double Y)> Take)[] ofSingle =
[
    ("sinf", (x, _) => MathF.Sin(x), values => (values.Between(-10, 10), 0)),
    ("cosf", (x, _) => MathF.Cos(x), values => (values.Between(-10, 10), 0)),
    ("tanf", (x, _) => MathF.Tan(x), values => (values.Between(-10, 10), 0)),
    ("asinf", (x, _) => MathF.Asin(x), values => (values.Between(-1, 1), 0)),
    ("acosf", (x, _) => MathF.Acos(x), values => (values.Between(-1, 1), 0)),
    ("atanf", (x, _) => MathF.Atan(x), values => (values.AcrossMagnitudes(1e-6, 1e6), 0)),
    ("atan2f", MathF.Atan2, values => (values.AcrossMagnitudes(1e-6, 1e6), values.AcrossMagnitudes(1e-6, 1e6))),
    ("expf", (x, _) => MathF.Exp(x), values => (values.Between(-80, 80), 0)),
    ("logf", (x, _) => MathF.Log(x), values => (Math.Abs(values.AcrossMagnitudes(1e-30, 1e30)), 0)),
    ("log10f", (x, _) => MathF.Log10(x), values => (Math.Abs(values.AcrossMagnitudes(1e-30, 1e30)), 0)),
    ("powf", MathF.Pow, values => (values.Between(0.01, 100), values.Between(-10, 10))),
    ("sinhf", (x, _) => MathF.Sinh(x), values => (values.Between(-20, 20), 0)),
    ("coshf", (x, _) => MathF.Cosh(x), values => (values.Between(-20, 20), 0)),
    ("tanhf", (x, _) => MathF.Tanh(x), values => (values.Between(-20, 20), 0)),
];

// Every function's bits, in the order of the two lists: eight bytes a
// value for the first and four for the second, the least significant
// byte first whatever the machine.
var label = Environment.GetEnvironmentVariable("RUNNER_LABEL") ?? "local";
var bits = new byte[(ofDouble.Length * Count * 8) + (ofSingle.Length * Count * 4)];
var at = 0;
var seed = 1UL;
foreach (var (name, function, take) in ofDouble)
{
    var values = new Values(seed++);
    ulong fingerprint = 14695981039346656037;
    for (var index = 0; index < Count; index++)
    {
        var (x, y) = take(values);
        var result = BitConverter.DoubleToUInt64Bits(function(x, y));
        BinaryPrimitives.WriteUInt64LittleEndian(bits.AsSpan(at), result);
        at += 8;
        fingerprint = (fingerprint ^ result) * 1099511628211;
    }

    Console.WriteLine($"same bits {name} {fingerprint:x16}");
}

foreach (var (name, function, take) in ofSingle)
{
    var values = new Values(seed++);
    ulong fingerprint = 14695981039346656037;
    for (var index = 0; index < Count; index++)
    {
        var (x, y) = take(values);
        var result = BitConverter.SingleToUInt32Bits(function((float)x, (float)y));
        BinaryPrimitives.WriteUInt32LittleEndian(bits.AsSpan(at), result);
        at += 4;
        fingerprint = (fingerprint ^ result) * 1099511628211;
    }

    Console.WriteLine($"same bits {name} {fingerprint:x16}");
}

File.WriteAllBytes($"bits-{label}.bin", bits);
Console.WriteLine($"functions {string.Join(' ', ofDouble.Select(one => one.Name))} | {string.Join(' ', ofSingle.Select(one => one.Name))}");

// The call for both at once against the two calls: how many of the values
// differ, which on one machine is to be none, and the time of the one to
// the two, taken in turn in this one process.
var differing = 0;
var inputs = new double[Count];
var source = new Values(99);
for (var index = 0; index < Count; index++)
{
    inputs[index] = source.Between(-10, 10);
    var (sine, cosine) = Math.SinCos(inputs[index]);
    if (BitConverter.DoubleToUInt64Bits(sine) != BitConverter.DoubleToUInt64Bits(Math.Sin(inputs[index]))
        || BitConverter.DoubleToUInt64Bits(cosine) != BitConverter.DoubleToUInt64Bits(Math.Cos(inputs[index])))
    {
        differing++;
    }
}

Console.WriteLine($"sincos-differs-from-two-calls {differing.ToString(CultureInfo.InvariantCulture)} of {Count.ToString(CultureInfo.InvariantCulture)}");

const int Rounds = 15;
var ratios = new double[Rounds];
var together = new double[Rounds];
var apart = new double[Rounds];
var kept = 0.0;
for (var round = -1; round < Rounds; round++)
{
    var started = Stopwatch.GetTimestamp();
    for (var index = 0; index < Count; index++)
    {
        kept += Math.Sin(inputs[index]) + Math.Cos(inputs[index]);
    }

    var two = Stopwatch.GetElapsedTime(started).TotalNanoseconds / Count;
    started = Stopwatch.GetTimestamp();
    for (var index = 0; index < Count; index++)
    {
        var (sine, cosine) = Math.SinCos(inputs[index]);
        kept += sine + cosine;
    }

    var one = Stopwatch.GetElapsedTime(started).TotalNanoseconds / Count;
    if (round >= 0)
    {
        (apart[round], together[round], ratios[round]) = (two, one, one / two);
    }
}

GC.KeepAlive(kept);
Array.Sort(ratios);
Array.Sort(together);
Array.Sort(apart);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"sincos-time two-calls:{apart[Rounds / 2]:F1} ns one-call:{together[Rounds / 2]:F1} ns one-to-two:{ratios[Rounds / 2]:F2} ({ratios[0]:F2} to {ratios[Rounds - 1]:F2})"));
return 0;

/// <summary>Values made the same way on every machine: a generator of whole numbers, and nothing of the system's.</summary>
internal sealed class Values(ulong seed)
{
    private ulong _state = (seed * 0x9E3779B97F4A7C15) | 1;

    /// <summary>One between two bounds, each as likely as another.</summary>
    public double Between(double low, double high) => low + ((high - low) * NextUnit());

    /// <summary>One of either sign whose size is between two bounds, each magnitude as likely as another.</summary>
    public double AcrossMagnitudes(double low, double high)
    {
        // The exponent is taken evenly, by a power of two worked out
        // exactly, and never by a function a system could give otherwise.
        var lowExponent = Math.ILogB(low);
        var highExponent = Math.ILogB(high);
        var exponent = lowExponent + (int)(NextUnit() * (highExponent - lowExponent));
        var size = Math.ScaleB(1 + NextUnit(), exponent);
        return (Next() & 1) == 0 ? size : -size;
    }

    private double NextUnit() => (Next() >> 11) * (1.0 / (1UL << 53));

    private ulong Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 7;
        _state ^= _state << 17;
        return _state;
    }
}
