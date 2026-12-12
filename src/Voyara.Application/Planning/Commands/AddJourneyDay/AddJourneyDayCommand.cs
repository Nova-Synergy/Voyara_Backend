using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Planning.Commands.AddJourneyDay;

public sealed record AddJourneyDayCommand(Guid JourneyId) : ICommand<Guid>;
