namespace Voyara.Application.DTOs;

public sealed record ReviewCountsResponse(int Pending, int Approved, int Rejected, int Reported, int Hidden);
