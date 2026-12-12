using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Incidents.Application.Ports;
using Incidents.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Usine.Kernel.Shared;

namespace Incidents.Infrastructure.AzureDevOps;

public sealed class AzureDevOpsOptions
{
    public const string SectionName = "Incidents:AzureDevOps";

    /// <summary>Ex. https://dev.azure.com/mon-organisation</summary>
    [Required]
    public Uri? OrganizationUrl { get; init; }

    [Required]
    public string Project { get; init; } = string.Empty;

    public string WorkItemType { get; init; } = "Bug";

    public string? AreaPath { get; init; }
}

/// <summary>Fournit un jeton pour l'API Azure DevOps (identité managée / workload identity en production).</summary>
public interface IAzureDevOpsTokenSource
{
    Task<string> GetToken(CancellationToken cancellationToken);
}

/// <summary>
/// Crée l'incident comme work item Azure DevOps. Idempotent : la clé de livraison devient un tag,
/// et un work item portant déjà ce tag est réutilisé au lieu d'en créer un second.
/// </summary>
public sealed class AzureDevOpsIncidentTracker(
    HttpClient http,
    IAzureDevOpsTokenSource tokens,
    IOptions<AzureDevOpsOptions> options,
    ILogger<AzureDevOpsIncidentTracker> logger)
    : IIncidentTracker
{
    private const string ApiVersion = "7.1";
    private readonly AzureDevOpsOptions _options = options.Value;

    public TargetSystem System => TargetSystem.AzureDevOps;

    public async Task<Result<ExternalReference>> File(IncidentFiling filing, CancellationToken cancellationToken)
    {
        try
        {
            string tag = IdempotencyTag(filing.Key);
            int? existing = await FindByTag(tag, cancellationToken);
            int id = existing ?? await Create(filing, tag, cancellationToken);
            return Result.Success(new ExternalReference(TargetSystem.AzureDevOps, id.ToString(), EditLink(id)));
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Échec de création du work item pour l'incident {IncidentId}", filing.Id.Value);
            return Result.Failure<ExternalReference>(IncidentErrors.FilingFailed);
        }
    }

    internal static string IdempotencyTag(DeliveryKey key)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key.Value));
        return "usine-key-" + Convert.ToHexStringLower(hash)[..16];
    }

    internal static object[] PatchDocument(IncidentFiling filing, string tag, string? areaPath)
    {
        List<object> operations =
        [
            new PatchOperation("/fields/System.Title", filing.Title.Value),
            new PatchOperation("/fields/System.Description", DescriptionHtml(filing)),
            new PatchOperation("/fields/Microsoft.VSTS.Common.Severity", SeverityValue(filing.Severity)),
            new PatchOperation("/fields/System.Tags", $"usine; incident; {tag}"),
        ];
        if (!string.IsNullOrWhiteSpace(areaPath))
        {
            operations.Add(new PatchOperation("/fields/System.AreaPath", areaPath));
        }

        return [.. operations];
    }

    private async Task<int?> FindByTag(string tag, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = await Authorized(HttpMethod.Post, $"{Base()}/_apis/wit/wiql?api-version={ApiVersion}", cancellationToken);
        request.Content = JsonContent.Create(new
        {
            query = $"SELECT [System.Id] FROM WorkItems WHERE [System.TeamProject] = @project AND [System.Tags] CONTAINS '{tag}'",
        });
        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        WiqlResult? result = await response.Content.ReadFromJsonAsync<WiqlResult>(cancellationToken);
        return result?.WorkItems.FirstOrDefault()?.Id;
    }

    private async Task<int> Create(IncidentFiling filing, string tag, CancellationToken cancellationToken)
    {
        string url = $"{Base()}/_apis/wit/workitems/${Uri.EscapeDataString(_options.WorkItemType)}?api-version={ApiVersion}";
        using HttpRequestMessage request = await Authorized(HttpMethod.Post, url, cancellationToken);
        request.Content = new StringContent(
            JsonSerializer.Serialize(PatchDocument(filing, tag, _options.AreaPath)),
            Encoding.UTF8,
            "application/json-patch+json");
        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        WorkItem? created = await response.Content.ReadFromJsonAsync<WorkItem>(cancellationToken);
        return created?.Id ?? throw new HttpRequestException("Réponse Azure DevOps sans identifiant de work item.");
    }

    private async Task<HttpRequestMessage> Authorized(HttpMethod method, string url, CancellationToken cancellationToken)
    {
        HttpRequestMessage request = new(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetToken(cancellationToken));
        return request;
    }

    private string Base() => $"{_options.OrganizationUrl!.ToString().TrimEnd('/')}/{Uri.EscapeDataString(_options.Project)}";

    private Uri EditLink(int id) => new($"{Base()}/_workitems/edit/{id}");

    private static string DescriptionHtml(IncidentFiling filing) =>
        $"<p>{WebUtility.HtmlEncode(filing.Description.Value)}</p>"
        + $"<p><i>Déclaré via Usine par {WebUtility.HtmlEncode(filing.Reporter.DisplayName)}.</i></p>";

    private static string SeverityValue(Severity severity) => severity switch
    {
        Severity.Critical => "1 - Critical",
        Severity.High => "2 - High",
        Severity.Medium => "3 - Medium",
        _ => "4 - Low",
    };

    private sealed record PatchOperation(
        [property: JsonPropertyName("path")] string Path,
        [property: JsonPropertyName("value")] string Value)
    {
        [JsonPropertyName("op")]
        public string Op => "add";
    }

    private sealed record WiqlResult([property: JsonPropertyName("workItems")] IReadOnlyList<WorkItem> WorkItems);

    private sealed record WorkItem([property: JsonPropertyName("id")] int Id);
}
