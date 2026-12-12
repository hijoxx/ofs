using System.Text.Json;
using System.Text.RegularExpressions;
using Incidents.Application.UseCases;
using Incidents.Domain;
using Incidents.Teams.Cards;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Builder.App;
using Microsoft.Agents.Builder.App.AdaptiveCards;
using Microsoft.Agents.Builder.State;
using Microsoft.Agents.Core.Models;
using Usine.Kernel.Shared;

namespace Incidents.Teams;

/// <summary>
/// Adapter primaire Teams : traduit messages et clics de carte en commandes, appelle les use cases,
/// renvoie des cartes. Aucune règle métier ici.
/// </summary>
public sealed partial class IncidentAgent : AgentApplication
{
    private readonly IServiceScopeFactory _scopes;

    // non-primary: le constructeur enregistre les routes du bot (OnMessage, OnActionExecute) sur la classe de base.
    public IncidentAgent(AgentApplicationOptions options, IServiceScopeFactory scopes)
        : base(options)
    {
        _scopes = scopes;
        OnMessage(IncidentKeyword(), SendDeclarationFormAsync);
        AdaptiveCards.OnActionExecute(IncidentCards.DeclareVerb, DeclareAsync);
        AdaptiveCards.OnActionExecute(IncidentCards.ConfirmVerb, ConfirmAsync);
    }

    [GeneratedRegex(@"\bincident\b", RegexOptions.IgnoreCase)]
    private static partial Regex IncidentKeyword();

    private static Task SendDeclarationFormAsync(ITurnContext turnContext, ITurnState turnState, CancellationToken cancellationToken) =>
        turnContext.SendActivityAsync(MessageFactory.Attachment(AsAttachment(IncidentCards.DeclarationForm(Guid.NewGuid()))), cancellationToken);

    private Task<AdaptiveCardInvokeResponse> DeclareAsync(ITurnContext turnContext, ITurnState turnState, object data, CancellationToken cancellationToken) =>
        Run(CardInputMapper.ToDeclare(data, turnContext.Activity), cancellationToken);

    private Task<AdaptiveCardInvokeResponse> ConfirmAsync(ITurnContext turnContext, ITurnState turnState, object data, CancellationToken cancellationToken) =>
        Run(CardInputMapper.ToConfirm(data, turnContext.Activity), cancellationToken);

    private async Task<AdaptiveCardInvokeResponse> Run<TCommand>(Result<TCommand> command, CancellationToken cancellationToken)
    {
        if (command.IsFailure)
        {
            return AdaptiveCardInvokeResponseFactory.AdaptiveCard(IncidentCards.Error(Messages.For(command.ErrorKey!.Value)));
        }

        using IServiceScope scope = _scopes.CreateScope();
        IUseCase<TCommand, IncidentOutcome> useCase = scope.ServiceProvider.GetRequiredService<IUseCase<TCommand, IncidentOutcome>>();
        Result<IncidentOutcome> outcome = await useCase.HandleAsync(command.Value!, cancellationToken);

        return AdaptiveCardInvokeResponseFactory.AdaptiveCard(outcome.IsSuccess
            ? IncidentCards.Outcome(outcome.Value!)
            : IncidentCards.Error(Messages.For(outcome.ErrorKey!.Value)));
    }

    private static Attachment AsAttachment(string cardJson) => new()
    {
        ContentType = "application/vnd.microsoft.card.adaptive",
        Content = JsonSerializer.Deserialize<JsonElement>(cardJson),
    };
}
