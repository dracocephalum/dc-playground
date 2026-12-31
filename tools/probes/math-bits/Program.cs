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
// Where a library of functions rounded correctly is beside it, one a
// third party ported from the CORE-MATH project, each function is held
// against that too: how many of its values differ and by how many steps,
// what the library's own bits are, which are to be the same everywhere,
// and the time of the library's function to the system's.
// It reads nothing of the machine but what its processor can do, and
// nothing of the library checked out beside it, which a probe has to name
// one of.
using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

const int Count = 50_000;

Console.WriteLine("same probe math-bits 2");
Console.WriteLine($"system {RuntimeInformation.RuntimeIdentifier} {RuntimeInformation.ProcessArchitecture} {RuntimeInformation.FrameworkDescription}");
Console.WriteLine($"processor-can fma:{Fma.IsSupported} avx2:{Avx2.IsSupported} avx512:{Avx512F.IsSupported} neon:{AdvSimd.IsSupported}");

// Asked only to hold the library's functions against what the originals
// gave of their hardest numbers: for each function named, a file of each
// number and what it gave, as their bits.
if (Environment.GetEnvironmentVariable("PROBE_HARD") is { Length: > 0 } hard)
{
    var isAllRight = true;
    foreach (var entry in hard.Split('|', StringSplitOptions.RemoveEmptyEntries))
    {
        var (function, file) = (entry[..entry.IndexOf(':')], entry[(entry.IndexOf(':') + 1)..]);
        var pairs = File.ReadAllBytes(file);
        var width = function == "sincos" ? 24 : 16;
        var (cases, wrong) = (0, 0);
        for (var offset = 0; offset + width <= pairs.Length; offset += width)
        {
            var number = BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(pairs.AsSpan(offset)));
            var expected = BinaryPrimitives.ReadUInt64LittleEndian(pairs.AsSpan(offset + 8));
            bool isSame;
            if (function == "sincos")
            {
                var (sine, cosine) = Dracocephalum.Numerics.ElementaryFunctions.SinCos(number);
                isSame = BitConverter.DoubleToUInt64Bits(sine) == expected
                    && BitConverter.DoubleToUInt64Bits(cosine) == BinaryPrimitives.ReadUInt64LittleEndian(pairs.AsSpan(offset + 16));
            }
            else
            {
                var given = function == "sin" ? Dracocephalum.Numerics.ElementaryFunctions.Sin(number) : Dracocephalum.Numerics.ElementaryFunctions.Cos(number);
                isSame = BitConverter.DoubleToUInt64Bits(given) == expected;
            }

            cases++;
            if (!isSame && wrong++ < 5)
            {
                Console.WriteLine($"hard {function} differs at {BitConverter.DoubleToUInt64Bits(number):x16}");
            }
        }

        Console.WriteLine($"hard {function} cases:{cases} differ:{wrong}");
        isAllRight &= wrong == 0;
    }

    return isAllRight ? 0 : 1;
}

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
var reference = Reference.Load();
Console.WriteLine($"reference {reference.Description}");
var exact = new byte[(ofDouble.Length * Count * 8) + (ofSingle.Length * Count * 4)];
var timed = new List<(string Name, double[] X, double[] Y, Func<double, double, double> System, Func<double, double, double> Exact)>();
var bits = new byte[(ofDouble.Length * Count * 8) + (ofSingle.Length * Count * 4)];
var at = 0;
var seed = 1UL;
foreach (var (name, function, take) in ofDouble)
{
    var values = new Values(seed++);
    var correct = reference.FindDouble(name);
    var (xs, ys) = (new double[Count], new double[Count]);
    ulong fingerprint = 14695981039346656037;
    ulong fingerprintOfExact = 14695981039346656037;
    var (differing, furthest) = (0, 0UL);
    for (var index = 0; index < Count; index++)
    {
        var (x, y) = take(values);
        (xs[index], ys[index]) = (x, y);
        var result = BitConverter.DoubleToUInt64Bits(function(x, y));
        BinaryPrimitives.WriteUInt64LittleEndian(bits.AsSpan(at), result);
        if (correct is not null)
        {
            var right = BitConverter.DoubleToUInt64Bits(correct(x, y));
            BinaryPrimitives.WriteUInt64LittleEndian(exact.AsSpan(at), right);
            fingerprintOfExact = (fingerprintOfExact ^ right) * 1099511628211;
            if (right != result)
            {
                differing++;
                furthest = Math.Max(furthest, right > result ? right - result : result - right);
            }
        }

        at += 8;
        fingerprint = (fingerprint ^ result) * 1099511628211;
    }

    Console.WriteLine($"same bits {name} {fingerprint:x16}");
    if (correct is not null)
    {
        Console.WriteLine($"same exact {name} {fingerprintOfExact:x16}");
        Console.WriteLine($"from-exact {name} differ:{differing} furthest:{furthest}");
        timed.Add((name, xs, ys, function, correct));
    }

    // The library's own sine and cosine, which are to be the same bits as
    // those rounded correctly, timed against the system's.
    if (name is "sin" or "sin-far" or "sin-huge" or "cos" or "cos-far")
    {
        Func<double, double> ours = name.StartsWith("sin", StringComparison.Ordinal) ? Dracocephalum.Numerics.ElementaryFunctions.Sin : Dracocephalum.Numerics.ElementaryFunctions.Cos;
        var off = 0;
        for (var index = 0; index < Count; index++)
        {
            off += correct is not null && BitConverter.DoubleToUInt64Bits(ours(xs[index])) != BitConverter.DoubleToUInt64Bits(correct(xs[index], 0)) ? 1 : 0;
        }

        Console.WriteLine($"ours {name} differs-from-exact:{off}");
        timed.Add((name + "-ours", xs, ys, function, (x, _) => ours(x)));
    }
}

