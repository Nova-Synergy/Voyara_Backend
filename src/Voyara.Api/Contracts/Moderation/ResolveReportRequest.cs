using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Voyara.Domain.Enums;

namespace Voyara.Api.Contracts.Moderation;

/// <summary>Body of the endpoint that takes a moderation action on a report.</summary>
/// <param name="Action">Hide or Delete (reviews, destinations, content); Warn or Suspend (users, guides).</param>
public sealed record ResolveReportRequest(
  [property: JsonRequired] ModerationAction Action);
