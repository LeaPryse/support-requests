namespace SupportRequests.Api.Infrastructure;

/// <summary>A requested resource does not exist. Mapped to 404 by <see cref="GlobalExceptionHandler"/>.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The request conflicts with existing state (e.g. duplicate name). Mapped to 409.</summary>
public sealed class ConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
