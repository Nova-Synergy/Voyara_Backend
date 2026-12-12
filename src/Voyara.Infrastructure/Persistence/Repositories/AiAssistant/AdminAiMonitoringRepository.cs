using Microsoft.EntityFrameworkCore;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.AiAssistant;
using Voyara.Domain.Enums;

namespace Voyara.Infrastructure.Persistence.Repositories.AiAssistant;

/// <summary>EF Core read model for persisted AI usage aggregates.</summary>
public sealed class AdminAiMonitoringRepository : IAdminAiMonitoringRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public AdminAiMonitoringRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<AiMonitoringMetricsResponse> GetMetricsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var conversations = _context.Set<Conversation>().AsNoTracking();
        var messages = _context.Set<Message>().AsNoTracking();
        var totalConversations = await conversations.CountAsync(cancellationToken);
        var activeConversations = await conversations.CountAsync(c => c.State == ConversationState.Active || c.State == ConversationState.RequirementsCollected, cancellationToken);
        var startedToday = await conversations.CountAsync(c => c.StartedAt >= today, cancellationToken);
        var totalMessages = await messages.CountAsync(cancellationToken);
        var tokens = await messages.SumAsync(m => (long?)m.TokensUsed, cancellationToken) ?? 0L;
        return new AiMonitoringMetricsResponse(totalConversations, activeConversations, startedToday, totalMessages, tokens);
    }
}
