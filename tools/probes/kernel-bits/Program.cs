// Whether a product of matrices comes to the same bits wherever it is
// worked out: for the arithmetic the process takes, each level of fused
// arithmetic and each width of vector a kernel may be held to, a set of
// shapes that reach every routine of the kernel, each product's bits
// hashed; and the same of matrices whose rows lie apart, as a section
// with a step has them. Every width is to give one hash on one machine, and every
// machine the same fingerprint.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Security.Cryptography;
using Dracocephalum.Numerics;

unsafe
{
    // Which of the two arithmetics this run takes: the plain loop's, the
    // kernel's first level, or the levels above it, each of which is
    // fused. The run says, since a kernel here is made for its level.
    var isFused = Environment.GetEnvironmentVariable("PROBE_ARITHMETIC") == "fused";
    var arithmetic = isFused ? "fused" : "strict";
    Console.WriteLine($"machine {RuntimeInformation.ProcessArchitecture} {RuntimeInformation.OSDescription.Trim()} {(BitConverter.IsLittleEndian ? "little-endian" : "big-endian")}");
    Console.WriteLine($"vectors 128:{Vector128.IsHardwareAccelerated} 256:{Vector256.IsHardwareAccelerated} 512:{Vector512.IsHardwareAccelerated} runtime {RuntimeInformation.FrameworkDescription}");

    // Rows, columns, products summed: the smallest; one element; a vector
    // on either side; products read where they lie and packed; sums of
    // several blocks, and of enough of them for their adding to be
    // compensated; and rows that fill no vector, or a narrower one.
    // An emulated machine takes the first row alone, which reaches every
    // routine but the packed ones, in a time it can keep to; the rest are
    // for the machines that are what they are.
    int[][] everywhere =
    [
        [3, 3, 3], [8, 8, 8], [1, 1, 100], [64, 1, 64], [1, 40, 50], [5, 7, 20], [20, 20, 20], [40, 1, 520], [2, 3, 2100], [7, 5, 300], [4, 8, 300],
    ];
    int[][] onMachinesAsTheyAre =
    [
        [64, 56, 64], [130, 131, 140], [100, 17, 600], [48, 40, 2100], [200, 180, 260], [199, 190, 200],
    ];
    var isEmulated = Environment.GetEnvironmentVariable("PROBE_EMULATED") == "1";
    int[][] shapes = isEmulated ? everywhere : [.. everywhere, .. onMachinesAsTheyAre];
    int[] widths = [0, 128, 256, 512];

    // How far apart the rows of the first matrix lie, and of the
    // second: together; then apart, forwards and backwards. An emulated
    // machine takes one pair that has both.
    int[][] steps = isEmulated ? [[1, 1], [-1, 2]] : [[1, 1], [2, 1], [1, 3], [-1, 2]];
    ArithmeticAccuracy[] levels = isFused
        ? [ArithmeticAccuracy.Medium, ArithmeticAccuracy.High, ArithmeticAccuracy.Higher, ArithmeticAccuracy.Highest]
        : [ArithmeticAccuracy.Basic];
    using var all = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    using var taken = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    var failures = 0;
    foreach (var level in levels)
    {
        foreach (var shape in shapes)
        {
            foreach (var type in new[] { "double", "single" })
            {
                foreach (var step in steps)
                {
                    var what = $"{arithmetic} {(isFused ? level.ToString() : "-")} {type} {string.Join('x', shape)}{(step[0] == 1 && step[1] == 1 ? string.Empty : $" apart {step[0]} {step[1]}")}";
                    string? first = null;
                    foreach (var width in widths)
                    {
                        var kernel = new Kernel(new KernelOptions(level, width));
                        var hash = type == "double" ? Multiply<double>(kernel, shape, step[0], step[1]) : Multiply<float>(kernel, shape, step[0], step[1]);
                        first ??= hash;
                        if (hash != first)
                        {
                            failures++;
                            Console.WriteLine($"DIFFERS {what} at {width} bits: {hash[..16]} against {first[..16]}");
                        }
                    }

                    Console.WriteLine($"same bits {what} {first![..16]}");
                    all.AppendData(Convert.FromHexString(first));
                    if (Array.IndexOf(everywhere, shape) >= 0 && step is [1, 1] or [-1, 2])
                    {
                        taken.AppendData(Convert.FromHexString(first));
                    }
                }
            }
        }
    }

    Console.WriteLine($"same fingerprint {arithmetic} of-the-shapes-taken-everywhere {Convert.ToHexString(taken.GetHashAndReset())}");
    if (!isEmulated)
    {
        Console.WriteLine($"same fingerprint {arithmetic} of-every-shape {Convert.ToHexString(all.GetHashAndReset())}");
    }

    return failures == 0 ? 0 : 1;

    // One product, of values that span sixty powers of two and both
    // signs, so that a sum taken in another order comes to other bits;
    // its bits hashed in one byte order whatever the machine's. Where a
    // step is not one the rows of that matrix lie so far apart, backwards
    // where it is below zero, with what is no number between them.
    static string Multiply<T>(Kernel kernel, int[] shape, int leftStep, int rightStep)
        where T : unmanaged, System.Numerics.IBinaryFloatingPointIeee754<T>
    {
        int rows = shape[0], columns = shape[1], shared = shape[2];
        var state = (ulong)((rows * 1_000_003L) + (columns * 10_007L) + shared);
        var left = new T[rows * shared];
        var right = new T[shared * columns];
        var product = new T[rows * columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = Next<T>(ref state);
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = Next<T>(ref state);
        }

        if (leftStep == 1 && rightStep == 1)
        {
            fixed (T* l = left, r = right, p = product)
            {
                Take(kernel, l, 1, rows, r, 1, shared, p, rows, columns, shared);
            }
        }
        else
        {
            var leftGap = Math.Abs(leftStep);
            var rightGap = Math.Abs(rightStep);
            var leftApart = new T[rows * leftGap * shared];
            var rightApart = new T[shared * rightGap * columns];
            Array.Fill(leftApart, T.NaN);
            Array.Fill(rightApart, T.NaN);
            for (var column = 0; column < shared; column++)
            {
                for (var row = 0; row < rows; row++)
                {
                    leftApart[((leftStep > 0 ? row : rows - 1 - row) * leftGap) + (column * rows * leftGap)] = left[row + (column * rows)];
                }
            }

            for (var column = 0; column < columns; column++)
            {
                for (var row = 0; row < shared; row++)
                {
                    rightApart[((rightStep > 0 ? row : shared - 1 - row) * rightGap) + (column * shared * rightGap)] = right[row + (column * shared)];
                }
            }

            fixed (T* l = leftApart, r = rightApart, p = product)
            {
                var firstOfLeft = leftStep > 0 ? l : l + ((rows - 1) * leftGap);
                var firstOfRight = rightStep > 0 ? r : r + ((shared - 1) * rightGap);
                Take(kernel, firstOfLeft, leftStep, (long)rows * leftGap, firstOfRight, rightStep, (long)shared * rightGap, p, rows, columns, shared);
            }
        }

        Span<byte> bytes = stackalloc byte[8];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var value in product)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, BitConverter.DoubleToUInt64Bits(double.CreateChecked(value)));
            hash.AppendData(bytes);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    // The product as the kernel gives it to a caller: a plan for the
    // shape, the workspace the plan asks for, and the call that takes
    // rows that lie together or the one that takes how they lie.
    static void Take<T>(Kernel kernel, T* left, int leftStep, long leftColumn, T* right, int rightStep, long rightColumn, T* product, int rows, int columns, int shared)
        where T : unmanaged, System.Numerics.INumber<T>
    {
        var plan = kernel.PlanMultiplyMatrices<T>(rows, columns, shared);
        var isTogether = leftStep == 1 && rightStep == 1;
        var bytes = isTogether ? plan.WorkspaceBytes : Kernel.GetWorkspaceBytes<T>(plan, leftStep, rightStep, rows, columns, shared);
        var workspace = bytes > 0 ? (byte*)NativeMemory.AlignedAlloc((nuint)bytes, 64) : null;
        if (isTogether)
        {
            Kernel.MultiplyMatrices(plan, left, leftColumn, right, rightColumn, product, rows, columns, shared, workspace);
        }
        else
        {
            Kernel.MultiplyMatrices(plan, left, leftStep, leftColumn, right, rightStep, rightColumn, product, rows, columns, shared, workspace);
        }

        NativeMemory.AlignedFree(workspace);
    }

    // SplitMix64, and of its bits a value of either sign between two to
    // the minus thirty and two to the thirty: the same on every machine.
    static T Next<T>(ref ulong state)
        where T : unmanaged, System.Numerics.IBinaryFloatingPointIeee754<T>
    {
        state += 0x9E3779B97F4A7C15UL;
        var mixed = state;
        mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
        mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
        mixed ^= mixed >> 31;
        var fraction = 1.0 + ((mixed >> 12) / (double)(1UL << 52));
        var exponent = (int)((mixed >> 4) & 63) - 30;
        var value = Math.ScaleB(fraction, exponent) * ((mixed & 1) == 0 ? 1 : -1);
        return T.CreateChecked(value);
    }
}
