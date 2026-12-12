using Usine.Kernel.Shared;

namespace Incidents.Domain;

public sealed record IncidentDeclaredEvent(IncidentId Id, TargetSystem Target, bool RequiresConfirmation, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record IncidentConfirmedEvent(IncidentId Id, string ApproverEntraObjectId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record IncidentFiledEvent(IncidentId Id, TargetSystem Target, string ExternalId, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Ce que l'adapter d'une source de vérité reçoit pour créer l'incident.</summary>
public sealed record IncidentFiling(
    IncidentId Id,
    DeliveryKey Key,
    TargetSystem Target,
    IncidentTitle Title,
    IncidentDescription Description,
    Severity Severity,
    ErpObjectReference? ErpObject,
    Person Reporter);

/// <summary>Projection pour l'interface (carte Teams, console).</summary>
public sealed record IncidentOutcome(IncidentId Id, IncidentStatus Status, TargetSystem Target, string Title, ExternalReference? External);

public sealed record IncidentDeclarationSnapshot(
    Guid Id,
    string DeliveryKey,
    string Title,
    string Description,
    Severity Severity,
    IncidentCategory Category,
    string? ErpObject,
    string ReporterEntraObjectId,
    string ReporterDisplayName,
    TargetSystem Target,
    IncidentStatus Status,
    string? ApproverEntraObjectId,
    string? ExternalId,
    string? ExternalLink,
    DateTimeOffset DeclaredAt);

public sealed class IncidentDeclaration : AggregateRoot<IncidentId>
{
    private readonly DeliveryKey _key;
    private readonly IncidentTitle _title;
    private readonly IncidentDescription _description;
    private readonly Severity _severity;
    private readonly IncidentCategory _category;
    private readonly ErpObjectReference? _erpObject;
    private readonly Person _reporter;
    private readonly TargetSystem _target;
    private readonly DateTimeOffset _declaredAt;
    private IncidentStatus _status;
    private string? _approverEntraObjectId;
    private ExternalReference? _external;

    private IncidentDeclaration(
        IncidentId id,
        DeliveryKey key,
        IncidentTitle title,
        IncidentDescription description,
        Severity severity,
        IncidentCategory category,
        ErpObjectReference? erpObject,
        Person reporter,
        TargetSystem target,
        IncidentStatus status,
        DateTimeOffset declaredAt)
        : base(id)
    {
        _key = key;
        _title = title;
        _description = description;
        _severity = severity;
        _category = category;
        _erpObject = erpObject;
        _reporter = reporter;
        _target = target;
        _status = status;
        _declaredAt = declaredAt;
    }

    public static IncidentDeclaration Declare(
        IncidentId id,
        DeliveryKey key,
        IncidentTitle title,
        IncidentDescription description,
        Severity severity,
        IncidentCategory category,
        ErpObjectReference? erpObject,
        Person reporter,
        DateTimeOffset now)
    {
        TargetSystem target = IncidentRouting.TargetFor(category, erpObject);
        bool requiresConfirmation = IncidentRouting.RequiresConfirmation(target, severity);
        IncidentStatus status = requiresConfirmation ? IncidentStatus.AwaitingConfirmation : IncidentStatus.ReadyToFile;

        IncidentDeclaration declaration = new(id, key, title, description, severity, category, erpObject, reporter, target, status, now);
        declaration.Raise(new IncidentDeclaredEvent(id, target, requiresConfirmation, now));
        return declaration;
    }

    /// <summary>La gate humaine : un approbateur habilité, et jamais le déclarant lui-même pour l'ERP.</summary>
    public Result Confirm(Person approver, ApproverRoster roster, DateTimeOffset now)
    {
        if (_status != IncidentStatus.AwaitingConfirmation)
        {
            return Result.Failure(IncidentErrors.NotAwaitingConfirmation);
        }

        if (!roster.Allows(approver, _target))
        {
            return Result.Failure(IncidentErrors.NotAnApprover);
        }

        if (_target == TargetSystem.Erp && approver.IsSamePersonAs(_reporter))
        {
            return Result.Failure(IncidentErrors.FourEyesRequired);
        }

        _status = IncidentStatus.ReadyToFile;
        _approverEntraObjectId = approver.EntraObjectId;
        Raise(new IncidentConfirmedEvent(Id, approver.EntraObjectId, now));
        return Result.Success();
    }

    /// <summary>Ce qu'il faut envoyer à la source de vérité, seulement si la déclaration est prête.</summary>
    public Result<IncidentFiling> RequestFiling() =>
        _status == IncidentStatus.ReadyToFile
            ? Result.Success(new IncidentFiling(Id, _key, _target, _title, _description, _severity, _erpObject, _reporter))
            : Result.Failure<IncidentFiling>(_status == IncidentStatus.AwaitingConfirmation
                ? IncidentErrors.ConfirmationRequired
                : IncidentErrors.NotReadyToFile);

    public Result MarkFiled(ExternalReference reference, DateTimeOffset now)
    {
        if (_status != IncidentStatus.ReadyToFile)
        {
            return Result.Failure(IncidentErrors.NotReadyToFile);
        }

        if (reference.System != _target)
        {
            return Result.Failure(IncidentErrors.WrongTargetSystem);
        }

        _status = IncidentStatus.Filed;
        _external = reference;
        Raise(new IncidentFiledEvent(Id, _target, reference.Id, now));
        return Result.Success();
    }

    public IncidentOutcome ToOutcome() => new(Id, _status, _target, _title.Value, _external);

    public IncidentDeclarationSnapshot ToSnapshot() => new(
        Id.Value,
        _key.Value,
        _title.Value,
        _description.Value,
        _severity,
        _category,
        _erpObject?.Value,
        _reporter.EntraObjectId,
        _reporter.DisplayName,
        _target,
        _status,
        _approverEntraObjectId,
        _external?.Id,
        _external?.Link.ToString(),
        _declaredAt);

    public static IncidentDeclaration FromSnapshot(IncidentDeclarationSnapshot snapshot)
    {
        IncidentDeclaration declaration = new(
            new IncidentId(snapshot.Id),
            DeliveryKey.Create(snapshot.DeliveryKey).Value!,
            IncidentTitle.Create(snapshot.Title).Value!,
            IncidentDescription.Create(snapshot.Description).Value!,
            snapshot.Severity,
            snapshot.Category,
            ErpObjectReference.CreateOptional(snapshot.ErpObject).Value,
            Person.Create(snapshot.ReporterEntraObjectId, snapshot.ReporterDisplayName).Value!,
            snapshot.Target,
            snapshot.Status,
            snapshot.DeclaredAt)
        {
            _approverEntraObjectId = snapshot.ApproverEntraObjectId,
            _external = snapshot.ExternalId is null || snapshot.ExternalLink is null
                ? null
                : new ExternalReference(snapshot.Target, snapshot.ExternalId, new Uri(snapshot.ExternalLink)),
        };
        return declaration;
    }
}
