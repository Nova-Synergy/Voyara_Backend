using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Geography.Queries.GetCityById;

public sealed record GetCityByIdQuery(Guid Id) : IQuery<CityDetailsResponse>;
