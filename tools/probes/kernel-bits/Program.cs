// Whether a product of matrices comes to the same bits wherever it is
// worked out: for the arithmetic the process takes, each level of fused
// arithmetic and each width of vector a context may be held to, a set of
// shapes that reach every routine of the kernel, each product's bits
// hashed. Every width is to give one hash on one machine, and every
// machine the same fingerprint.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Security.Cryptography;
using Fortrania.Runtime;

unsafe
{
    var isFused = Environment.GetEnvironmentVariable("FORTRANIA_EnableFusedArithmetic") is "1" or "true";
    var arithmetic = isFused ? "fused" : "strict";
    Console.WriteLine($"machine {RuntimeInformation.ProcessArchitecture} {RuntimeInformation.OSDescription.Trim()} {(BitConverter.IsLittleEndian ? "little-endian" : "big-endian")}");
    Console.WriteLine($"vectors 128:{Vector128.IsHardwareAccelerated} 256:{Vector256.IsHardwareAccelerated} 512:{Vector512.IsHardwareAccelerated} runtime {RuntimeInformation.FrameworkDescription}");

    // Rows, columns, products summed: the smallest; one element; a vector
    // on either side; products read where they lie and packed; sums of
    // several blocks, and of enough of them for their adding to be
    // compensated.
    // An emulated machine takes the first row alone, which reaches every
    // routine but the packed ones, in a time it can keep to; the rest are
    // for the machines that are what they are.
    int[][] everywhere =
    [
        [3, 3, 3], [8, 8, 8], [1, 1, 100], [64, 1, 64], [1, 40, 50], [5, 7, 20], [20, 20, 20], [40, 1, 520], [2, 3, 2100],
    ];
    int[][] onMachinesAsTheyAre =
    [
        [64, 56, 64], [130, 131, 140], [100, 17, 600], [48, 40, 2100], [200, 180, 260],
    ];
    var isEmulated = Environment.GetEnvironmentVariable("PROBE_EMULATED") == "1";
    int[][] shapes = isEmulated ? everywhere : [.. everywhere, .. onMachinesAsTheyAre];
    int[] widths = [0, 128, 256, 512];
    FusedArithmeticAccuracy?[] levels = isFused
        ? [FusedArithmeticAccuracy.Normal, FusedArithmeticAccuracy.High, FusedArithmeticAccuracy.Higher, FusedArithmeticAccuracy.Highest]
        : [null];
    using var io = new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]);
    using var all = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    using var taken = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    var failures = 0;
    foreach (var level in levels)
    {
        foreach (var shape in shapes)
        {
            foreach (var type in new[] { "double", "single" })
            {
                string? first = null;
                foreach (var width in widths)
                {
                    var options = new FortranContextOptions();
                    options.Kernel.MaxVectorBitWidth = width;
                    options.Kernel.FusedArithmeticAccuracy = level;
                    using var context = new FortranContext(options, FortranClock.System, FortranHeap.Native, io);
                    var hash = type == "double" ? Multiply<double>(context, shape) : Multiply<float>(context, shape);
                    first ??= hash;
                    if (hash != first)
                    {
                        failures++;
                        Console.WriteLine($"DIFFERS {arithmetic} {level?.ToString() ?? "-"} {type} {string.Join('x', shape)} at {width} bits: {hash[..16]} against {first[..16]}");
                    }
                }

                Console.WriteLine($"same bits {arithmetic} {level?.ToString() ?? "-"} {type} {string.Join('x', shape)} {first![..16]}");
                all.AppendData(Convert.FromHexString(first));
                if (Array.IndexOf(everywhere, shape) >= 0)
                {
                    taken.AppendData(Convert.FromHexString(first));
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
    // its bits hashed in one byte order whatever the machine's.
    static string Multiply<T>(FortranContext context, int[] shape)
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

        fixed (T* l = left, r = right, p = product)
        {
            context.MultiplyMatrices(l, rows, r, shared, p, rows, columns, shared);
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
