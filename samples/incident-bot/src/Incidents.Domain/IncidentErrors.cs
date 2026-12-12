using Usine.Kernel.Shared;

namespace Incidents.Domain;

public static class IncidentErrors
{
    public static readonly TranslationKey InvalidTitle = new("incidents.invalid_title");
    public static readonly TranslationKey InvalidDescription = new("incidents.invalid_description");
    public static readonly TranslationKey InvalidPerson = new("incidents.invalid_person");
    public static readonly TranslationKey InvalidDeliveryKey = new("incidents.invalid_delivery_key");
    public static readonly TranslationKey InvalidErpObject = new("incidents.invalid_erp_object");
    public static readonly TranslationKey NotFound = new("incidents.not_found");
    public static readonly TranslationKey ConfirmationRequired = new("incidents.confirmation_required");
    public static readonly TranslationKey NotAwaitingConfirmation = new("incidents.not_awaiting_confirmation");
    public static readonly TranslationKey NotAnApprover = new("incidents.not_an_approver");
    public static readonly TranslationKey FourEyesRequired = new("incidents.four_eyes_required");
    public static readonly TranslationKey NotReadyToFile = new("incidents.not_ready_to_file");
    public static readonly TranslationKey WrongTargetSystem = new("incidents.wrong_target_system");
    public static readonly TranslationKey FilingFailed = new("incidents.filing_failed");
}
