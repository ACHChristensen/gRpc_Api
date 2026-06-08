using Grpc.Core;
using Grpc.Core.Interceptors;

namespace g.Services
{
    public class GrpcExceptionInterceptor : Interceptor
    {
        /// <summary>
        /// Wraps unary calls to catch exceptions and convert them to gRPC errors, ensuring consistent error handling across all unary RPCs.
        /// </summary>
        /// <typeparam name="TRequest"></typeparam>
        /// <typeparam name="TResponse"></typeparam>
        /// <param name="request"></param>
        /// <param name="context"></param>
        /// <param name="continuation"></param>
        /// <returns></returns>
        /// <exception cref="RpcException"></exception>
        public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
            TRequest request,
            ServerCallContext context,
            UnaryServerMethod<TRequest, TResponse> continuation)
        {
            try
            {
                return await continuation(request, context);
            }
            catch (RpcException)
            {
                // Already a proper gRPC error → just pass through
                throw;
            }
            catch (Exception ex)
            {
                throw new RpcException(new Status(
                    StatusCode.Internal,
                    $"Internal server error: {ex.Message}"));
            }
        }

/// <summary>
/// Wraps server streaming calls to catch exceptions and convert them to gRPC errors, ensuring proper error handling in streaming scenarios.
/// </summary>
/// <typeparam name="TRequest"></typeparam>
/// <typeparam name="TResponse"></typeparam>
/// <param name="request"></param>
/// <param name="responseStream"></param>
/// <param name="context"></param>
/// <param name="continuation"></param>
/// <returns></returns>
/// <exception cref="RpcException"></exception>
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
            catch (RpcException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new RpcException(new Status(
                    StatusCode.Internal,
                    $"Streaming error: {ex.Message}"));
            }
        }


/// <summary>
/// Wraps bidirectional streaming calls to catch exceptions and convert them to gRPC errors, ensuring robust error handling for duplex streams.
/// </summary>
/// <typeparam name="TRequest"> the type of the request. </typeparam>
/// <typeparam name="TResponse"> the type of the response. </typeparam>
/// <param name="requestStream"> The stream of incoming requests. </param>
/// <param name="responseStream"> the stream of incoming responses. </param>
/// <param name="context"> The context of the server call. </param>
/// <param name="continuation"> The continuation function for the streaming call. </param>
/// <returns></returns>
/// <exception cref="RpcException"> </exception>
        public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
            IAsyncStreamReader<TRequest> requestStream,
            IServerStreamWriter<TResponse> responseStream,
            ServerCallContext context,
            DuplexStreamingServerMethod<TRequest, TResponse> continuation)
        {
            try
            {
                await continuation(requestStream, responseStream, context);
            }
            catch (RpcException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new RpcException(new Status(
                    StatusCode.Internal,
                    $"Bidirectional stream error: {ex.Message}"));
            }
        }
    }
}