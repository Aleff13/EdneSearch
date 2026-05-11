using Lucene.Net.Analysis;
using Lucene.Net.Analysis.Core;
using Lucene.Net.Analysis.Miscellaneous;
using Lucene.Net.Analysis.Standard;
using Lucene.Net.Util;

namespace EdneSearch.Services;

// Tokenizes, lowercases, and folds accents so "São Paulo" matches "sao paulo", etc.
public sealed class PortugueseAddressAnalyzer : Analyzer
{
    private readonly LuceneVersion _matchVersion;

    public PortugueseAddressAnalyzer(LuceneVersion matchVersion)
    {
        _matchVersion = matchVersion;
    }

    protected override TokenStreamComponents CreateComponents(string fieldName, TextReader reader)
    {
        var tokenizer = new StandardTokenizer(_matchVersion, reader);
        TokenStream result = new LowerCaseFilter(_matchVersion, tokenizer);
        result = new ASCIIFoldingFilter(result);
        return new TokenStreamComponents(tokenizer, result);
    }
}
