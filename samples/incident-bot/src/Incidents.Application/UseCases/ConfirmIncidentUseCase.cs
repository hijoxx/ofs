using Incidents.Application.Ports;
using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.UseCases;

public sealed class ConfirmIncidentUseCase(
    IIncidentDeclarationRepository repository,
    IIncidentTrackers trackers,
    IApproverRosterProvider rosters,
    ICurrentDateTimeProvider clock)
    : IUseCase<ConfirmIncidentCommand, IncidentOutcome>
{
    private readonly IncidentFiler _filer = new(repository, trackers, clock);

    public async Task<Result<IncidentOutcome>> HandleAsync(ConfirmIncidentCommand command, CancellationToken cancellationToken = default)
    {
        IncidentDeclaration? declaration = await repository.GetById(command.Id, cancellationToken);
        if (declaration is null)
        {
            return Result.Failure<IncidentOutcome>(IncidentErrors.NotFound);
        }

        ApproverRoster roster = await rosters.Current(cancellationToken);
        Result confirmed = declaration.Confirm(command.Approver, roster, clock.UtcNow);
        if (confirmed.IsFailure)
        {
            return Result.Failure<IncidentOutcome>(confirmed.ErrorKey!.Value);
        }

        return await _filer.FileIfReady(declaration, cancellationToken);
    }
}
