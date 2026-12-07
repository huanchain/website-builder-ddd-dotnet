using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Templates;

namespace WebsiteBuilder.Api.Controllers;

/// <summary>
/// Browse pre-built starter templates and clone them into new websites.
/// </summary>
[ApiController]
[Route("api/templates")]
[Produces("application/json")]
public sealed class TemplatesController(ISender sender) : ControllerBase
{
    public sealed record CreateFromTemplateRequest(string Name, string Subdomain, string? Description);

    /// <summary>List starter templates (Redis cached), optionally filtered by category.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<WebsiteTemplateDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WebsiteTemplateDto>>> GetAll(
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        var templates = await sender.Send(new GetTemplatesQuery(category), cancellationToken);
        return Ok(templates);
    }

    /// <summary>Instantiate a new website pre-populated with a starter template's theme and blocks.</summary>
    [HttpPost("{templateId:guid}/create-website")]
    [Authorize]
    [ProducesResponseType(typeof(WebsiteDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<WebsiteDetailDto>> CreateWebsiteFromTemplate(
        Guid templateId,
        [FromBody] CreateFromTemplateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateWebsiteFromTemplateCommand(templateId, request.Name, request.Subdomain, request.Description),
            cancellationToken);
        return Created($"/api/websites/{result.Id}", result);
    }
}
