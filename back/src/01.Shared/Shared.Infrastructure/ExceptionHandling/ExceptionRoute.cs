namespace Shared.Infrastructure.ExceptionHandling;

/// <summary>Server-defined route pattern, without request arguments.</summary>
public sealed record ExceptionRoute(string Template);
