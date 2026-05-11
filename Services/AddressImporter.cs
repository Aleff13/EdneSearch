using Microsoft.Data.Sqlite;
using EdneSearch.Models;

namespace EdneSearch.Services;

public sealed class AddressImporter : IDisposable
{
    private readonly string _dbPath;
    private readonly LuceneService _lucene;

    public AddressImporter(string dbPath, string indexPath)
    {
        _dbPath = dbPath;
        _lucene = new LuceneService(indexPath);
    }

    public async Task ImportAsync(int reportEvery = 5_000)
    {
        await using var conn = new SqliteConnection($"Data Source={_dbPath};Mode=ReadOnly");
        await conn.OpenAsync();

        var total = await CountAsync(conn);
        Console.WriteLine($"Records to index: {total:N0}");

        _lucene.OpenWriter();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT cep, logradouro, bairro, municipio, uf FROM cep_unificado ORDER BY cep";

        int n = 0;
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var raw = reader.IsDBNull(1) ? "" : reader.GetString(1);
            var (tipo, nome) = SplitLogradouro(raw);

            _lucene.IndexDocument(new AddressDocument
            {
                Cep = reader.IsDBNull(0) ? "" : reader.GetString(0),
                TipoLogradouro = tipo,
                Logradouro = nome,
                Bairro = GetString(reader, 2),
                Municipio = GetString(reader, 3),
                Uf = GetString(reader, 4),
            });

            if (++n % reportEvery == 0)
                Console.Write($"\r  {n:N0} / {total:N0}");
        }

        Console.WriteLine($"\r  {n:N0} / {total:N0}  — committing...");
        _lucene.CommitAndFinalize();
        Console.WriteLine("Import complete.");
    }

    private static async Task<int> CountAsync(SqliteConnection conn)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM cep_unificado";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    private static (string tipo, string nome) SplitLogradouro(string logradouro)
    {
        if (string.IsNullOrWhiteSpace(logradouro))
            return ("", "");

        var idx = logradouro.IndexOf(' ');
        return idx < 0
            ? ("", logradouro)
            : (logradouro[..idx], logradouro[(idx + 1)..]);
    }

    private static string GetString(SqliteDataReader r, int ordinal)
        => r.IsDBNull(ordinal) ? "" : r.GetString(ordinal);

    public void Dispose() => _lucene.Dispose();
}