foreach (var (name, function, take) in ofSingle)
{
    var values = new Values(seed++);
    var correct = reference.FindSingle(name);
    ulong fingerprint = 14695981039346656037;
    ulong fingerprintOfExact = 14695981039346656037;
    var (differing, furthest) = (0, 0U);
    for (var index = 0; index < Count; index++)
    {
        var (x, y) = take(values);
        var result = BitConverter.SingleToUInt32Bits(function((float)x, (float)y));
        BinaryPrimitives.WriteUInt32LittleEndian(bits.AsSpan(at), result);
        if (correct is not null)
        {
            var right = BitConverter.SingleToUInt32Bits(correct((float)x, (float)y));
            BinaryPrimitives.WriteUInt32LittleEndian(exact.AsSpan(at), right);
            fingerprintOfExact = (fingerprintOfExact ^ right) * 1099511628211;
            if (right != result)
            {
                differing++;
                furthest = Math.Max(furthest, right > result ? right - result : result - right);
            }
        }

        at += 4;
        fingerprint = (fingerprint ^ result) * 1099511628211;
    }

    Console.WriteLine($"same bits {name} {fingerprint:x16}");
    if (correct is not null)
    {
        Console.WriteLine($"same exact {name} {fingerprintOfExact:x16}");
        Console.WriteLine($"from-exact {name} differ:{differing} furthest:{furthest}");
    }
}

File.WriteAllBytes($"bits-{label}.bin", bits);
if (reference.IsThere)
{
    File.WriteAllBytes($"exact-{label}.bin", exact);
}

