using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Plugins.Solicitacao.Reembolso.Repositories.Interfaces;
using System;

namespace Plugins.Solicitacao.Reembolso.Repositories.Implementations
{

	public class ReembolsoRepository : IReembolsoRepository
    {
        private const int STATUS_APROVADO = 100000002;
        private const int STATUS_REJEITADO = 100000003;

        public Money GetPrecoTipoDespesa(EntityReference tipoDespesaRef, IOrganizationService service)
        {
            var tipoDespesaPreco = service.Retrieve("vi_tipodedespesa", tipoDespesaRef.Id, new ColumnSet("vi_preco"));
            
            if (tipoDespesaPreco == null || !tipoDespesaPreco.Contains("vi_preco") || tipoDespesaPreco["vi_preco"] == null)
            {
                throw new InvalidPluginExecutionException("Valor para esse tipo de Despesa não foi encontrado.");
            }
            
            var preco = ((Money)tipoDespesaPreco["vi_preco"]).Value;
            return new Money(preco);
        }

        public bool TemSolicitacaoEnviadaPendente(Guid colaboradorId, Guid solicitacaoAtualId, IOrganizationService service)
        {
            var query = new QueryExpression("vi_solicitacaodereembolso")
            {
                ColumnSet = new ColumnSet("vi_solicitacaodereembolsoid"),
                Criteria = new FilterExpression(LogicalOperator.And)
                {
                    Conditions =
                    {
                        new ConditionExpression("vi_colaborador", ConditionOperator.Equal, colaboradorId),
                        new ConditionExpression("vi_status", ConditionOperator.Equal, 100000001),
                        new ConditionExpression("statecode", ConditionOperator.Equal, 0)
                    }
                }
            };
            
            if (solicitacaoAtualId != Guid.Empty)
            {
                query.Criteria.Conditions.Add(
                    new ConditionExpression("vi_solicitacaodereembolsoid", ConditionOperator.NotEqual, solicitacaoAtualId)
                );
            }

            var results = service.RetrieveMultiple(query);
            
            return results.Entities.Count > 0;
        }

        public bool TemAprovacaoProcessada(Guid solicitacaoId, IOrganizationService service)
        {
            var query = new QueryExpression("vi_aprovacaodereembolso")
            {
                ColumnSet = new ColumnSet("vi_resultado"),
                Criteria = new FilterExpression(LogicalOperator.And)
                {
                    Conditions =
                    {
                        new ConditionExpression("vi_solicitacaodereembolso", ConditionOperator.Equal, solicitacaoId),
                        new ConditionExpression("vi_resultado", ConditionOperator.In, STATUS_APROVADO, STATUS_REJEITADO)
                    }
                }
            };

            var results = service.RetrieveMultiple(query);
            return results.Entities.Count > 0;
        }
    }
}
