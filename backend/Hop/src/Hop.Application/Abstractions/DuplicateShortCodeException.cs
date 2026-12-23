namespace Hop.Application.Abstractions;

public sealed class DuplicateShortCodeException(Exception inner)
    : Exception("A link with this short code already exists.", inner);