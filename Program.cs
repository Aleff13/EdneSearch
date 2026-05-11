using EdneSearch.Services;

// Import mode: dotnet run -- import [path/to/dne.db]
if (args.Length > 0 && args[0] == "import")
{
    var dbPath = args.Length > 1 ? args[1] : "dne.db";
    var indexPath = "lucene-index";

    if (!File.Exists(dbPath))
    {
        Console.Error.WriteLine($"Database not found: {dbPath}");
        return;
    }

    Console.WriteLine($"Importing {dbPath} → {indexPath}");
    using var importer = new AddressImporter(dbPath, indexPath);
    await importer.ImportAsync();
    return;
}

// API mode
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(p =>
        p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

builder.Services.AddSingleton<LuceneService>(sp =>
{
    var indexPath = sp.GetRequiredService<IConfiguration>()["Lucene:IndexPath"] ?? "lucene-index";
    var svc = new LuceneService(indexPath);
    svc.EnsureSearcherOpen();
    return svc;
});

var app = builder.Build();

// Eagerly resolve so the index is warm before the first request
_ = app.Services.GetRequiredService<LuceneService>();

app.UseCors();
app.MapControllers();
app.Run();
