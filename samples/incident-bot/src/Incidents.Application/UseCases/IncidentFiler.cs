using Incidents.Application.Ports;
using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.UseCases;

/// <summary>Envoie une déclaration prête à sa source de vérité, puis enregistre le résultat.</summary>
internal sealed class IncidentFiler(
    IIncidentDeclarationRepository repository,
    IIncidentTrackers trackers,
    ICurrentDateTimeProvider clock)
{
    public async Task<Result<IncidentOutcome>> FileIfReady(IncidentDeclaration declaration, CancellationToken cancellationToken)
    {
        Result<IncidentFiling> filing = declaration.RequestFiling();
        if (filing.IsFailure)
        {
            await repository.Save(declaration, cancellationToken);
            return Result.Success(declaration.ToOutcome());
        }

        Result<ExternalReference> filed = await trackers.For(filing.Value!.Target).File(filing.Value, cancellationToken);
        if (filed.IsFailure)
        {
            await repository.Save(declaration, cancellationToken);
            return Result.Failure<IncidentOutcome>(IncidentErrors.FilingFailed);
        }

        Result marked = declaration.MarkFiled(filed.Value!, clock.UtcNow);
        if (marked.IsFailure)
        {
            return Result.Failure<IncidentOutcome>(marked.ErrorKey!.Value);
        }

        await repository.Save(declaration, cancellationToken);
        return Result.Success(declaration.ToOutcome());
    }
}
