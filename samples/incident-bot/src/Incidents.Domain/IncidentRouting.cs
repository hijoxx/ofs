namespace Incidents.Domain;

/// <summary>
/// Règle de routage : un incident sur un objet de l'ERP va dans l'ERP ;
/// un incident sur notre produit SaaS va dans Azure DevOps.
/// </summary>
public static class IncidentRouting
{
    public static TargetSystem TargetFor(IncidentCategory category, ErpObjectReference? erpObject) =>
        category == IncidentCategory.BusinessOperation || erpObject is not null
            ? TargetSystem.Erp
            : TargetSystem.AzureDevOps;

    /// <summary>
    /// Écrire dans l'ERP ou déclarer un incident critique passe toujours par une validation humaine
    /// (politiques « écriture via validation » et « 4 yeux »).
    /// </summary>
    public static bool RequiresConfirmation(TargetSystem target, Severity severity) =>
        target == TargetSystem.Erp || severity == Severity.Critical;
}