// The time of each function rounded correctly to the system's own, both
// called the same way, in turn, round after round, in this one process.
foreach (var (name, xs, ys, system, correct) in timed)
{
    const int TimedRounds = 9;
    var (ofSystem, ofExact, ofRatio) = (new double[TimedRounds], new double[TimedRounds], new double[TimedRounds]);
    var sum = 0.0;
    for (var round = -1; round < TimedRounds; round++)
    {
        var began = Stopwatch.GetTimestamp();
        for (var index = 0; index < Count; index++)
        {
            sum += system(xs[index], ys[index]);
        }

        var first = Stopwatch.GetElapsedTime(began).TotalNanoseconds / Count;
        began = Stopwatch.GetTimestamp();
        for (var index = 0; index < Count; index++)
        {
            sum += correct(xs[index], ys[index]);
        }

        var second = Stopwatch.GetElapsedTime(began).TotalNanoseconds / Count;
        if (round >= 0)
        {
            (ofSystem[round], ofExact[round], ofRatio[round]) = (first, second, second / first);
        }
    }

    GC.KeepAlive(sum);
    Array.Sort(ofSystem);
    Array.Sort(ofExact);
    Array.Sort(ofRatio);
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"time {name} system:{ofSystem[TimedRounds / 2]:F1} ns exact:{ofExact[TimedRounds / 2]:F1} ns exact-to-system:{ofRatio[TimedRounds / 2]:F2} ({ofRatio[0]:F2} to {ofRatio[TimedRounds - 1]:F2})"));
}

Console.WriteLine($"functions {string.Join(' ', ofDouble.Select(one => one.Name))} | {string.Join(' ', ofSingle.Select(one => one.Name))}");

// The call for both at once against the two calls: how many of the values
// differ, which on one machine is to be none, and the time of the one to
// the two, taken in turn in this one process.
var apartFromTwo = 0;
var inputs = new double[Count];
var source = new Values(99);
for (var index = 0; index < Count; index++)
{
    inputs[index] = source.Between(-10, 10);
    var (sine, cosine) = Math.SinCos(inputs[index]);
    if (BitConverter.DoubleToUInt64Bits(sine) != BitConverter.DoubleToUInt64Bits(Math.Sin(inputs[index]))
        || BitConverter.DoubleToUInt64Bits(cosine) != BitConverter.DoubleToUInt64Bits(Math.Cos(inputs[index])))
    {
        apartFromTwo++;
    }
}

Console.WriteLine($"sincos-differs-from-two-calls {apartFromTwo.ToString(CultureInfo.InvariantCulture)} of {Count.ToString(CultureInfo.InvariantCulture)}");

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

// The library's call for both at once against the system's, and against
// the library's two calls: in turn, round after round.
var (ofSystemPair, ofOurPair, ofOurTwo) = (new double[Rounds], new double[Rounds], new double[Rounds]);
for (var round = -1; round < Rounds; round++)
{
    var started = Stopwatch.GetTimestamp();
    for (var index = 0; index < Count; index++)
    {
        var (sine, cosine) = Math.SinCos(inputs[index]);
        kept += sine + cosine;
    }

    var system = Stopwatch.GetElapsedTime(started).TotalNanoseconds / Count;
    started = Stopwatch.GetTimestamp();
    for (var index = 0; index < Count; index++)
    {
        var (sine, cosine) = Dracocephalum.Numerics.ElementaryFunctions.SinCos(inputs[index]);
        kept += sine + cosine;
    }

    var pair = Stopwatch.GetElapsedTime(started).TotalNanoseconds / Count;
    started = Stopwatch.GetTimestamp();
    for (var index = 0; index < Count; index++)
    {
        kept += Dracocephalum.Numerics.ElementaryFunctions.Sin(inputs[index]) + Dracocephalum.Numerics.ElementaryFunctions.Cos(inputs[index]);
    }

    var two = Stopwatch.GetElapsedTime(started).TotalNanoseconds / Count;
    if (round >= 0)
    {
        (ofSystemPair[round], ofOurPair[round], ofOurTwo[round]) = (system, pair, two);
    }
}

Array.Sort(ofSystemPair);
Array.Sort(ofOurPair);
Array.Sort(ofOurTwo);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"sincos-ours system-one-call:{ofSystemPair[Rounds / 2]:F1} ns ours-one-call:{ofOurPair[Rounds / 2]:F1} ns ours-two-calls:{ofOurTwo[Rounds / 2]:F1} ns ours-to-system:{ofOurPair[Rounds / 2] / ofSystemPair[Rounds / 2]:F2}"));

