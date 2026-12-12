using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Incidents.Application.Ports;
using Incidents.Domain;
using Microsoft.Extensions.Logging;
using Usine.Kernel.Shared;

namespace Incidents.Infrastructure.Erp;

public sealed class ErpOptions
{
    public const string SectionName = "Incidents:Erp";

    /// <summary>URL de l'API métier de l'ERP (jamais un accès direct à sa base).</summary>
    [Required]
    public Uri? BaseUrl { get; init; }
}

/// <summary>
/// Crée l'incident via l'API métier de l'ERP interne. Le contrat ci-dessous est une hypothèse :
/// il est à adapter à l'API réelle. L'idempotence passe par l'en-tête Idempotency-Key.
/// </summary>
public sealed class ErpIncidentTracker(HttpClient http, ILogger<ErpIncidentTracker> logger) : IIncidentTracker
{
    public TargetSystem System => TargetSystem.Erp;

    public async Task<Result<ExternalReference>> File(IncidentFiling filing, CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = new(HttpMethod.Post, "api/incidents");
            request.Headers.Add("Idempotency-Key", filing.Key.Value);
            request.Content = JsonContent.Create(new ErpIncidentRequest(
                filing.Title.Value,
                filing.Description.Value,
                filing.Severity.ToString(),
                filing.ErpObject?.Value,
                filing.Reporter.EntraObjectId));
            using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            ErpIncidentResponse? created = await response.Content.ReadFromJsonAsync<ErpIncidentResponse>(cancellationToken);
            return created is null
                ? Result.Failure<ExternalReference>(IncidentErrors.FilingFailed)
                : Result.Success(new ExternalReference(TargetSystem.Erp, created.Id, created.Url));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Échec de création de l'incident ERP {IncidentId}", filing.Id.Value);
            return Result.Failure<ExternalReference>(IncidentErrors.FilingFailed);
        }
    }

    private sealed record ErpIncidentRequest(
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("description")] string Description,
        [property: JsonPropertyName("severity")] string Severity,
        [property: JsonPropertyName("objectReference")] string? ObjectReference,
        [property: JsonPropertyName("reporterEntraObjectId")] string ReporterEntraObjectId);

    private sealed record ErpIncidentResponse(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("url")] Uri Url);
}
