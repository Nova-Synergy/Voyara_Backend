using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Transportation;

namespace Voyara.Application.Transportation.Queries.GetTransportTypes;

/// <summary>Lists reference transport types for transportation administration forms.</summary>
public sealed record GetTransportTypesQuery : IQuery<IReadOnlyList<TransportTypeReferenceResponse>>;
