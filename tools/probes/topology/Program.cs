// What a runner reports of its processor, of what the kernel of
// dracocephalum/dc-numerics plans by or may come to plan by: the widths of
// vector the processor has and the platform prefers, its caches, its cores,
// and the family, model and name a list of processors would be matched by.
// It reads nothing of the library yet, which is checked out beside it for
// the plan the library is to print of itself one day; and nothing of the
// machine but its processor: no name of a host or a user, and no path.
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
using System.Runtime.Versioning;
using System.Text;

Console.WriteLine("same probe topology 1");
Console.WriteLine($"architecture {RuntimeInformation.ProcessArchitecture} {(BitConverter.IsLittleEndian ? "little-endian" : "big-endian")}");
Console.WriteLine($"platform-vectors 128:{Vector128.IsHardwareAccelerated} 256:{Vector256.IsHardwareAccelerated} 512:{Vector512.IsHardwareAccelerated} preferred:{Vector<byte>.Count * 8}");
Console.WriteLine($"processor-vectors avx2:{Avx2.IsSupported} fma:{Fma.IsSupported} avx512f:{Avx512F.IsSupported} neon:{AdvSimd.Arm64.IsSupported}");

// Where the processor has vectors of 512 bits and the platform does not
// prefer them, the platform knows something of the processor, or a host
// has said so.
var wide = !Avx512F.IsSupported ? "not-had" : Vector512.IsHardwareAccelerated ? "had-and-preferred" : "had-and-not-preferred";
Console.WriteLine($"wide-vectors {wide}");
Console.WriteLine($"threads {Environment.ProcessorCount}");
Console.WriteLine($"page-bytes {Environment.SystemPageSize}");
if (X86Base.IsSupported)
{
    WriteProcessorsOwn();
}

if (OperatingSystem.IsLinux())
{
    WriteLinux();
}
else if (OperatingSystem.IsMacOS())
{
    WriteMacOS();
}
else if (OperatingSystem.IsWindows())
{
    WriteWindows();
}

// What a processor of the x86 family says of itself, asked directly.
static void WriteProcessorsOwn()
{
    var (highest, vendor0, vendor2, vendor1) = X86Base.CpuId(0, 0);
    var vendor = ToText(vendor0, vendor1, vendor2);
    var (signature, _, _, _) = X86Base.CpuId(1, 0);
    var family = (signature >> 8) & 0xF;
    var model = (signature >> 4) & 0xF;
    if (family is 6 or 15)
    {
        model |= ((signature >> 16) & 0xF) << 4;
    }

    if (family == 15)
    {
        family += (signature >> 20) & 0xFF;
    }

    Console.WriteLine($"cpuid vendor:{vendor} family:{family} model:{model} stepping:{signature & 0xF}");
    var highestExtended = (uint)X86Base.CpuId(unchecked((int)0x80000000), 0).Eax;
    if (highestExtended >= 0x80000004)
    {
        var name = new StringBuilder();
        for (var leaf = 0x80000002; leaf <= 0x80000004; leaf++)
        {
            var (a, b, c, d) = X86Base.CpuId(unchecked((int)leaf), 0);
            name.Append(ToText(a, b, c, d));
        }

        Console.WriteLine($"cpuid name {name.ToString().Trim()}");
    }

    if (highest >= 0xB)
    {
        Console.WriteLine($"cpuid threads-of-a-core {X86Base.CpuId(0xB, 0).Ebx & 0xFFFF} threads-of-a-package {X86Base.CpuId(0xB, 1).Ebx & 0xFFFF}");
    }

    // The caches, each a leaf of its own: Intel's leaf and AMD's have one
    // layout.
    var caches = vendor == "AuthenticAMD" && highestExtended >= 0x8000001D ? unchecked((int)0x8000001D) : highest >= 4 ? 4 : 0;
    for (var index = 0; caches != 0 && index < 16; index++)
    {
        var (a, b, c, _) = X86Base.CpuId(caches, index);
        var type = a & 0x1F;
        if (type == 0)
        {
            break;
        }

        var line = (b & 0xFFF) + 1;
        var partitions = ((b >> 12) & 0x3FF) + 1;
        var ways = ((b >> 22) & 0x3FF) + 1;
        var size = (long)ways * partitions * line * ((uint)c + 1L);
        var kind = type switch { 1 => "data", 2 => "instruction", 3 => "unified", _ => "other" };
        Console.WriteLine($"cpuid cache level:{(a >> 5) & 7} {kind} bytes:{size} line:{line} ways:{ways} shared-by-up-to:{((a >> 14) & 0xFFF) + 1}");
    }
}

// The letters four registers hold, a byte each from the least.
static string ToText(params int[] registers)
{
    var text = new StringBuilder();
    foreach (var register in registers)
    {
        for (var shift = 0; shift < 32; shift += 8)
        {
            var letter = (char)((register >> shift) & 0xFF);
            if (letter != '\0')
            {
                text.Append(letter);
            }
        }
    }

    return text.ToString();
}

