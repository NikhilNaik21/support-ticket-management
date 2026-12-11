namespace TicketSystem.Exceptions
{
    /// <summary>
    /// Base class for "expected" errors. The exception middleware turns these
    /// into a JSON response with the matching HTTP status code.
    /// </summary>
    public abstract class AppException : Exception
    {
        public int StatusCode { get; }

        protected AppException(int statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }
    }

    public class NotFoundException : AppException
    {
        public NotFoundException(string message) : base(StatusCodes.Status404NotFound, message) { }
    }

    public class ConflictException : AppException
    {
        public ConflictException(string message) : base(StatusCodes.Status409Conflict, message) { }
    }

    public class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message) : base(StatusCodes.Status401Unauthorized, message) { }
    }
}
