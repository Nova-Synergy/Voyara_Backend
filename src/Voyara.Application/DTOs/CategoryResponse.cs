namespace Voyara.Application.DTOs;

public sealed record CategoryResponse(Guid Id, string Code, string Icon, bool IsActive);
