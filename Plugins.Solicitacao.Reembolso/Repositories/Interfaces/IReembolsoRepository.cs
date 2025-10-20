using Microsoft.Xrm.Sdk;
using System;

namespace Plugins.Solicitacao.Reembolso.Repositories.Interfaces
{

    public interface IReembolsoRepository
    {
        Money GetPrecoTipoDespesa(EntityReference tipoDespesaRef, IOrganizationService service);
        bool TemSolicitacaoEnviadaPendente(Guid colaboradorId, Guid solicitacaoAtualId, IOrganizationService service);
        bool TemAprovacaoProcessada(Guid solicitacaoId, IOrganizationService service);
    }
}