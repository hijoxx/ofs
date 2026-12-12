using Usine.Kernel.Shared;

namespace Incidents.Teams;

/// <summary>Traduction des clés d'erreur pour l'utilisateur (jamais de code brut affiché, règle WOW).</summary>
public static class Messages
{
    private static readonly Dictionary<string, string> French = new()
    {
        ["incidents.invalid_title"] = "Le titre doit faire entre 5 et 200 caractères.",
        ["incidents.invalid_description"] = "La description doit faire entre 10 et 4 000 caractères.",
        ["incidents.invalid_person"] = "Impossible d'identifier ton compte : réessaie depuis Teams.",
        ["incidents.invalid_erp_object"] = "La référence ERP n'est pas valide.",
        ["incidents.invalid_form"] = "Le formulaire est incomplet.",
        ["incidents.not_found"] = "Cet incident n'existe plus.",
        ["incidents.not_awaiting_confirmation"] = "Cet incident a déjà été traité.",
        ["incidents.not_an_approver"] = "Tu n'es pas approbateur pour ce type d'incident.",
        ["incidents.four_eyes_required"] = "Un autre approbateur que le déclarant doit valider.",
        ["incidents.filing_failed"] = "La source de vérité ne répond pas. L'incident est gardé : réessaie dans quelques minutes.",
    };

    public static string For(TranslationKey key) =>
        French.TryGetValue(key.Value, out string? message) ? message : "Une erreur inattendue est survenue.";
}
