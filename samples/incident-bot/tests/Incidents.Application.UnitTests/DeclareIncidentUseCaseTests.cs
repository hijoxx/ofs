using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.UnitTests;

public sealed class DeclareIncidentUseCaseTests
{
    [Fact]
    public async Task Should_FileInAzureDevOps_When_SaasIncidentIsNotCritical()
    {
        IncidentScenario scenario = new();

        Result<IncidentOutcome> outcome = await scenario.Declare.HandleAsync(IncidentScenario.Command());

        Assert.True(outcome.IsSuccess);
        Assert.Equal(IncidentStatus.Filed, outcome.Value!.Status);
        Assert.Equal(TargetSystem.AzureDevOps, outcome.Value.Target);
        IncidentDeclarationSnapshot saved = Assert.Single(scenario.Repository.Snapshots);
        Assert.Equal("AzureDevOps-1", saved.ExternalId);
        Assert.Equal(0, scenario.Erp.Calls);
    }

    [Fact]
    public async Task Should_AwaitConfirmation_When_IncidentConcernsAnErpObject()
    {
        IncidentScenario scenario = new();

        Result<IncidentOutcome> outcome = await scenario.Declare.HandleAsync(IncidentScenario.Command(erpObject: "FAC-2026-00123"));

        Assert.Equal(IncidentStatus.AwaitingConfirmation, outcome.Value!.Status);
        Assert.Equal(TargetSystem.Erp, outcome.Value.Target);
        Assert.Equal(0, scenario.Erp.Calls);
        Assert.Equal(IncidentStatus.AwaitingConfirmation, Assert.Single(scenario.Repository.Snapshots).Status);
    }

    [Fact]
    public async Task Should_AwaitConfirmation_When_SaasIncidentIsCritical()
    {
        IncidentScenario scenario = new();

        Result<IncidentOutcome> outcome = await scenario.Declare.HandleAsync(IncidentScenario.Command(severity: Severity.Critical));

        Assert.Equal(IncidentStatus.AwaitingConfirmation, outcome.Value!.Status);
        Assert.Equal(TargetSystem.AzureDevOps, outcome.Value.Target);
        Assert.Equal(0, scenario.AzureDevOps.Calls);
    }

    [Fact]
    public async Task Should_NotCreateASecondIncident_When_SameDeliveryIsReplayed()
    {
        IncidentScenario scenario = new();
        await scenario.Declare.HandleAsync(IncidentScenario.Command());

        Result<IncidentOutcome> replay = await scenario.Declare.HandleAsync(IncidentScenario.Command());

        Assert.Equal(IncidentStatus.Filed, replay.Value!.Status);
        Assert.Single(scenario.Repository.Snapshots);
        Assert.Single(scenario.AzureDevOps.Created);
    }

    [Fact]
    public async Task Should_KeepDeclarationReadyToFile_When_SourceOfTruthIsDown()
    {
        IncidentScenario scenario = new();
        scenario.AzureDevOps.IsDown = true;

        Result<IncidentOutcome> outcome = await scenario.Declare.HandleAsync(IncidentScenario.Command());

        Assert.True(outcome.IsFailure);
        Assert.Equal(IncidentErrors.FilingFailed, outcome.ErrorKey);
        Assert.Equal(IncidentStatus.ReadyToFile, Assert.Single(scenario.Repository.Snapshots).Status);
    }

    [Fact]
    public async Task Should_FileOnRetry_When_SourceOfTruthIsBackAfterAFailure()
    {
        IncidentScenario scenario = new();
        scenario.AzureDevOps.IsDown = true;
        await scenario.Declare.HandleAsync(IncidentScenario.Command());
        scenario.AzureDevOps.IsDown = false;

        Result<IncidentOutcome> retry = await scenario.Declare.HandleAsync(IncidentScenario.Command());

        Assert.Equal(IncidentStatus.Filed, retry.Value!.Status);
        Assert.Single(scenario.Repository.Snapshots);
        Assert.Single(scenario.AzureDevOps.Created);
    }
}
