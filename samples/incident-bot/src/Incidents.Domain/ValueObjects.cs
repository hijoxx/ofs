using Usine.Kernel.Shared;

namespace Incidents.Domain;

public readonly record struct IncidentId(Guid Value)
{
    public static IncidentId New() => new(Guid.NewGuid());
}

public enum Severity { Low, Medium, High, Critical }

/// <summary>Ce que concerne l'incident ; décide de la source de vérité qui le reçoit.</summary>
public enum IncidentCategory { SaasProduct, BusinessOperation }

public enum TargetSystem { AzureDevOps, Erp }

public enum IncidentStatus { AwaitingConfirmation, ReadyToFile, Filed }

public sealed record IncidentTitle
{
    public string Value { get; }

    private IncidentTitle(string value) => Value = value;

    public static Result<IncidentTitle> Create(string? raw)
    {
        string value = raw?.Trim() ?? string.Empty;
        return value.Length is >= 5 and <= 200
            ? Result.Success(new IncidentTitle(value))
            : Result.Failure<IncidentTitle>(IncidentErrors.InvalidTitle);
    }
}

public sealed record IncidentDescription
{
    public string Value { get; }

    private IncidentDescription(string value) => Value = value;

    public static Result<IncidentDescription> Create(string? raw)
    {
        string value = raw?.Trim() ?? string.Empty;
        return value.Length is >= 10 and <= 4000
            ? Result.Success(new IncidentDescription(value))
            : Result.Failure<IncidentDescription>(IncidentErrors.InvalidDescription);
    }
}

/// <summary>Une personne identifiée par son compte Entra ID (jamais par son nom affiché).</summary>
public sealed record Person
{
    public string EntraObjectId { get; }
    public string DisplayName { get; }

    private Person(string entraObjectId, string displayName)
    {
        EntraObjectId = entraObjectId;
        DisplayName = displayName;
    }

    public static Result<Person> Create(string? entraObjectId, string? displayName)
    {
        if (!Guid.TryParse(entraObjectId, out Guid id) || string.IsNullOrWhiteSpace(displayName))
        {
            return Result.Failure<Person>(IncidentErrors.InvalidPerson);
        }

        return Result.Success(new Person(id.ToString(), displayName.Trim()));
    }

    public bool IsSamePersonAs(Person other) => EntraObjectId == other.EntraObjectId;
}

/// <summary>Clé d'idempotence : la même livraison (message Teams, webhook) ne crée jamais deux incidents.</summary>
public sealed record DeliveryKey
{
    public string Value { get; }

    private DeliveryKey(string value) => Value = value;

    public static Result<DeliveryKey> Create(string? raw)
    {
        string value = raw?.Trim() ?? string.Empty;
        return value.Length is > 0 and <= 200
            ? Result.Success(new DeliveryKey(value))
            : Result.Failure<DeliveryKey>(IncidentErrors.InvalidDeliveryKey);
    }
}

/// <summary>Référence d'un objet métier de l'ERP (facture, commande, note de frais…).</summary>
public sealed record ErpObjectReference
{
    public string Value { get; }

    private ErpObjectReference(string value) => Value = value;

    public static Result<ErpObjectReference?> CreateOptional(string? raw)
    {
        string value = raw?.Trim() ?? string.Empty;
        if (value.Length == 0)
        {
            return Result.Success<ErpObjectReference?>(null);
        }

        return value.Length <= 64 && value.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '/')
            ? Result.Success<ErpObjectReference?>(new ErpObjectReference(value))
            : Result.Failure<ErpObjectReference?>(IncidentErrors.InvalidErpObject);
    }
}

/// <summary>L'incident tel qu'il existe dans la source de vérité (work item ADO, ticket ERP).</summary>
public sealed record ExternalReference(TargetSystem System, string Id, Uri Link);

/// <summary>Qui peut confirmer un incident, par source de vérité.</summary>
public sealed class ApproverRoster
{
    private readonly IReadOnlyDictionary<TargetSystem, IReadOnlySet<string>> _approvers;

    private ApproverRoster(IReadOnlyDictionary<TargetSystem, IReadOnlySet<string>> approvers) => _approvers = approvers;

    public static ApproverRoster Create(IReadOnlyDictionary<TargetSystem, IReadOnlyCollection<string>> entraObjectIdsBySystem)
    {
        Dictionary<TargetSystem, IReadOnlySet<string>> approvers = entraObjectIdsBySystem.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlySet<string>)pair.Value.ToHashSet(StringComparer.OrdinalIgnoreCase));
        return new ApproverRoster(approvers);
    }

    public bool Allows(Person person, TargetSystem system) =>
        _approvers.TryGetValue(system, out IReadOnlySet<string>? ids) && ids.Contains(person.EntraObjectId);
}
