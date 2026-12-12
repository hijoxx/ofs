using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.Ports;

public interface IIncidentDeclarationRepository
{
    Task<IncidentDeclaration?> FindByDeliveryKey(DeliveryKey key, CancellationToken cancellationToken);
    Task<IncidentDeclaration?> GetById(IncidentId id, CancellationToken cancellationToken);
    Task Save(IncidentDeclaration declaration, CancellationToken cancellationToken);
}

/// <summary>Une source de vérité qui sait enregistrer un incident (Azure DevOps, ERP…). Doit être idempotente sur la clé.</summary>
public interface IIncidentTracker
{
    TargetSystem System { get; }
    Task<Result<ExternalReference>> File(IncidentFiling filing, CancellationToken cancellationToken);
}

public interface IIncidentTrackers
{
    IIncidentTracker For(TargetSystem system);
}

public interface IApproverRosterProvider
{
    Task<ApproverRoster> Current(CancellationToken cancellationToken);
}
