using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Websites;

namespace WebsiteBuilder.Api.Controllers;

/// <summary>
/// Public high-throughput endpoints serving published websites via Redis cache.
/// </summary>
[ApiController]
[Route("api/public/sites")]
[AllowAnonymous]
public sealed class PublicSitesController(
    ISender sender,
    IHtmlRendererService htmlRendererService) : ControllerBase
{
    /// <summary>Fetch the published JSON schema of a website by subdomain (Redis cached).</summary>
    [HttpGet("{subdomain}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(PublishedWebsiteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublishedWebsiteDto>> GetPublishedSite(
        string subdomain,
        CancellationToken cancellationToken)
    {
        var site = await sender.Send(new GetPublishedWebsiteQuery(subdomain), cancellationToken);
        Response.Headers["X-Cache"] = site.ServedFromCache ? "HIT" : "MISS";
        return Ok(site);
    }

    /// <summary>Render a published website page directly as live HTML5.</summary>
    [HttpGet("{subdomain}/render")]
    [Produces("text/html")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ContentResult> RenderPublishedHtml(
        string subdomain,
        [FromQuery] string? slug,
        CancellationToken cancellationToken)
    {
        var site = await sender.Send(new GetPublishedWebsiteQuery(subdomain), cancellationToken);
        Response.Headers["X-Cache"] = site.ServedFromCache ? "HIT" : "MISS";
        var html = htmlRendererService.RenderPublishedSnapshotPageHtml(site, slug);
        return Content(html, "text/html; charset=utf-8");
    }
}