// The library's sine and cosine against the system's, each called outright
// and not by way of a delegate, which costs the same whoever is called and
// so hides a part of what is saved: in turn, round after round.
var direct = new double[4][];
for (var which = 0; which < 4; which++)
{
    direct[which] = new double[Rounds];
}

for (var round = -1; round < Rounds; round++)
{
    for (var which = 0; which < 4; which++)
    {
        var started = Stopwatch.GetTimestamp();
        switch (which)
        {
            case 0:
                for (var index = 0; index < Count; index++)
                {
                    kept += Math.Sin(inputs[index]);
                }

                break;
            case 1:
                for (var index = 0; index < Count; index++)
                {
                    kept += Dracocephalum.Numerics.ElementaryFunctions.Sin(inputs[index]);
                }

                break;
            case 2:
                for (var index = 0; index < Count; index++)
                {
                    kept += Math.Cos(inputs[index]);
                }

                break;
            default:
                for (var index = 0; index < Count; index++)
                {
                    kept += Dracocephalum.Numerics.ElementaryFunctions.Cos(inputs[index]);
                }

                break;
        }

        if (round >= 0)
        {
            direct[which][round] = Stopwatch.GetElapsedTime(started).TotalNanoseconds / Count;
        }
    }
}

foreach (var times in direct)
{
    Array.Sort(times);
}

Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"direct sin system:{direct[0][Rounds / 2]:F1} ns ours:{direct[1][Rounds / 2]:F1} ns ours-to-system:{direct[1][Rounds / 2] / direct[0][Rounds / 2]:F2}"));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"direct cos system:{direct[2][Rounds / 2]:F1} ns ours:{direct[3][Rounds / 2]:F1} ns ours-to-system:{direct[3][Rounds / 2] / direct[2][Rounds / 2]:F2}"));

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

/// <summary>
/// A library of functions rounded correctly, where one is beside the
/// probe: found by its file and asked by the names of its functions, so
/// that the probe is built and run the same where there is none.
/// </summary>
internal sealed class Reference
{
    private readonly Type[] _types;

    private Reference(Type[] types, string description)
    {
        _types = types;
        Description = description;
    }

    public string Description { get; }

    public bool IsThere => _types.Length > 0;

    public static Reference Load()
    {
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "*CoreMath*.dll"))
        {
            var assembly = Assembly.LoadFrom(file);
            var types = assembly.GetExportedTypes();
            var name = assembly.GetName();
            var listed = string.Join(' ', types.Select(type => $"{type.Name}:{type.GetMethods(BindingFlags.Public | BindingFlags.Static).Select(method => method.Name).Distinct().Count()}"));
            return new Reference(types, $"{name.Name} {name.Version} types {listed}");
        }

        return new Reference([], "none");
    }

    public Func<double, double, double>? FindDouble(string name) => Find<double>(name);

    public Func<float, float, float>? FindSingle(string name) => Find<float>(name.TrimEnd('f'));

    // The library's function of a name the probe gives a function: its
    // first part, with a capital, taking one number or two.
    private Func<T, T, T>? Find<T>(string name)
    {
        var word = name.Split('-') is ["sincos" or "vector", var part] ? part : name.Split('-')[0];
        if (word == "sqrt")
        {
            return null;
        }

        var wanted = char.ToUpperInvariant(word[0]) + word[1..];
        foreach (var type in _types)
        {
            if (type.GetMethod(wanted, BindingFlags.Public | BindingFlags.Static, [typeof(T), typeof(T)]) is { } two && two.ReturnType == typeof(T))
            {
                return two.CreateDelegate<Func<T, T, T>>();
            }

            if (type.GetMethod(wanted, BindingFlags.Public | BindingFlags.Static, [typeof(T)]) is { } one && one.ReturnType == typeof(T))
            {
                var function = one.CreateDelegate<Func<T, T>>();
                return (x, _) => function(x);
            }
        }

        return null;
    }
}
