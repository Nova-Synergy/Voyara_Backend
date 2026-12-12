namespace Voyara.Application.DTOs;

/// <summary>Operational AI conversation totals that can be derived from persisted assistant data.</summary>
public sealed record AiMonitoringMetricsResponse(
    int TotalConversations,
    int ActiveConversations,
    int ConversationsStartedToday,
    int TotalMessages,
    long TokensRecorded);
