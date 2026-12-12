using System.Text.Json;
using System.Text.Json.Serialization;
using Incidents.Application.UseCases;
using Incidents.Domain;
using Microsoft.Agents.Core.Models;
using Usine.Kernel.Shared;

namespace Incidents.Teams;

/// <summary>Frontière : les primitives de la carte deviennent des types du domaine, une seule fois, ici.</summary>
public static class CardInputMapper
{
    private static readonly TranslationKey InvalidForm = new("incidents.invalid_form");

    public static Result<DeclareIncidentCommand> ToDeclare(object data, IActivity activity)
    {
        DeclarationInput? input = Read<DeclarationInput>(data);
        if (input is null
            || !Enum.TryParse(input.Severity, out Severity severity)
            || !Enum.TryParse(input.Category, out IncidentCategory category))
        {
            return Result.Failure<DeclareIncidentCommand>(InvalidForm);
        }

        // Clé stable par formulaire : un double clic ou un retry Teams ne crée pas deux incidents.
        Result<DeliveryKey> key = DeliveryKey.Create($"teams:{activity.Conversation?.Id}:{input.FormId}");
        Result<IncidentTitle> title = IncidentTitle.Create(input.Title);
        Result<IncidentDescription> description = IncidentDescription.Create(input.Description);
        Result<ErpObjectReference?> erpObject = ErpObjectReference.CreateOptional(input.ErpObject);
        Result<Person> reporter = ToPerson(activity);

        TranslationKey? error = key.ErrorKey ?? title.ErrorKey ?? description.ErrorKey ?? erpObject.ErrorKey ?? reporter.ErrorKey;
        return error is { } failure
            ? Result.Failure<DeclareIncidentCommand>(failure)
            : Result.Success(new DeclareIncidentCommand(key.Value!, title.Value!, description.Value!, severity, category, erpObject.Value, reporter.Value!));
    }

    public static Result<ConfirmIncidentCommand> ToConfirm(object data, IActivity activity)
    {
        ConfirmationInput? input = Read<ConfirmationInput>(data);
        if (input is null || !Guid.TryParse(input.IncidentId, out Guid id))
        {
            return Result.Failure<ConfirmIncidentCommand>(InvalidForm);
        }

        Result<Person> approver = ToPerson(activity);
        return approver.IsFailure
            ? Result.Failure<ConfirmIncidentCommand>(approver.ErrorKey!.Value)
            : Result.Success(new ConfirmIncidentCommand(new IncidentId(id), approver.Value!));
    }

    private static Result<Person> ToPerson(IActivity activity) => Person.Create(activity.From?.AadObjectId, activity.From?.Name);

    private static T? Read<T>(object data) where T : class =>
        data is null ? null : JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(data));

    private sealed record DeclarationInput(
        [property: JsonPropertyName("formId")] string? FormId,
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("description")] string? Description,
        [property: JsonPropertyName("severity")] string? Severity,
        [property: JsonPropertyName("category")] string? Category,
        [property: JsonPropertyName("erpObject")] string? ErpObject);

    private sealed record ConfirmationInput([property: JsonPropertyName("incidentId")] string? IncidentId);
}
