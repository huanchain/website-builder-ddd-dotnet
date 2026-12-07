using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Pages;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Api.Controllers;

/// <summary>
/// Manage pages and drag-and-drop block layouts within a website aggregate.
/// </summary>
[ApiController]
[Route("api/websites/{websiteId:guid}/pages")]
[Authorize]
[Produces("application/json")]
public sealed class PagesController(ISender sender) : ControllerBase
{
    public sealed record AddPageRequest(
        string Title,
        string Slug,
        bool IsHomePage = false,
        SeoMetadataDto? Seo = null,
        IReadOnlyList<BlockNode>? Blocks = null);

    public sealed record UpdateLayoutRequest(IReadOnlyList<BlockNode> Blocks);

    public sealed record UpdatePageMetadataRequest(
        string Title,
        string Slug,
        bool IsHomePage,
        SeoMetadataDto Seo);

    public sealed record ReorderPagesRequest(IReadOnlyList<Guid> OrderedPageIds);

    /// <summary>Add a new page to an existing website.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PageDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PageDto>> AddPage(
        Guid websiteId,
        [FromBody] AddPageRequest request,
        CancellationToken cancellationToken)
    {
        var page = await sender.Send(
            new AddPageCommand(websiteId, request.Title, request.Slug, request.IsHomePage, request.Seo, request.Blocks),
            cancellationToken);
        return Created($"/api/websites/{websiteId}", page);
    }

    /// <summary>Save the drag-and-drop visual block tree for a page.</summary>
    [HttpPut("{pageId:guid}/layout")]
    [ProducesResponseType(typeof(PageDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PageDto>> UpdateLayout(
        Guid websiteId,
        Guid pageId,
        [FromBody] UpdateLayoutRequest request,
        CancellationToken cancellationToken)
    {
        var page = await sender.Send(new UpdatePageLayoutCommand(websiteId, pageId, request.Blocks), cancellationToken);
        return Ok(page);
    }

    /// <summary>Update page title, URL slug, homepage status, and SEO metadata.</summary>
    [HttpPut("{pageId:guid}")]
    [ProducesResponseType(typeof(PageDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PageDto>> UpdateMetadata(
        Guid websiteId,
        Guid pageId,
        [FromBody] UpdatePageMetadataRequest request,
        CancellationToken cancellationToken)
    {
        var page = await sender.Send(
            new UpdatePageMetadataCommand(websiteId, pageId, request.Title, request.Slug, request.IsHomePage, request.Seo),
            cancellationToken);
        return Ok(page);
    }

    /// <summary>Reorder navigation order of all pages in a website.</summary>
    [HttpPut("reorder")]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteDetailDto>> Reorder(
        Guid websiteId,
        [FromBody] ReorderPagesRequest request,
        CancellationToken cancellationToken)
    {
        var site = await sender.Send(new ReorderPagesCommand(websiteId, request.OrderedPageIds), cancellationToken);
        return Ok(site);
    }

    /// <summary>Delete a page from a website (at least one page must remain).</summary>
    [HttpDelete("{pageId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeletePage(
        Guid websiteId,
        Guid pageId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeletePageCommand(websiteId, pageId), cancellationToken);
        return NoContent();
    }
}
