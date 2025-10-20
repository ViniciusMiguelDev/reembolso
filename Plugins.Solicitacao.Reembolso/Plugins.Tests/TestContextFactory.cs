using System;
using Microsoft.Xrm.Sdk;
using FakeXrmEasy;

namespace Plugins.Solicitacao.Reembolso.Plugins.Tests
{
    // Interface para abstrair o contexto de testes e permitir futura troca de implementação
    internal interface ICrmTestContext
    {
        IOrganizationService Service { get; }
        void Seed(params Entity[] entities);
        IPluginExecutionContext CreatePluginContext(string messageName, Entity target, Guid? primaryId = null);
    }

    internal class CrmTestContext : ICrmTestContext
    {
        private readonly XrmFakedContext _inner = new XrmFakedContext();
        public IOrganizationService Service { get; }

        public CrmTestContext()
        {
            Service = _inner.GetOrganizationService();
        }

        public void Seed(params Entity[] entities)
        {
            if (entities != null && entities.Length > 0)
            {
                _inner.Initialize(entities);
            }
        }

        public IPluginExecutionContext CreatePluginContext(string messageName, Entity target, Guid? primaryId = null)
        {
            var ctx = _inner.GetDefaultPluginContext();
            ctx.InputParameters.Clear();
            if (target != null)
            {
                if (primaryId.HasValue && primaryId.Value != Guid.Empty)
                {
                    target.Id = primaryId.Value;
                }
                ctx.InputParameters["Target"] = target;
                ((XrmFakedPluginExecutionContext)ctx).PrimaryEntityId = target.Id;
            }
            ((XrmFakedPluginExecutionContext)ctx).MessageName = messageName;
            return ctx;
        }
    }
}
