using Azure.Core;

namespace Incidents.Infrastructure.AzureDevOps;

/// <summary>Jeton Entra ID pour Azure DevOps : aucun PAT stocké, identité managée ou workload identity.</summary>
public sealed class AzureCredentialTokenSource(TokenCredential credential) : IAzureDevOpsTokenSource
{
    // Identifiant de ressource Entra d'Azure DevOps.
    private static readonly TokenRequestContext Context = new(["499b84ac-1321-427f-aa17-267ca6975798/.default"]);

    public async Task<string> GetToken(CancellationToken cancellationToken) =>
        (await credential.GetTokenAsync(Context, cancellationToken)).Token;
}
