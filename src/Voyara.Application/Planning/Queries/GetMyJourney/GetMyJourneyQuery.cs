using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Planning.Queries.GetMyJourney;

public sealed record GetMyJourneyQuery : IQuery<JourneyResponse?>;
