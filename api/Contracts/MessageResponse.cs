namespace ProjectTracker.Api.Contracts;

/// <summary>Plain human-readable payload for 404 and 500 responses.</summary>
public sealed record MessageResponse(string Message);
