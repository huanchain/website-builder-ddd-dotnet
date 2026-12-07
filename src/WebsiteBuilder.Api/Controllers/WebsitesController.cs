using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;

namespace WebsiteBuilder.Api.Controllers;

/// <summary>
/// Manage user websites, themes, publishing lifecycle, and HTML export.
/// </summary>
[ApiController]
[Route("api/websites")]
[Authorize]
[Produces("application/json")]
public sealed class WebsitesController(ISender sender) : ControllerBase
{
    public sealed record CreateWebsiteRequest(
        string Name,
        string Subdomain,
        string? Description,
        ThemeSettingsDto? Theme = null,
        IReadOnlyList<BlockNode>? StarterBlocks = null);

    public sealed record UpdateWebsiteRequest(
        string Name,
        string Subdomain,
        string? Description);

    /// <summary>List all websites owned by the authenticated user (Redis cached).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WebsiteSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteSummaryDto>>> GetMyWebsites(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetUserWebsitesQuery(), cancellationToken);
        return Ok(result);
    }

    /// <summary>Get full website details including theme settings and all pages with block trees.</summary>
    [HttpGet("{websiteId:guid}")]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WebsiteDetailDto>> GetById(Guid websiteId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWebsiteByIdQuery(websiteId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Create a new website with a starter home page.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WebsiteDetailDto>> Create(
        [FromBody] CreateWebsiteRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateWebsiteCommand(request.Name, request.Subdomain, request.Description, request.Theme, request.StarterBlocks),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { websiteId = result.Id }, result);
    }

    /// <summary>Update website name, subdomain, and description.</summary>
    [HttpPut("{websiteId:guid}")]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WebsiteDetailDto>> Update(
        Guid websiteId,
        [FromBody] UpdateWebsiteRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateWebsiteCommand(websiteId, request.Name, request.Subdomain, request.Description),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Update visual theme settings (colors, typography, border radius).</summary>
    [HttpPut("{websiteId:guid}/theme")]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteDetailDto>> UpdateTheme(
        Guid websiteId,
        [FromBody] ThemeSettingsDto theme,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateWebsiteThemeCommand(websiteId, theme), cancellationToken);
        return Ok(result);
    }

    /// <summary>Publish an immutable snapshot of the website and refresh Redis edge cache.</summary>
    [HttpPost("{websiteId:guid}/publish")]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteDetailDto>> Publish(Guid websiteId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new PublishWebsiteCommand(websiteId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Take a published website offline back to Draft status and purge Redis cache.</summary>
    [HttpPost("{websiteId:guid}/unpublish")]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WebsiteDetailDto>> Unpublish(Guid websiteId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UnpublishWebsiteCommand(websiteId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Compile and export a page as standalone responsive HTML5 + CSS.</summary>
    [HttpGet("{websiteId:guid}/export-html")]
    [ProducesResponseType(typeof(ExportHtmlResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExportHtmlResultDto>> ExportHtml(
        Guid websiteId,
        [FromQuery] string? slug,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ExportWebsiteHtmlQuery(websiteId, slug), cancellationToken);
        return Ok(result);
    }

    /// <summary>Delete a website and all of its pages permanently.</summary>
    [HttpDelete("{websiteId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid websiteId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteWebsiteCommand(websiteId), cancellationToken);
        return NoContent();
    }
}
