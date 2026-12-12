using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Voyara.Domain.Enums;

namespace Voyara.Api.Contracts.Moderation;

/// <summary>Body of the endpoint that files a report.</summary>
/// <param name="TargetType">Kind of item being reported: Review, User, Guide, Destination or Content.</param>
/// <param name="TargetId">Identifier of the reported item.</param>
/// <param name="Reason">Short reason for the report.</param>
/// <param name="Comment">Optional details.</param>
public sealed record SubmitReportRequest(

 [property: JsonRequired] ReportTargetType TargetType,

  [property: JsonRequired] Guid TargetId,
    string Reason,
    string? Comment = null);
