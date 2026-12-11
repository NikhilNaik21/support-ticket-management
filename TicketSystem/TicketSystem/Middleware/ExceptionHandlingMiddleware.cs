using TicketSystem.DTOs.Common;
using TicketSystem.Exceptions;

namespace TicketSystem.Middleware
{
    /// <summary>
    /// Catches every exception thrown further down the pipeline and returns a
    /// consistent JSON error. Stack traces are logged, never sent to the client.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client disconnected - nothing to send back.
            }
            catch (Exception ex)
            {
                if (context.Response.HasStarted)
                    throw; // too late to change the response

                int status;
                string message;

                if (ex is AppException appException)
                {
                    status = appException.StatusCode;
                    message = appException.Message;
                }
                else
                {
                    status = StatusCodes.Status500InternalServerError;
                    message = "An unexpected error occurred.";
                    _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
                }

                context.Response.Clear();
                context.Response.StatusCode = status;
                await context.Response.WriteAsJsonAsync(new ErrorResponse
                {
                    Status = status,
                    Message = message,
                    TraceId = context.TraceIdentifier
                });
            }
        }
    }
}
