using Grpc.Core;
using Grpc.Core.Interceptors;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Api.Grpc;

public sealed class GrpcExceptionInterceptor(ILogger<GrpcExceptionInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (Exception ex)
        {
            throw MapToRpcException(ex, context.Method);
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(request, responseStream, context);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw MapToRpcException(ex, context.Method);
        }
    }

    public RpcException MapToRpcException(Exception ex, string method)
    {
        if (ex is RpcException rpcEx)
        {
            return rpcEx;
        }

        var (statusCode, detail, metadata) = ex switch
        {
            AppValidationException vex => (
                StatusCode.InvalidArgument,
                vex.Message,
                BuildMetadata("validation-errors", string.Join("; ", vex.Errors.SelectMany(kv => kv.Value)))),

            DomainException dex => (
                StatusCode.InvalidArgument,
                dex.Message,
                BuildMetadata("domain-code", dex.Code)),

            NotFoundException nfe => (
                StatusCode.NotFound,
                nfe.Message,
                null),

            ConflictException ce => (
                StatusCode.AlreadyExists,
                ce.Message,
                null),

            UnauthorizedException ue => (
                StatusCode.Unauthenticated,
                ue.Message,
                null),

            ForbiddenException fe => (
                StatusCode.PermissionDenied,
                fe.Message,
                null),

            _ => (
                StatusCode.Internal,
                "An unexpected internal error occurred.",
                null)
        };

        if (statusCode == StatusCode.Internal)
        {
            logger.LogError(ex, "Unhandled gRPC exception on {Method}", method);
        }
        else
        {
            logger.LogWarning("Handled gRPC {ExceptionType} ({StatusCode}) on {Method}: {Message}",
                ex.GetType().Name, statusCode, method, ex.Message);
        }

        return metadata is null
            ? new RpcException(new Status(statusCode, detail))
            : new RpcException(new Status(statusCode, detail), metadata);
    }

    private static Metadata BuildMetadata(string key, string value) =>
        new() { { key, value } };
}
