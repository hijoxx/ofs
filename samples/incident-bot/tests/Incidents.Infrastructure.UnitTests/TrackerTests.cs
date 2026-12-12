using System.Net;
using Incidents.Domain;
using Incidents.Infrastructure.AzureDevOps;
using Incidents.Infrastructure.Erp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Usine.Kernel.Shared;

namespace Incidents.Infrastructure.UnitTests;

public sealed class TrackerTests
{
    private sealed class FixedToken : IAzureDevOpsTokenSource
    {
        public Task<string> GetToken(CancellationToken cancellationToken) => Task.FromResult("token-de-test");
    }

    private static readonly IncidentFiling Filing = new(
        IncidentId.New(),
        DeliveryKey.Create("teams:conv-1:form-1").Value!,
        TargetSystem.AzureDevOps,
        IncidentTitle.Create("La facturation des honoraires échoue").Value!,
        IncidentDescription.Create("Erreur 500 <script> depuis 9 h sur la génération des factures.").Value!,
        Severity.Critical,
        null,
        Person.Create("11111111-1111-1111-1111-111111111111", "Julien Roche").Value!);

    private static AzureDevOpsIncidentTracker AzureDevOps(RecordingHttpMessageHandler handler) => new(
        new HttpClient(handler),
        new FixedToken(),
        Options.Create(new AzureDevOpsOptions { OrganizationUrl = new Uri("https://dev.azure.com/acme"), Project = "Plateforme" }),
        NullLogger<AzureDevOpsIncidentTracker>.Instance);

    [Fact]
    public async Task Should_CreateWorkItemWithIdempotencyTag_When_NoWorkItemExistsForTheDelivery()
    {
        RecordingHttpMessageHandler handler = new((HttpStatusCode.OK, """{"workItems":[]}"""), (HttpStatusCode.OK, """{"id":4521}"""));

        Result<ExternalReference> result = await AzureDevOps(handler).File(Filing, CancellationToken.None);

        Assert.Equal("4521", result.Value!.Id);
        Assert.Equal("https://dev.azure.com/acme/Plateforme/_workitems/edit/4521", result.Value.Link.ToString());
        (HttpRequestMessage create, string body) = handler.Requests[1];
        Assert.Equal("https://dev.azure.com/acme/Plateforme/_apis/wit/workitems/$Bug?api-version=7.1", create.RequestUri!.ToString());
        Assert.Equal("application/json-patch+json", create.Content!.Headers.ContentType!.MediaType);
        Assert.Equal("Bearer", create.Headers.Authorization!.Scheme);
        Assert.Contains(AzureDevOpsIncidentTracker.IdempotencyTag(Filing.Key), body);
        Assert.Contains("1 - Critical", body);
        Assert.DoesNotContain("<script>", body);
    }

    [Fact]
    public async Task Should_ReuseExistingWorkItem_When_DeliveryWasAlreadyFiled()
    {
        RecordingHttpMessageHandler handler = new((HttpStatusCode.OK, """{"workItems":[{"id":77}]}"""));

        Result<ExternalReference> result = await AzureDevOps(handler).File(Filing, CancellationToken.None);

        Assert.Equal("77", result.Value!.Id);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Should_ReturnFilingFailed_When_AzureDevOpsFails()
    {
        RecordingHttpMessageHandler handler = new((HttpStatusCode.ServiceUnavailable, "{}"));

        Result<ExternalReference> result = await AzureDevOps(handler).File(Filing, CancellationToken.None);

        Assert.Equal(IncidentErrors.FilingFailed, result.ErrorKey);
    }

    [Fact]
    public async Task Should_SendIdempotencyKey_When_FilingAnErpIncident()
    {
        RecordingHttpMessageHandler handler = new((HttpStatusCode.Created, """{"id":"INC-881","url":"https://erp.interne.example/incidents/INC-881"}"""));
        ErpIncidentTracker tracker = new(new HttpClient(handler) { BaseAddress = new Uri("https://erp-api.interne.example/") }, NullLogger<ErpIncidentTracker>.Instance);

        Result<ExternalReference> result = await tracker.File(Filing with { Target = TargetSystem.Erp }, CancellationToken.None);

        Assert.Equal("INC-881", result.Value!.Id);
        (HttpRequestMessage request, _) = Assert.Single(handler.Requests);
        Assert.Equal("teams:conv-1:form-1", request.Headers.GetValues("Idempotency-Key").Single());
        Assert.Equal("https://erp-api.interne.example/api/incidents", request.RequestUri!.ToString());
    }
}
