using System.Text.Json.Nodes;
using Incidents.Domain;

namespace Incidents.Teams.Cards;

/// <summary>Cartes adaptatives (schéma 1.4, Action.Execute). Aucune donnée sensible : titre, statut, lien.</summary>
public static class IncidentCards
{
    public const string DeclareVerb = "incident.declare";
    public const string ConfirmVerb = "incident.confirm";

    public static string DeclarationForm(Guid formId) => Card(
        [
            Text("Déclarer un incident", bold: true, size: "Large"),
            Text("Ne colle pas de contenu de dossier client : décris le symptôme et l'objet concerné.", subtle: true),
            Input("title", "Titre", "Ex. La facturation des honoraires échoue", multiline: false),
            Input("description", "Ce qui se passe", "Symptôme, depuis quand, qui est touché", multiline: true),
            Choice("severity", "Gravité", [("Low", "Faible"), ("Medium", "Moyenne"), ("High", "Haute"), ("Critical", "Critique")], "Medium"),
            Choice("category", "Concerne", [("SaasProduct", "Notre application SaaS"), ("BusinessOperation", "Un objet de l'ERP (facture, commande…)")], "SaasProduct"),
            Input("erpObject", "Référence ERP (optionnelle)", "Ex. FAC-2026-00123", multiline: false),
        ],
        [Execute("Déclarer", DeclareVerb, new JsonObject { ["formId"] = formId.ToString() })]);

    public static string Outcome(IncidentOutcome outcome) => outcome.Status switch
    {
        IncidentStatus.Filed => Card(
            [
                Text("Incident créé", bold: true, size: "Large", color: "Good"),
                Facts(("Titre", outcome.Title), ("Dans", SystemName(outcome.Target)), ("Référence", outcome.External!.Id)),
            ],
            [new JsonObject { ["type"] = "Action.OpenUrl", ["title"] = "Ouvrir", ["url"] = outcome.External.Link.ToString() }]),
        IncidentStatus.AwaitingConfirmation => Card(
            [
                Text("Validation requise", bold: true, size: "Large", color: "Warning"),
                Text($"« {outcome.Title} » sera créé dans {SystemName(outcome.Target)} après validation par un approbateur.", wrap: true),
            ],
            [Execute("Valider la création", ConfirmVerb, new JsonObject { ["incidentId"] = outcome.Id.Value.ToString() })]),
        _ => Card(
            [Text("Incident enregistré, création en cours. Réessaie dans un instant si rien ne change.", wrap: true)],
            []),
    };

    public static string Error(string message) => Card([Text(message, color: "Attention", wrap: true)], []);

    private static string SystemName(TargetSystem system) => system == TargetSystem.Erp ? "l'ERP" : "Azure DevOps";

    private static string Card(JsonNode[] body, JsonNode[] actions) => new JsonObject
    {
        ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
        ["type"] = "AdaptiveCard",
        ["version"] = "1.4",
        ["body"] = new JsonArray(body),
        ["actions"] = new JsonArray(actions),
    }.ToJsonString();

    private static JsonObject Text(string text, bool bold = false, string? size = null, string? color = null, bool subtle = false, bool wrap = true)
    {
        JsonObject block = new() { ["type"] = "TextBlock", ["text"] = text, ["wrap"] = wrap };
        if (bold) block["weight"] = "Bolder";
        if (size is not null) block["size"] = size;
        if (color is not null) block["color"] = color;
        if (subtle) block["isSubtle"] = true;
        return block;
    }

    private static JsonObject Input(string id, string label, string placeholder, bool multiline) => new()
    {
        ["type"] = "Input.Text", ["id"] = id, ["label"] = label, ["placeholder"] = placeholder, ["isMultiline"] = multiline,
    };

    private static JsonObject Choice(string id, string label, (string Value, string Title)[] choices, string value) => new()
    {
        ["type"] = "Input.ChoiceSet", ["id"] = id, ["label"] = label, ["value"] = value,
        ["choices"] = new JsonArray([.. choices.Select(c => (JsonNode)new JsonObject { ["title"] = c.Title, ["value"] = c.Value })]),
    };

    private static JsonObject Facts(params (string Title, string Value)[] facts) => new()
    {
        ["type"] = "FactSet",
        ["facts"] = new JsonArray([.. facts.Select(f => (JsonNode)new JsonObject { ["title"] = f.Title, ["value"] = f.Value })]),
    };

    private static JsonObject Execute(string title, string verb, JsonObject data) => new()
    {
        ["type"] = "Action.Execute", ["title"] = title, ["verb"] = verb, ["data"] = data,
    };
}
