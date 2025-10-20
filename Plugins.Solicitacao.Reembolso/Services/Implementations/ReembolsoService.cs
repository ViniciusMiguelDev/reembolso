using Microsoft.Xrm.Sdk;
using Plugins.Solicitacao.Reembolso.Repositories.Interfaces;
using Plugins.Solicitacao.Reembolso.Services.Interfaces;
using System;

namespace Plugins.Solicitacao.Reembolso
{

    public class ReembolsoService : IReembolsoService
    {
        private readonly IReembolsoRepository _repository;

        public ReembolsoService(IReembolsoRepository repository)
        {
            _repository = repository;
        }

        public void ProcessarReembolso (IPluginExecutionContext context, IOrganizationService service)
        {
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
            {
                var reembolsoEntity = (Entity)context.InputParameters["Target"];
                var isCriacao = context.MessageName.Equals("Create", StringComparison.OrdinalIgnoreCase);
                var isUpdate = context.MessageName.Equals("Update", StringComparison.OrdinalIgnoreCase);

                var tipoDespesaRef = (EntityReference)reembolsoEntity["vi_tipodedespesa"];
                var preco = _repository.GetPrecoTipoDespesa(tipoDespesaRef, service);

                if (isCriacao && reembolsoEntity.Attributes.Contains("vi_tipodedespesa"))
                {
                    ValidarSolicitaçãoReembolso(reembolsoEntity, service);
                    AtualizarReembolso(reembolsoEntity, tipoDespesaRef, service);
                } else if (isUpdate)
                {
                    var reembolsoId = context.PrimaryEntityId;

                    var temAprovacaoProcessada = _repository.TemAprovacaoProcessada(reembolsoId, service);

                    if (temAprovacaoProcessada)
                    {
                        throw new InvalidPluginExecutionException(
                            "Não é possível editar esta solicitação de reembolso. " +
                            "Já existe uma aprovação processada (Aprovada ou Rejeitada) para esta solicitação."
                        );
                    }

                    if (reembolsoEntity.Attributes.Contains("vi_tipodedespesa"))
                    {
                        AtualizarValorReembolso(reembolsoEntity, preco, service);
                    }
                }
            }
        }

        public void ValidarSolicitaçãoReembolso(Entity reembolsoEntity, IOrganizationService service)
        {
            if (!reembolsoEntity.Contains("vi_colaborador") || reembolsoEntity["vi_colaborador"] == null)
            {
                throw new InvalidPluginExecutionException("O campo Colaborador é obrigatório.");
            }

            var colaboradorRef = (EntityReference)reembolsoEntity["vi_colaborador"];
            var colaboradorId = colaboradorRef.Id;

            var solicitacaoAtualId = reembolsoEntity.Id != Guid.Empty ? reembolsoEntity.Id : Guid.Empty;

            var temPendente = _repository.TemSolicitacaoEnviadaPendente(colaboradorId, solicitacaoAtualId, service);

            if (temPendente)
            {
                throw new InvalidPluginExecutionException(
                    "Este colaborador já possui uma solicitação de reembolso com status 'Enviada' pendente. " +
                    "Por favor, aguarde a aprovação ou cancelamento da solicitação anterior antes de criar uma nova."
                );
            }
        }

        public void AtualizarReembolso(Entity reembolsoEntity, EntityReference tipoDespesaRef, IOrganizationService service)
        {
            if (reembolsoEntity == null || reembolsoEntity.LogicalName != "vi_solicitacaodereembolso")
                throw new InvalidPluginExecutionException("Entidade de reembolso inválida.");

            var preco = _repository.GetPrecoTipoDespesa(tipoDespesaRef, service);

            reembolsoEntity["vi_valor"] = preco;
            reembolsoEntity["vi_status"] = new OptionSetValue(100000001);

        }

        private void AtualizarValorReembolso(Entity reembolsoEntity, Money preco, IOrganizationService service)
        {
            if (reembolsoEntity == null || reembolsoEntity.LogicalName != "vi_solicitacaodereembolso")
                throw new InvalidPluginExecutionException("Entidade de reembolso inválida.");

            var currentValor = reembolsoEntity.GetAttributeValue<Money>("vi_valor");
            var current = currentValor?.Value ?? 0m;
            var novo = preco?.Value ?? 0m;
            if (current != novo)
            {
                // Atualiza a própria solicitação de reembolso
                var reembolsoUpdate = new Entity("vi_solicitacaodereembolso", reembolsoEntity.Id)
                {
                    ["vi_valor"] = new Money(novo)
                };
                service.Update(reembolsoUpdate);
                // Reflete também no objeto em memória (útil para asserts em testes)
                reembolsoEntity["vi_valor"] = new Money(novo);
            }
        }
    }
}