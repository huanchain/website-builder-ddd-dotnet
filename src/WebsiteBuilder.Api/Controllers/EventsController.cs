using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Infrastructure.Messaging;

namespace WebsiteBuilder.Api.Controllers;

/// <summary>
/// Inspect Apache Kafka integration event topics and recently consumed audit events.
/// </summary>
[ApiController]
[Route("api/events")]
[Produces("application/json")]
public sealed class EventsController(
    IKafkaEventAuditStore auditStore,
    IOptions<KafkaOptions> kafkaOptions) : ControllerBase
{
    /// <summary>Return configured Kafka topics and broker metadata.</summary>
    [HttpGet("topics")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetTopics()
    {
        var opts = kafkaOptions.Value;
        return Ok(new
        {
            enabled = opts.Enabled,
            bootstrapServers = opts.BootstrapServers,
            consumerGroupId = opts.ConsumerGroupId,
            topics = KafkaTopics.All
        });
    }

    /// <summary>Return recently consumed integration events from Apache Kafka.</summary>
    [HttpGet("recent")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<ConsumedKafkaEventRecord>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ConsumedKafkaEventRecord>> GetRecentEvents([FromQuery] int limit = 50)
    {
        return Ok(auditStore.GetRecent(limit));
    }
}
