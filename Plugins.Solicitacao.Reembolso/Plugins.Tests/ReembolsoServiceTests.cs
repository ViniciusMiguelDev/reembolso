using System;
using Microsoft.Xrm.Sdk;
using NUnit.Framework;
using Plugins.Solicitacao.Reembolso.Repositories.Interfaces;

namespace Plugins.Solicitacao.Reembolso.Plugins.Tests
{
    internal class ReembolsoRepositoryFake : IReembolsoRepository
    {
        public Money PrecoRetorno { get; set; } = new Money(10m);
        public bool ExistePendente { get; set; }
        public bool AprovacaoProcessada { get; set; }

        public Money GetPrecoTipoDespesa(EntityReference tipoDespesaRef, IOrganizationService service) => PrecoRetorno;
        public bool TemSolicitacaoEnviadaPendente(Guid colaboradorId, Guid solicitacaoAtualId, IOrganizationService service) => ExistePendente;
        public bool TemAprovacaoProcessada(Guid solicitacaoId, IOrganizationService service) => AprovacaoProcessada;
    }

    [TestFixture]
    public class ReembolsoServiceTests
    {
        private ReembolsoService _service;
        private ReembolsoRepositoryFake _repoFake;
        private ICrmTestContext _ctx;
        private IOrganizationService _orgService;

        private static ICrmTestContext CriarContexto(params Entity[] seeds)
        {
            var c = new CrmTestContext();
            c.Seed(seeds);
            return c;
        }

        [SetUp]
        public void Setup()
        {
            _repoFake = new ReembolsoRepositoryFake();
            _service = new ReembolsoService(_repoFake);
            _ctx = CriarContexto();
            _orgService = _ctx.Service;
        }

        [Test]
        public void ValidarSolicitacao_Deve_Lancar_Excecao_Sem_Colaborador()
        {
            // Arrange: entidade sem colaborador obrigatório
            var entidade = new Entity("vi_solicitacaodereembolso");
            // Act & Assert: espera exceção de validação
            Assert.Throws<InvalidPluginExecutionException>(() => _service.ValidarSolicitaçãoReembolso(entidade, _orgService));
        }

        [Test]
        public void ValidarSolicitacao_Deve_Lancar_Se_Existe_Pendente()
        {
            // Arrange: entidade com colaborador e simulação de pendência ativa
            var entidade = new Entity("vi_solicitacaodereembolso")
            {
                ["vi_colaborador"] = new EntityReference("systemuser", Guid.NewGuid())
            };
            _repoFake.ExistePendente = true;
            // Act & Assert
            Assert.Throws<InvalidPluginExecutionException>(() => _service.ValidarSolicitaçãoReembolso(entidade, _orgService));
        }

        [Test]
        public void ValidarSolicitacao_Deve_Passar_Se_Nao_Ha_Pendente()
        {
            // Arrange: entidade válida sem pendências simuladas
            var entidade = new Entity("vi_solicitacaodereembolso")
            {
                ["vi_colaborador"] = new EntityReference("systemuser", Guid.NewGuid())
            };
            _repoFake.ExistePendente = false;
            // Act & Assert
            Assert.DoesNotThrow(() => _service.ValidarSolicitaçãoReembolso(entidade, _orgService));
        }

        [Test]
        public void AtualizarReembolso_Deve_Definir_Valor_E_Status()
        {
            // Arrange: entidade recém criada com tipo de despesa
            var tipo = new EntityReference("vi_tipodedespesa", Guid.NewGuid());
            var entidade = new Entity("vi_solicitacaodereembolso")
            {
                Id = Guid.NewGuid(),
                ["vi_tipodedespesa"] = tipo
            };
            // Act
            _service.AtualizarReembolso(entidade, tipo, _orgService);
            // Assert
            Assert.AreEqual(_repoFake.PrecoRetorno, entidade["vi_valor"]);
            Assert.AreEqual(100000001, ((OptionSetValue)entidade["vi_status"]).Value);
        }

        [Test]
        public void ProcessarReembolso_Create_Com_TipoDespesa_Deve_Validar_E_Atualizar()
        {
            // Arrange: entidade com todos os campos necessários
            var tipo = new EntityReference("vi_tipodedespesa", Guid.NewGuid());
            var colaborador = new EntityReference("systemuser", Guid.NewGuid());
            var entidade = new Entity("vi_solicitacaodereembolso")
            {
                Id = Guid.NewGuid(),
                ["vi_tipodedespesa"] = tipo,
                ["vi_colaborador"] = colaborador
            };
            var contexto = _ctx.CreatePluginContext("Create", entidade, entidade.Id);
            // Act
            Assert.DoesNotThrow(() => _service.ProcessarReembolso(contexto, _orgService));
            // Assert
            Assert.AreEqual(_repoFake.PrecoRetorno, entidade.GetAttributeValue<Money>("vi_valor"));
        }

        [Test]
        public void ProcessarReembolso_Update_Com_Aprovacao_Processada_Deve_Lancar()
        {
            // Arrange: update de entidade com aprovação já processada
            var tipo = new EntityReference("vi_tipodedespesa", Guid.NewGuid());
            var entidade = new Entity("vi_solicitacaodereembolso")
            {
                Id = Guid.NewGuid(),
                ["vi_tipodedespesa"] = tipo,
                ["vi_valor"] = new Money(0m)
            };
            var contexto = _ctx.CreatePluginContext("Update", entidade, entidade.Id);
            _repoFake.AprovacaoProcessada = true;
            // Act & Assert
            Assert.Throws<InvalidPluginExecutionException>(() => _service.ProcessarReembolso(contexto, _orgService));
        }

        [Test]
        public void ProcessarReembolso_Update_Sem_Aprovacao_Muda_Valor()
        {
            // Arrange: update permitido (sem aprovação processada) altera valor baseado no tipo
            var tipo = new EntityReference("vi_tipodedespesa", Guid.NewGuid());
            var entidade = new Entity("vi_solicitacaodereembolso")
            {
                Id = Guid.NewGuid(),
                ["vi_tipodedespesa"] = tipo,
                ["vi_valor"] = new Money(0m)
            };
            // Seed necessário para que o FakeXrmEasy reconheça a entidade no Update
            _ctx.Seed(entidade);
            var contexto = _ctx.CreatePluginContext("Update", entidade, entidade.Id);
            _repoFake.AprovacaoProcessada = false;
            // Act & Assert
            Assert.DoesNotThrow(() => _service.ProcessarReembolso(contexto, _orgService));
        }
    }
}
