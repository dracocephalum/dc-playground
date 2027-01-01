// What a function of the library costs a program before the runtime has
// compiled it in full, beside what it costs after: the sine rounded
// correctly, and the sine and the cosine at once, each against the
// platform's own, which is the system's library and is compiled already.
// A method is first compiled quickly and without optimization, and in
// full only once it has been called thirty times and the runtime has
// then seen a tenth of a second pass with nothing new compiled; a program
// that keeps meeting new code can run a function in its first form for
// most of its life.
// Three ways of reaching each function are timed in turn, from callers
// that are themselves compiled quickly: the platform's; the library's as
// it is; and the library's through a method marked to be compiled in full
// at its first call, which is what the library could mark its own with.
// The run named never-promoted holds the full compilation back for the
// whole run, so that it times the first form; the other lets it come, and
// times what is there after a second of calls.
// It reads nothing of the machine, and of the library only what it offers
// its callers.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dracocephalum.Numerics;

const int Count = 50_000;
const int Rounds = 15;

Console.WriteLine("same probe first-calls 1");
Console.WriteLine($"system {RuntimeInformation.RuntimeIdentifier} {RuntimeInformation.ProcessArchitecture} {RuntimeInformation.FrameworkDescription}");

// Numbers a turn or two either side of nothing, made the same everywhere.
var numbers = new double[Count];
var state = 1UL;
for (var index = 0; index < Count; index++)
{
    state = (state * 6364136223846793005UL) + 1442695040888963407UL;
    numbers[index] = ((state >> 11) * (1.0 / (1UL << 53)) * 20.0) - 10.0;
}

// Where the full compilation is let come, it is given the calls and the
// time it asks for before anything is timed.
var isHeldBack = Environment.GetEnvironmentVariable("DOTNET_TC_CallCountingDelayMs") is { Length: > 0 };
if (!isHeldBack)
{
    var warm = Stopwatch.StartNew();
    while (warm.ElapsedMilliseconds < 1500)
    {
        for (var way = 0; way < Ways.Names.Length; way++)
        {
            Ways.Sum(way, numbers);
            Ways.SumBoth(way, numbers);
        }

        Thread.Sleep(20);
    }
}

Report("sine", Ways.Sum);
Report("sine and cosine at once", Ways.SumBoth);

void Report(string what, Func<int, double[], double> sum)
{
    // Each way in turn, round after round, and of each its fastest round.
    var fastest = new double[Ways.Names.Length];
    Array.Fill(fastest, double.MaxValue);
    var sums = new double[Ways.Names.Length];
    for (var round = 0; round < Rounds; round++)
    {
        for (var way = 0; way < Ways.Names.Length; way++)
        {
            var watch = Stopwatch.StartNew();
            sums[way] = sum(way, numbers);
            fastest[way] = Math.Min(fastest[way], watch.Elapsed.TotalNanoseconds / Count);
        }
    }

    if (sums[1] != sums[2])
    {
        Console.WriteLine($"The two ways of reaching the library's {what} gave different sums.");
        Environment.Exit(1);
    }

    for (var way = 0; way < Ways.Names.Length; way++)
    {
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{what}, {Ways.Names[way]}: {fastest[way]:F1} ns a call, {fastest[way] / fastest[0]:F2} of the platform's"));
    }
}

/// <summary>The three ways of reaching a function, each from a caller of its own that is never written in line.</summary>
internal static class Ways
{
    /// <summary>What each way is, in the order the methods take them by number.</summary>
    public static readonly string[] Names = ["the platform's", "the library's as it is", "the library's compiled in full at once"];

    /// <summary>Adds up the sines of some numbers, each reached one way.</summary>
    /// <param name="way">Which way, by its place among the names.</param>
    /// <param name="numbers">The numbers.</param>
    /// <returns>The sum.</returns>
    public static double Sum(int way, double[] numbers)
    {
        var sum = 0.0;
        switch (way)
        {
            case 0:
                foreach (var number in numbers)
                {
                    sum += CallPlatform(number);
                }

                break;
            case 1:
                foreach (var number in numbers)
                {
                    sum += CallLibrary(number);
                }

                break;
            default:
                foreach (var number in numbers)
                {
                    sum += CallCompiledInFull(number);
                }

                break;
        }

        return sum;
    }

    /// <summary>Adds up the sines and the cosines of some numbers, each pair reached one way.</summary>
    /// <param name="way">Which way, by its place among the names.</param>
    /// <param name="numbers">The numbers.</param>
    /// <returns>The sum.</returns>
    public static double SumBoth(int way, double[] numbers)
    {
        var sum = 0.0;
        switch (way)
        {
            case 0:
                foreach (var number in numbers)
                {
                    sum += CallPlatformBoth(number);
                }

                break;
            case 1:
                foreach (var number in numbers)
                {
                    sum += CallLibraryBoth(number);
                }

                break;
            default:
                foreach (var number in numbers)
                {
                    sum += CallCompiledInFullBoth(number);
                }

                break;
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double CallPlatform(double x) => Math.Sin(x);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double CallLibrary(double x) => ElementaryFunctions.Sin(x);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double CallCompiledInFull(double x) => GiveSineCompiledInFull(x);

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static double GiveSineCompiledInFull(double x) => ElementaryFunctions.Sin(x);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double CallPlatformBoth(double x)
    {
        var (sine, cosine) = Math.SinCos(x);
        return sine + cosine;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double CallLibraryBoth(double x)
    {
        var (sine, cosine) = ElementaryFunctions.SinCos(x);
        return sine + cosine;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double CallCompiledInFullBoth(double x)
    {
        var (sine, cosine) = GiveBothCompiledInFull(x);
        return sine + cosine;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static (double Sine, double Cosine) GiveBothCompiledInFull(double x) => ElementaryFunctions.SinCos(x);
}