// What Linux says of the first processor's caches, and of which core it
// is where the processor does not say so itself.
static void WriteLinux()
{
    const string Caches = "/sys/devices/system/cpu/cpu0/cache";
    if (Directory.Exists(Caches))
    {
        foreach (var cache in Directory.GetDirectories(Caches, "index*").Order(StringComparer.Ordinal))
        {
            Console.WriteLine($"system cache level:{Read(cache, "level")} {Read(cache, "type")} size:{Read(cache, "size")} line:{Read(cache, "coherency_line_size")} ways:{Read(cache, "ways_of_associativity")} shared-by:{Read(cache, "shared_cpu_list")}");
        }
    }

    Console.WriteLine($"system threads-of-the-first-core {Read("/sys/devices/system/cpu/cpu0/topology", "thread_siblings_list")}");
    const string Processors = "/proc/cpuinfo";
    if (File.Exists(Processors))
    {
        // Each kind of core once, with how many there are of it.
        var kinds = new SortedDictionary<string, int>(StringComparer.Ordinal);
        string? implementer = null;
        foreach (var line in File.ReadLines(Processors))
        {
            var at = line.IndexOf(':', StringComparison.Ordinal);
            if (at < 0)
            {
                continue;
            }

            var key = line[..at].Trim();
            var value = line[(at + 1)..].Trim();
            if (key == "CPU implementer")
            {
                implementer = value;
            }
            else if (key == "CPU part")
            {
                var kind = $"implementer:{implementer} part:{value}";
                kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
            }
        }

        foreach (var (kind, count) in kinds)
        {
            Console.WriteLine($"system core {kind} count:{count}");
        }
    }
}

static string Read(string folder, string name)
{
    var path = Path.Combine(folder, name);
    return File.Exists(path) ? File.ReadAllText(path).Trim() : "none";
}

// What macOS says, by the command it has for it.
static void WriteMacOS()
{
    string[] keys =
    [
        "machdep.cpu.brand_string", "hw.physicalcpu", "hw.logicalcpu", "hw.cachelinesize", "hw.l1dcachesize", "hw.l2cachesize", "hw.l3cachesize",
        "hw.nperflevels", "hw.perflevel0.physicalcpu", "hw.perflevel0.l1dcachesize", "hw.perflevel0.l2cachesize", "hw.perflevel0.cpusperl2",
        "hw.perflevel1.physicalcpu", "hw.perflevel1.l1dcachesize", "hw.perflevel1.l2cachesize", "hw.perflevel1.cpusperl2",
    ];
    foreach (var key in keys)
    {
        using var asked = Process.Start(new ProcessStartInfo("sysctl", ["-n", key]) { RedirectStandardOutput = true, RedirectStandardError = true });
        if (asked is null)
        {
            continue;
        }

        var value = asked.StandardOutput.ReadToEnd().Trim();
        asked.WaitForExit();
        Console.WriteLine($"system {key} {(asked.ExitCode == 0 && value.Length > 0 ? value : "none")}");
    }
}

// What Windows says of the caches and the cores, and the processor's name
// where the processor does not give it itself.
[SupportedOSPlatform("windows")]
static unsafe void WriteWindows()
{
    const string Key = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0";
    Console.WriteLine($"system name {Microsoft.Win32.Registry.GetValue(Key, "ProcessorNameString", null) ?? "none"}");
    Console.WriteLine($"system identifier {Microsoft.Win32.Registry.GetValue(Key, "Identifier", null) ?? "none"}");

    // One entry of 32 bytes for each core and each cache: the processors
    // it is of as bits, what it is, and for a cache its level, ways, line,
    // bytes and kind.
    var library = NativeLibrary.Load("kernel32");
    var ask = (delegate* unmanaged<byte*, uint*, int>)NativeLibrary.GetExport(library, "GetLogicalProcessorInformation");
    uint length = 0;
    ask(null, &length);
    var entries = new byte[length];
    var found = new SortedDictionary<string, int>(StringComparer.Ordinal);
    fixed (byte* first = entries)
    {
        if (ask(first, &length) == 0)
        {
            Console.WriteLine("system caches none");
            return;
        }

        for (var entry = first; entry + 32 <= first + length; entry += 32)
        {
            var shared = BitOperations.PopCount(*(ulong*)entry);
            var relationship = *(int*)(entry + 8);
            var what = relationship switch
            {
                0 => $"core threads:{shared}",
                2 => $"cache level:{entry[16]} kind:{*(int*)(entry + 24)} bytes:{*(uint*)(entry + 20)} line:{*(ushort*)(entry + 18)} ways:{entry[17]} shared-by:{shared}",
                _ => null,
            };
            if (what is not null)
            {
                found[what] = found.GetValueOrDefault(what) + 1;
            }
        }
    }

    foreach (var (what, count) in found)
    {
        Console.WriteLine($"system {what} count:{count}");
    }
}
