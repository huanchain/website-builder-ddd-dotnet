using FluentAssertions;
using Grpc.Core;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WebsiteBuilder.Api.Grpc;
using WebsiteBuilder.Api.Grpc.V1;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Application.Features.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.ValueObjects;
using WebsiteBuilder.Domain.Common;
using Xunit;

namespace WebsiteBuilder.Application.UnitTests;

public sealed class GrpcServiceTests
{
    [Fact]
    public async Task GetPublishedSite_ShouldMapRedisCachedSnapshotToProtobufReply()
    {
        var senderMock = new Mock<ISender>();
        var rendererMock = new Mock<IHtmlRendererService>();

        var siteId = Guid.NewGuid();
        var pageId = Guid.NewGuid();
        var dto = new PublishedWebsiteDto(
            siteId,
            "Demo gRPC Site",
            "grpc-demo",
            "Served over HTTP/2",
            3,
            DateTime.UtcNow,
            ThemeSettings.Default().ToDto(),
            [
                new PublishedPageDto(
                    pageId,
                    "Home",
                    "home",
                    true,
                    0,
                    new SeoMetadataDto("Home", "Desc", null),
                    [new BlockNode { Id = "blk-hero", Type = "hero" }])
            ],
            ServedFromCache: true);

        senderMock
            .Setup(s => s.Send(It.Is<GetPublishedWebsiteQuery>(q => q.Subdomain == "grpc-demo"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var service = new WebsiteBuilderGrpcService(senderMock.Object, rendererMock.Object);
        var context = new FakeServerCallContext();

        var reply = await service.GetPublishedSite(new GetPublishedSiteRequest { Subdomain = "grpc-demo" }, context);

        reply.WebsiteId.Should().Be(siteId.ToString());
        reply.Name.Should().Be("Demo gRPC Site");
        reply.Version.Should().Be(3);
        reply.ServedFromCache.Should().BeTrue();
        reply.Pages.Should().ContainSingle();
        reply.Pages[0].BlocksJson.Should().Contain("blk-hero");
    }

    [Fact]
    public async Task UpdatePageLayout_WithInvalidGuid_ShouldThrowInvalidArgumentRpcException()
    {
        var service = new WebsiteBuilderGrpcService(Mock.Of<ISender>(), Mock.Of<IHtmlRendererService>());
        var context = new FakeServerCallContext();

        var act = () => service.UpdatePageLayout(new UpdatePageLayoutRequest
        {
            WebsiteId = "not-a-guid",
            PageId = Guid.NewGuid().ToString(),
            BlocksJson = "[]"
        }, context);

        var ex = await act.Should().ThrowAsync<RpcException>();
        ex.Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Theory]
    [MemberData(nameof(ExceptionMappings))]
    public void GrpcExceptionInterceptor_ShouldMapDomainAndAppExceptionsToCanonicalStatusCodes(
        Exception exception,
        StatusCode expectedStatus)
    {
        var interceptor = new GrpcExceptionInterceptor(NullLogger<GrpcExceptionInterceptor>.Instance);

        var rpcException = interceptor.MapToRpcException(exception, "/websitebuilder.v1.WebsiteBuilderGrpc/Test");

        rpcException.StatusCode.Should().Be(expectedStatus);
    }

    public static IEnumerable<object[]> ExceptionMappings()
    {
        yield return [new DomainException("Invalid subdomain", "INVALID_SUBDOMAIN"), StatusCode.InvalidArgument];
        yield return [new NotFoundException("Website", "abc"), StatusCode.NotFound];
        yield return [new ConflictException("Already taken"), StatusCode.AlreadyExists];
        yield return [new UnauthorizedException("Missing token"), StatusCode.Unauthenticated];
        yield return [new ForbiddenException("No permission"), StatusCode.PermissionDenied];
    }

    private sealed class FakeServerCallContext : ServerCallContext
    {
        protected override string MethodCore => "/websitebuilder.v1.WebsiteBuilderGrpc/Test";
        protected override string HostCore => "localhost:5090";
        protected override string PeerCore => "127.0.0.1";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => [];
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore => [];
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => new("anonymous", new Dictionary<string, List<AuthProperty>>());
        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
            throw new NotSupportedException();
        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
    }
}
