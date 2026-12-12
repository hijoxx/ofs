using Incidents.Application.UseCases;
using Incidents.Domain;
using Incidents.Infrastructure.Persistence;

namespace Incidents.Application.UnitTests;

/// <summary>Assemble les vrais use cases avec des fakes, comme dans les tests sociables de WOW.</summary>
internal sealed class IncidentScenario
{
    public static readonly Person Reporter = Person.Create("11111111-1111-1111-1111-111111111111", "Julien Roche").Value!;
    public static readonly Person Approver = Person.Create("22222222-2222-2222-2222-222222222222", "Nadia Benali").Value!;
    public static readonly Person Stranger = Person.Create("33333333-3333-3333-3333-333333333333", "Paul Martin").Value!;

    public InMemoryIncidentDeclarationRepository Repository { get; } = new();
    public FakeIncidentTracker AzureDevOps { get; } = new(TargetSystem.AzureDevOps);
    public FakeIncidentTracker Erp { get; } = new(TargetSystem.Erp);
    public DeclareIncidentUseCase Declare { get; }
    public ConfirmIncidentUseCase Confirm { get; }

    public IncidentScenario()
    {
        FakeClock clock = new();
        FakeTrackers trackers = new(AzureDevOps, Erp);
        ApproverRoster roster = ApproverRoster.Create(new Dictionary<TargetSystem, IReadOnlyCollection<string>>
        {
            [TargetSystem.AzureDevOps] = [Approver.EntraObjectId],
            [TargetSystem.Erp] = [Approver.EntraObjectId, Reporter.EntraObjectId],
        });
        Declare = new DeclareIncidentUseCase(Repository, trackers, clock);
        Confirm = new ConfirmIncidentUseCase(Repository, trackers, new FakeRoster(roster), clock);
    }

    public static DeclareIncidentCommand Command(
        Severity severity = Severity.Medium,
        IncidentCategory category = IncidentCategory.SaasProduct,
        string? erpObject = null,
        string deliveryKey = "teams:conv-1:form-1") => new(
            DeliveryKey.Create(deliveryKey).Value!,
            IncidentTitle.Create("La facturation des honoraires échoue").Value!,
            IncidentDescription.Create("Depuis 9 h, la génération des factures renvoie une erreur 500.").Value!,
            severity,
            category,
            ErpObjectReference.CreateOptional(erpObject).Value,
            Reporter);
}
