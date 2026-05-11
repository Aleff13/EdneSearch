using Lucene.Net.Analysis;
using Lucene.Net.Analysis.TokenAttributes;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Lucene.Net.Util;
using EdneSearch.Models;

namespace EdneSearch.Services;

public sealed class LuceneService : IDisposable
{
    private const LuceneVersion AppLuceneVersion = LuceneVersion.LUCENE_48;

    private readonly FSDirectory _directory;
    private readonly Analyzer _analyzer;
    private readonly object _searcherLock = new();

    private IndexWriter? _writer;
    private SearcherManager? _searcherManager;

    public LuceneService(string indexPath)
    {
        _directory = FSDirectory.Open(new DirectoryInfo(indexPath));
        _analyzer = new PortugueseAddressAnalyzer(AppLuceneVersion);
    }

    public bool IndexExists() => DirectoryReader.IndexExists(_directory);

    public void EnsureSearcherOpen()
    {
        if (_searcherManager != null || !IndexExists())
            return;

        lock (_searcherLock)
        {
            _searcherManager ??= new SearcherManager(_directory, null);
        }
    }

    // Called before bulk indexing. OpenMode.CREATE wipes any existing index.
    public void OpenWriter()
    {
        var config = new IndexWriterConfig(AppLuceneVersion, _analyzer)
        {
            OpenMode = OpenMode.CREATE,
            RAMBufferSizeMB = 256
        };
        _writer = new IndexWriter(_directory, config);
    }

    public void IndexDocument(AddressDocument doc)
    {
        if (_writer is null)
            throw new InvalidOperationException("Call OpenWriter() before indexing.");

        var fullAddress = string.Join(" ", new[]
        {
            doc.TipoLogradouro, doc.Logradouro, doc.Bairro, doc.Municipio, doc.Uf
        }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var luceneDoc = new Document();
        luceneDoc.Add(new StringField("cep", doc.Cep, Field.Store.YES));
        luceneDoc.Add(new TextField("tipo_logradouro", doc.TipoLogradouro, Field.Store.YES));
        luceneDoc.Add(new TextField("logradouro", doc.Logradouro, Field.Store.YES));
        luceneDoc.Add(new TextField("bairro", doc.Bairro, Field.Store.YES));
        luceneDoc.Add(new TextField("municipio", doc.Municipio, Field.Store.YES));
        luceneDoc.Add(new StringField("uf", doc.Uf.ToUpperInvariant(), Field.Store.YES));
        // luceneDoc.Add(new StoredField("ibge", doc.Ibge));
        // full_address not stored — only used for scoring
        luceneDoc.Add(new TextField("full_address", fullAddress, Field.Store.NO));

        _writer.AddDocument(luceneDoc);
    }

    public void CommitAndFinalize()
    {
        _writer?.Commit();
        _writer?.Dispose();
        _writer = null;

        lock (_searcherLock)
        {
            _searcherManager?.Dispose();
            _searcherManager = new SearcherManager(_directory, null);
        }
    }

    public List<AddressResponse> Search(string queryText, string? uf = null, int maxResults = 5)
    {
        EnsureSearcherOpen();

        if (_searcherManager is null)
            return [];

        _searcherManager.MaybeRefreshBlocking();

        var searcher = _searcherManager.Acquire();
        try
        {
            var query = BuildQuery(queryText, uf);
            if (query is null)
                return [];

            var hits = searcher.Search(query, maxResults);

            return hits.ScoreDocs.Select(hit =>
            {
                var doc = searcher.Doc(hit.Doc);
                return new AddressResponse
                {
                    Cep = doc.Get("cep") ?? "",
                    TipoLogradouro = doc.Get("tipo_logradouro") ?? "",
                    Logradouro = doc.Get("logradouro") ?? "",
                    Bairro = doc.Get("bairro") ?? "",
                    Municipio = doc.Get("municipio") ?? "",
                    Uf = doc.Get("uf") ?? "",
                    Score = hit.Score
                };
            }).ToList();
        }
        finally
        {
            _searcherManager.Release(searcher);
        }
    }

    private Query? BuildQuery(string queryText, string? uf)
    {
        var tokens = Tokenize(queryText);

        if (tokens.Count == 0)
            return null;

        var root = new BooleanQuery();

        foreach (var token in tokens)
        {
            // Each token must match at least one field (MUST on the outer clause).
            // Within each token, different fields compete via score (SHOULD).
            var perToken = new BooleanQuery();

            AddFuzzy(perToken, "full_address", token, boost: 5f);
            AddFuzzy(perToken, "logradouro", token, boost: 4f);
            AddFuzzy(perToken, "bairro", token, boost: 1f);
            AddFuzzy(perToken, "municipio", token, boost: 1f);

            // CEP is not analyzed — match as-is
            var cepTerm = new TermQuery(new Term("cep", token));
            cepTerm.Boost = 2f;
            perToken.Add(cepTerm, Occur.SHOULD);

            root.Add(perToken, Occur.MUST);
        }

        if (!string.IsNullOrWhiteSpace(uf))
            root.Add(new TermQuery(new Term("uf", uf.ToUpperInvariant())), Occur.MUST);

        return root;
    }

    private static void AddFuzzy(BooleanQuery query, string field, string token, float boost)
    {
        // AUTO fuzziness: 0-2 chars → exact, 3-5 → 1 edit, 6+ → 2 edits
        int maxEdits = token.Length switch
        {
            <= 2 => 0,
            <= 5 => 1,
            _ => FuzzyQuery.DefaultMaxEdits
        };

        Query q = maxEdits == 0
            ? new TermQuery(new Term(field, token))
            : new FuzzyQuery(new Term(field, token), maxEdits);

        q.Boost = boost;
        query.Add(q, Occur.SHOULD);
    }

    private List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        using var stream = _analyzer.GetTokenStream("default", text);
        var attr = stream.GetAttribute<ICharTermAttribute>();
        stream.Reset();
        while (stream.IncrementToken())
            tokens.Add(attr.ToString());
        stream.End();
        return tokens;
    }

    public void Dispose()
    {
        _writer?.Dispose();
        _searcherManager?.Dispose();
        _analyzer.Dispose();
        _directory.Dispose();
    }
}
