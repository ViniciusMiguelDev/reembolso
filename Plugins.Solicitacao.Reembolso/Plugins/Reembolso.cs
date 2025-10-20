using Microsoft.Xrm.Sdk;
using Plugins.Solicitacao.Reembolso.Repositories.Implementations;
using System;

namespace Plugins.Solicitacao.Reembolso.Plugins

{
    public class Reembolso : PluginBase
    {
        private readonly ReembolsoService _reembolsoService;

        public Reembolso() : base(typeof(Reembolso))
        {
            _reembolsoService = new ReembolsoService(
                new ReembolsoRepository()
                );
        }

        protected override void ExecuteDataversePlugin(ILocalPluginContext localContext)
        {
            var serviceProvider = localContext.ServiceProvider;

            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            var tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));

            var serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            var service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                _reembolsoService.ProcessarReembolso(context, service);
            }
            catch (Exception ex)
            {
                tracing.Trace($"[ReembolsoPlugin] Erro: {ex}");
                throw new InvalidPluginExecutionException(ex.Message);
            }

        }

    }
}