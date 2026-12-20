namespace Hop.Domain.Common;

public enum ErrorType
{
    Failure = 0, // 500
    Validation = 1, // 400
    NotFound = 2, // 404
    Conflict = 3, // 409
    Forbidden = 4, // 403
    Gone = 5, // 410 (expired link)
    Unauthorized = 6 // 401 (not signed in)
}

public record Error(string Code, string Message, ErrorType Type = ErrorType.Failure)
{
    public static readonly Error None = new(string.Empty, string.Empty);

    public static Error Failure(string code, string message) => new(code, message, ErrorType.Failure);
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
    public static Error Gone(string code, string message) => new(code, message, ErrorType.Gone);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);


    public override string ToString() => $"{Code}: {Message}";
}