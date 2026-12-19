using Hop.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Hop.Application.Common.Behaviors;

public sealed partial class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        LogHandling(logger, RequestName);

        try
        {
            var response = await next();

            if (response is Result { IsFailure: true } failed)
                LogFailed(logger, RequestName, failed.Error.Code, failed.Error.Type);
            else
                LogHandled(logger, RequestName);

            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogCancelled(logger, RequestName);
            throw;
        }
        catch (Exception ex)
        {
            LogException(logger, ex, RequestName);
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Handling {RequestName}")]
    private static partial void LogHandling(ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Handled {RequestName}")]
    private static partial void LogHandled(ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{RequestName} failed with {ErrorCode} ({ErrorType})")]
    private static partial void LogFailed(ILogger logger, string requestName, string errorCode, ErrorType errorType);

    [LoggerMessage(Level = LogLevel.Information, Message = "{RequestName} was cancelled")]
    private static partial void LogCancelled(ILogger logger, string requestName);

    [LoggerMessage(Level = LogLevel.Error, Message = "{RequestName} threw an unhandled exception")]
    private static partial void LogException(ILogger logger, Exception exception, string requestName);
}
