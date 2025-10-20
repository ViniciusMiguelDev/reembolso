using Microsoft.Xrm.Sdk;
using System;

namespace Plugins.Solicitacao.Reembolso.Services.Interfaces
{
    public interface IReembolsoService
    {
        void ProcessarReembolso(IPluginExecutionContext context, IOrganizationService service);
        void ValidarSolicitaçãoReembolso(Entity reembolsoEntity, IOrganizationService service);
        void AtualizarReembolso(Entity reembolsoEntity, EntityReference tipoDespesaRef, IOrganizationService service);
    }
}

