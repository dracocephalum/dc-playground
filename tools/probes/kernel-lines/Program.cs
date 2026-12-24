// What it costs a product of matrices that the columns of its first
// matrix start within a line of the cache: the same product with the
// columns on lines, over the product with the matrix as an array of the
// language lies, one element off a line and its columns its own rows
// apart. Each pair is timed in turn in one process, and the median of
// the rounds is given: a runner's speed moves from one moment to the
// next by more than what is looked for.
//
// Below one, the lines gain that much on this machine; near one, they
// gain nothing, or the library has copied the matrix onto lines itself,
// which it does for the larger shapes here.
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Dracocephalum.Numerics;

unsafe
{
    // The level is the run's to name: the plain loop's is strict
    // arithmetic, and the first above it fused.
    var isFused = Environment.GetEnvironmentVariable("PROBE_ARITHMETIC") == "fused";
    var arithmetic = isFused ? "fused" : "strict";
    Console.WriteLine($"machine {RuntimeInformation.ProcessArchitecture} {(BitConverter.IsLittleEndian ? "little-endian" : "big-endian")}");
    Console.WriteLine($"vectors 128:{Vector128.IsHardwareAccelerated} 256:{Vector256.IsHardwareAccelerated} 512:{Vector512.IsHardwareAccelerated} runtime {RuntimeInformation.FrameworkDescription}");

    // Rows, columns, products summed: what the first cache holds; then
    // more than it holds, with rows that are no whole number of vectors,
    // of few columns and of many; and a shape whose rows are.
    int[][] shapes =
    [
        [50, 50, 50], [73, 80, 80], [79, 80, 80], [100, 60, 100], [100, 100, 100], [127, 64, 100], [100, 128, 100], [150, 150, 150], [80, 80, 80],
    ];
    var kernel = new Kernel(new KernelOptions(isFused ? ArithmeticAccuracy.Medium : ArithmeticAccuracy.Basic));
    foreach (var shape in shapes)
    {
        Console.WriteLine($"lines {arithmetic} double {string.Join('x', shape)} on-lines-over-as-it-lies {Measure<double>(kernel, shape):F2}");
        Console.WriteLine($"lines {arithmetic} single {string.Join('x', shape)} on-lines-over-as-it-lies {Measure<float>(kernel, shape):F2}");
    }

    return 0;

    static double Measure<T>(Kernel kernel, int[] shape)
        where T : unmanaged, INumber<T>
    {
        const int Rounds = 9;
        const int LineBytes = 64;
        int rows = shape[0], columns = shape[1], shared = shape[2];
        var toALine = LineBytes / sizeof(T);
        var onLines = (rows + toALine - 1) / toALine * toALine;

        // The matrix twice: as it lies, and with its columns on lines.
        var held = (T*)NativeMemory.AlignedAlloc((nuint)(((rows * shared) + toALine) * sizeof(T)), LineBytes);
        var asItLies = held + 1;
        var aligned = (T*)NativeMemory.AlignedAlloc((nuint)(onLines * shared * sizeof(T)), LineBytes);
        var right = (T*)NativeMemory.AlignedAlloc((nuint)(shared * columns * sizeof(T)), LineBytes);
        var product = (T*)NativeMemory.AlignedAlloc((nuint)(rows * columns * sizeof(T)), LineBytes);
        var random = new Random(rows + (31 * columns) + (977 * shared));
        new Span<T>(aligned, onLines * shared).Clear();
        for (var column = 0; column < shared; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                asItLies[row + (column * rows)] = aligned[row + (column * onLines)] = T.CreateChecked(random.NextDouble() - 0.5);
            }
        }

        for (var index = 0; index < shared * columns; index++)
        {
            right[index] = T.CreateChecked(random.NextDouble() - 0.5);
        }

        // One plan and its workspace for the shape, as a caller keeps them.
        var plan = kernel.PlanMultiplyMatrices<T>(rows, columns, shared);
        var workspace = plan.WorkspaceBytes > 0 ? (byte*)NativeMemory.AlignedAlloc((nuint)plan.WorkspaceBytes, LineBytes) : null;
        var repetitions = (int)Math.Max(1, 3e6 / ((double)rows * columns * shared));
        var ratios = new double[Rounds];
        for (var round = -1; round < Rounds; round++)
        {
            // The order turns with the round, and the first round warms both.
            var first = round % 2 == 0;
            var one = Time(plan, workspace, first ? asItLies : aligned, first ? rows : onLines, right, product, rows, columns, shared, repetitions);
            var other = Time(plan, workspace, first ? aligned : asItLies, first ? onLines : rows, right, product, rows, columns, shared, repetitions);
            if (round >= 0)
            {
                ratios[round] = first ? other / one : one / other;
            }
        }

        NativeMemory.AlignedFree(held);
        NativeMemory.AlignedFree(aligned);
        NativeMemory.AlignedFree(right);
        NativeMemory.AlignedFree(product);
        NativeMemory.AlignedFree(workspace);
        Array.Sort(ratios);
        return ratios[Rounds / 2];
    }

    static double Time<T>(Dracocephalum.Numerics.Kernels.MatrixProductPlan plan, byte* workspace, T* left, int leftColumnStride, T* right, T* product, int rows, int columns, int shared, int repetitions)
        where T : unmanaged, INumber<T>
    {
        var started = Stopwatch.GetTimestamp();
        for (var turn = 0; turn < repetitions; turn++)
        {
            Kernel.MultiplyMatrices(plan, left, leftColumnStride, right, shared, product, rows, columns, shared, workspace);
        }

        return Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }
}
