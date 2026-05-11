using Microsoft.AspNetCore.Mvc;
using EdneSearch.Models;
using EdneSearch.Services;

namespace EdneSearch.Controllers;

[ApiController]
public class SearchController : ControllerBase
{
    private readonly LuceneService _lucene;

    public SearchController(LuceneService lucene) => _lucene = lucene;

    [HttpGet("/search")]
    public ActionResult<IEnumerable<AddressResponse>> Search(
        [FromQuery] string q,
        [FromQuery] string? uf = null,
        [FromQuery] int size = 5)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            return Ok(Array.Empty<AddressResponse>());

        return Ok(_lucene.Search(q, uf, Math.Clamp(size, 1, 20)));
    }

    [HttpGet("/health")]
    public IActionResult Health() => Ok(new { status = "ok" });
}
