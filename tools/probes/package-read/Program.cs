// Whether a probe can read a package of a registry that asks a token of
// whoever reads it. This probe uses the token that reads packages: its
// build restores Fortrania.Runtime from the registry of the library's
// owner, and the program, which never sees the token, says which build of
// the package it was given and works out one product with it, so that the
// package is shown to be read and to run.
using System.Reflection;
using Fortrania.Runtime;

unsafe
{
    var assembly = typeof(FortranContext).Assembly;
    var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
    Console.WriteLine($"same package {assembly.GetName().Name} {version}");
    Console.WriteLine($"token-in-the-program {(Environment.GetEnvironmentVariable("GITHUB_PACKAGES_TOKEN") is null ? "absent" : "PRESENT")}");

    using var io = new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]);
    using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, io);
    double[] left = [1, 2, 3, 4];
    double[] right = [5, 6, 7, 8];
    var product = new double[4];
    fixed (double* l = left, r = right, p = product)
    {
        context.MultiplyMatrices(l, 2, r, 2, p, 2, 2, 2);
    }

    Console.WriteLine($"same product {string.Join(',', product)}");
    return Environment.GetEnvironmentVariable("GITHUB_PACKAGES_TOKEN") is null ? 0 : 1;
}
