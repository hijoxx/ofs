using Incidents.Domain;

namespace Incidents.Application.UseCases;

/// <summary>Porte des types du domaine : la conversion depuis la carte Teams se fait dans l'adapter.</summary>
public sealed record DeclareIncidentCommand(
    DeliveryKey Key,
    IncidentTitle Title,
    IncidentDescription Description,
    Severity Severity,
    IncidentCategory Category,
    ErpObjectReference? ErpObject,
    Person Reporter);

public sealed record ConfirmIncidentCommand(IncidentId Id, Person Approver);
