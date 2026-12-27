using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// 저장소 루트에서 dotnet run --project Tools/Pack -c Release 로 실행한다.
// 작업 빌드와 분리한 배포 사본의 디버그 심볼 경로에는 파일 이름만 남긴다.
const string product = "TidewayDice";
const string version = "1.0.0";
var root = Directory.GetCurrentDirectory();
var windows = Path.Combine(root, "Builds", "Windows");
var scratch = Path.Combine(root, "LocalOnly", "Pack-" + Guid.NewGuid().ToString("N")[..10]);
var staging = Path.Combine(scratch, "Windows");
var unpacked = Path.Combine(scratch, "Unpacked");
var name = $"{product}-v{version}-Windows-x64.zip";
var archive = Path.Combine(scratch, name);
var final = Path.Combine(root, "Builds", name);
Require(File.Exists("Assets/Scenes/Table.unity") && File.Exists("Tools/verify.mjs"), "Run at repository root");
Require(!File.Exists(final) && !File.Exists(final + ".json"), "Keep or move previous archive before repackaging");
var expected = new HashSet<string> { "D3D12", "Licenses", "MonoBleedingEdge", "TidewayDice_Data",
    "PLAY.txt", "TidewayDice.exe", "UnityCrashHandler64.exe", "UnityPlayer.dll" };
Require(expected.SetEquals(Directory.EnumerateFileSystemEntries(windows).Select(p => Path.GetFileName(p))),
    "Unexpected Unity output. Use a clean build");
string[] managed = ["Tideway.Core.dll", "Tideway.Runtime.dll"];
foreach (var f in managed) Require(File.Exists(Path.Combine(windows, "TidewayDice_Data", "Managed", f)), f);
foreach (var f in new[] { "IBMPlexSansKR-OFL.txt", "Limelight-OFL.txt" })
    Require(File.Exists(Path.Combine(windows, "Licenses", f)), f);

string[] denied = [".pdb", ".log", ".csv", ".sln", ".cs", ".csproj", ".zip", ".env",
    ".key", ".pfx", ".pem", ".user", ".bak"];
var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
Require(!string.IsNullOrEmpty(home), "No home directory");
var localPaths = new[] { home, home.Replace('\\', '/'), root, root.Replace('\\', '/') }
    .SelectMany(s => new[] { Encoding.Unicode.GetBytes(s), Encoding.UTF8.GetBytes(s) }).ToArray();
var checksums = new Dictionary<string, string>();
int normalized = 0;

foreach (var file in Files(windows))
{
    var relative = Path.GetRelativePath(windows, file);
    Require(!denied.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase), relative);
    var bytes = File.ReadAllBytes(file);
    if (managed.Contains(Path.GetFileName(file))) normalized += UseSymbolFileName(bytes, file);
    foreach (var path in localPaths)
        Require(bytes.AsSpan().IndexOf(path) == -1, "Build path detected in " + relative);
    var target = Path.Combine(staging, relative);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllBytes(target, bytes);
    checksums.Add(relative, Convert.ToHexString(SHA256.HashData(bytes)));
}

ZipFile.CreateFromDirectory(staging, archive, CompressionLevel.Optimal, false);
ZipFile.ExtractToDirectory(archive, unpacked);
Require(Files(unpacked).Count() == checksums.Count, "ZIP file count");
foreach (var (file, checksum) in checksums)
    Require(HashOf(Path.Combine(unpacked, file)) == checksum, "Archive mismatch " + file);

var options = new ProcessStartInfo("node") { UseShellExecute = false, CreateNoWindow = true };
foreach (string arg in new[] { "Tools/verify.mjs", "--player", "--skip-editor",
    "--exe=" + Path.Combine(unpacked, product + ".exe") })
    options.ArgumentList.Add(arg);
using var process = Process.Start(options) ?? throw new IOException("Node was not started");
process.WaitForExit();
Require(process.ExitCode == 0, "Unpacked player failed");
var info = new {
    file = name, bytes = new FileInfo(archive).Length,
    sha256 = HashOf(archive).ToLowerInvariant(), verifiedFiles = checksums.Count,
    symbolPathsReduced = normalized, unpackedPlayer = "passed"
};
var json = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
File.Copy(archive, final, false);
Require(HashOf(final) == HashOf(archive), "Archive copy mismatch");
File.WriteAllText(final + ".json", json + "\n");
Console.WriteLine(json);

static void Require(bool ok, string message)
{
    if (!ok) throw new InvalidDataException(message);
}

static IEnumerable<string> Files(string folder)
{
    Require((File.GetAttributes(folder) & FileAttributes.ReparsePoint) == 0, "Linked output directory");
    foreach (string p in Directory.EnumerateFileSystemEntries(folder))
    {
        var attr = File.GetAttributes(p);
        Require(!Path.GetFileName(p).StartsWith('.') && (attr & FileAttributes.ReparsePoint) == 0,
            "Hidden or linked build output");
        if ((attr & FileAttributes.Directory) == 0) yield return p;
        else foreach (string f in Files(p)) yield return f;
    }
}

static string HashOf(string file)
{
    using var input = File.OpenRead(file);
    return Convert.ToHexString(SHA256.HashData(input));
}

static int UseSymbolFileName(byte[] data, string file)
{
    using var reader = new PEReader(new MemoryStream(data, false));
    Require(reader.PEHeaders.CorHeader is { } clr &&
        (clr.Flags & CorFlags.StrongNameSigned) == 0 &&
        reader.PEHeaders.PEHeader?.CertificateTableDirectory.Size == 0, "Expected unsigned project DLL");
    int count = 0;
    foreach (var entry in reader.ReadDebugDirectory().Where(e => e.Type == DebugDirectoryEntryType.CodeView))
    {
        var record = reader.ReadCodeViewDebugDirectoryData(entry);
        var pdb = Path.GetFileName(record.Path);
        Require(pdb == Path.GetFileNameWithoutExtension(file) + ".pdb", "Unexpected symbol file");
        if (record.Path == pdb) continue;
        // RSDS, GUID, Age 뒤에 있는 UTF-8 PDB 경로만 교체한다. 실행 코드와 원본 파일은 그대로 둔다.
        var field = data.AsSpan(entry.DataPointer, entry.DataSize);
        Require(field.StartsWith("RSDS"u8) && field[24..].StartsWith(Encoding.UTF8.GetBytes(record.Path + "\0")),
            "Unrecognized CodeView format");
        field[24..].Clear();
        Encoding.UTF8.GetBytes(pdb, field[24..]);
        using var check = new PEReader(new MemoryStream(data, false));
        var revised = check.ReadCodeViewDebugDirectoryData(entry);
        Require(revised.Path == pdb && revised.Guid == record.Guid && revised.Age == record.Age,
            "Unexpected symbol metadata");
        count++;
    }
    return count;
}
