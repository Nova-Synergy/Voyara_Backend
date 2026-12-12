namespace Voyara.Application.DTOs.Transportation;

/// <summary>A valid transport type identifier and its display label.</summary>
public sealed record TransportTypeReferenceResponse(int Id, string Code, string Name);
