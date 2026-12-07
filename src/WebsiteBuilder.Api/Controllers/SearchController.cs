using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Search;

namespace WebsiteBuilder.Api.Controllers;

/// <summary>
/// Full-text fuzzy search powered by Elasticsearch across websites, pages, and drag-and-drop block content.
/// </summary>
[ApiController]
[Route("api/search")]
[Produces("application/json")]
public sealed class SearchController(ISender sender) : ControllerBase
{
    /// <summary>Search across the authenticated user's websites and page content via Elasticsearch.</summary>
    [HttpGet("websites")]
    [Authorize]
    [ProducesResponseType(typeof(WebsiteSearchResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteSearchResponseDto>> SearchMyWebsites(
        [FromQuery] string q = "",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new SearchMyWebsitesQuery(q, page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>Public full-text search across all published websites via Elasticsearch.</summary>
    [HttpGet("public")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(WebsiteSearchResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteSearchResponseDto>> SearchPublicWebsites(
        [FromQuery] string q = "",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new SearchPublicWebsitesQuery(q, page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>Bulk reindex all of the authenticated user's websites into Elasticsearch.</summary>
    [HttpPost("reindex")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReindexMyWebsites(CancellationToken cancellationToken)
    {
        var indexedCount = await sender.Send(new ReindexMyWebsitesCommand(), cancellationToken);
        return Ok(new { indexedCount, message = $"Reindexed {indexedCount} website(s) into Elasticsearch." });
    }
}
