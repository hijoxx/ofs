using Incidents.Application.UseCases;
using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.UnitTests;

public sealed class ConfirmIncidentUseCaseTests
{
    private static async Task<(IncidentScenario Scenario, IncidentId Id)> DeclaredErpIncident()
    {
        IncidentScenario scenario = new();
        Result<IncidentOutcome> declared = await scenario.Declare.HandleAsync(IncidentScenario.Command(category: IncidentCategory.BusinessOperation));
        return (scenario, declared.Value!.Id);
    }

    [Fact]
    public async Task Should_FileInErp_When_AnotherApproverConfirms()
    {
        (IncidentScenario scenario, IncidentId id) = await DeclaredErpIncident();

        Result<IncidentOutcome> outcome = await scenario.Confirm.HandleAsync(new ConfirmIncidentCommand(id, IncidentScenario.Approver));

        Assert.Equal(IncidentStatus.Filed, outcome.Value!.Status);
        Assert.Equal("Erp-1", outcome.Value.External!.Id);
        IncidentDeclarationSnapshot saved = Assert.Single(scenario.Repository.Snapshots);
        Assert.Equal(IncidentScenario.Approver.EntraObjectId, saved.ApproverEntraObjectId);
    }

    [Fact]
    public async Task Should_RequireFourEyes_When_ReporterConfirmsOwnErpIncident()
    {
        (IncidentScenario scenario, IncidentId id) = await DeclaredErpIncident();

        Result<IncidentOutcome> outcome = await scenario.Confirm.HandleAsync(new ConfirmIncidentCommand(id, IncidentScenario.Reporter));

        Assert.Equal(IncidentErrors.FourEyesRequired, outcome.ErrorKey);
        Assert.Equal(0, scenario.Erp.Calls);
    }

    [Fact]
    public async Task Should_Refuse_When_PersonIsNotAnApprover()
    {
        (IncidentScenario scenario, IncidentId id) = await DeclaredErpIncident();

        Result<IncidentOutcome> outcome = await scenario.Confirm.HandleAsync(new ConfirmIncidentCommand(id, IncidentScenario.Stranger));

        Assert.Equal(IncidentErrors.NotAnApprover, outcome.ErrorKey);
        Assert.Equal(IncidentStatus.AwaitingConfirmation, Assert.Single(scenario.Repository.Snapshots).Status);
    }

    [Fact]
    public async Task Should_Refuse_When_IncidentIsAlreadyFiled()
    {
        (IncidentScenario scenario, IncidentId id) = await DeclaredErpIncident();
        await scenario.Confirm.HandleAsync(new ConfirmIncidentCommand(id, IncidentScenario.Approver));

        Result<IncidentOutcome> second = await scenario.Confirm.HandleAsync(new ConfirmIncidentCommand(id, IncidentScenario.Approver));

        Assert.Equal(IncidentErrors.NotAwaitingConfirmation, second.ErrorKey);
        Assert.Equal(1, scenario.Erp.Calls);
    }

    [Fact]
    public async Task Should_Fail_When_IncidentDoesNotExist()
    {
        IncidentScenario scenario = new();

        Result<IncidentOutcome> outcome = await scenario.Confirm.HandleAsync(new ConfirmIncidentCommand(IncidentId.New(), IncidentScenario.Approver));

        Assert.Equal(IncidentErrors.NotFound, outcome.ErrorKey);
    }
}
