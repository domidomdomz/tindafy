using System.Globalization;
using Tindafy.LegacyMigrator;

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return 0;
}

string? sqlPath = null;
string? pgConn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
Guid? orgId = null;
string? orgName = null;
var createOrg = false;
string? branchCode = null;
string? branchName = null;
var tzId = "Asia/Manila";
var lotCutoff = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(8));
var dryRun = false;
var force = false;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--sql": sqlPath = Next(args, ref i); break;
        case "--pg": pgConn = Next(args, ref i); break;
        case "--org-id": orgId = Guid.Parse(Next(args, ref i)); break;
        case "--org-name": orgName = Next(args, ref i); break;
        case "--create-org": createOrg = true; break;
        case "--branch-code": branchCode = Next(args, ref i); break;
        case "--branch-name": branchName = Next(args, ref i); break;
        case "--tz": tzId = Next(args, ref i); break;
        case "--lot-cutoff": lotCutoff = DateOnly.ParseExact(Next(args, ref i), "yyyy-MM-dd", CultureInfo.InvariantCulture); break;
        case "--dry-run": dryRun = true; break;
        case "--force": force = true; break;
        default:
            Console.Error.WriteLine($"Unknown argument: {args[i]}");
            PrintUsage();
            return 1;
    }
}

if (string.IsNullOrWhiteSpace(sqlPath) || !File.Exists(sqlPath))
{
    Console.Error.WriteLine("Error: --sql <path-to-dump.sql> is required and must exist.");
    return 1;
}

if (!dryRun && string.IsNullOrWhiteSpace(pgConn))
{
    Console.Error.WriteLine("Error: --pg <connection-string> or ConnectionStrings__DefaultConnection env var is required.");
    return 1;
}

if (string.IsNullOrWhiteSpace(branchCode))
{
    Console.Error.WriteLine("Error: --branch-code <code> (e.g. BR1) is required.");
    return 1;
}

branchName ??= branchCode;
var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);

await MigrationRunner.RunAsync(new MigrationOptions(
    sqlPath,
    pgConn ?? string.Empty,
    orgId,
    orgName,
    createOrg,
    branchCode,
    branchName,
    tz,
    lotCutoff,
    dryRun,
    force));

return 0;

static string Next(string[] a, ref int idx)
{
    if (idx + 1 >= a.Length)
        throw new ArgumentException($"Missing value for {a[idx]}");
    return a[++idx];
}

static void PrintUsage()
{
    Console.WriteLine("""
        Tindafy.LegacyMigrator — Import legacy MySQL POS dumps into Tindafy PostgreSQL

        Usage:
          dotnet run --project backend/tools/Tindafy.LegacyMigrator -- \
            --sql "C:\path\to\branch1.sql" \
            --branch-code BR1 \
            --branch-name "Main Branch" \
            [--org-id <guid> | --org-name "My Store" [--create-org]] \
            [--pg "Host=localhost;Port=5432;Database=tindafy;Username=tindafy;Password=..."] \
            [--tz "Asia/Manila"] \
            [--lot-cutoff 2026-12-20] \
            [--dry-run] \
            [--force]

        Notes:
          - Run once per branch (BR1..BR6) against the same Organization.
          - Products are automatically deduplicated per Organization by Barcode or Name.
          - Users are deduplicated by legacy Oid/UserName and assigned to each branch.
        """);
}
