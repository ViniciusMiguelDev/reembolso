using System;
using Microsoft.Xrm.Sdk;
using NUnit.Framework;
using Plugins.Solicitacao.Reembolso.Repositories.Implementations;

namespace Plugins.Solicitacao.Reembolso.Plugins.Tests
{
    [TestFixture]
    public class ReembolsoRepositoryTests
    {
        private ReembolsoRepository _repo;
        private ICrmTestContext _ctx;
        private IOrganizationService _service;

        // Helper centraliza criação do contexto e carga inicial de entidades
        private static ICrmTestContext CriarContexto(params Entity[] seeds)
        {
            var c = new CrmTestContext();
            c.Seed(seeds);
            return c;
        }

        [SetUp]
        public void Setup()
        {
            _repo = new ReembolsoRepository();
            _ctx = CriarContexto();
            _service = _ctx.Service;
        }

        [Test]
        public void GetPrecoTipoDespesa_Deve_Retornar_Preco()
        {
            // Arrange: cria entidade de tipo de despesa com atributo de preço
            var tipoId = Guid.NewGuid();
            var tipo = new Entity("vi_tipodedespesa", tipoId)
            {
                ["vi_preco"] = new Money(25m)
            };
            // Usa mesmo contexto para não perder referência do service
            _ctx.Seed(tipo);
            // Act
            var preco = _repo.GetPrecoTipoDespesa(new EntityReference("vi_tipodedespesa", tipoId), _service);
            // Assert
            Assert.AreEqual(25m, preco.Value);
        }

        [Test]
        public void GetPrecoTipoDespesa_Deve_Lancar_Sem_Preco()
        {
            // Arrange: tipo de despesa sem atributo vi_preco
            var tipoId = Guid.NewGuid();
            var tipo = new Entity("vi_tipodedespesa", tipoId);
            _ctx.Seed(tipo);
            // Act & Assert: espera exceção por ausência de preço
            Assert.Throws<InvalidPluginExecutionException>(() => _repo.GetPrecoTipoDespesa(new EntityReference("vi_tipodedespesa", tipoId), _service));
        }

        [Test]
        public void TemSolicitacaoEnviadaPendente_Deve_Retornar_True_Se_Existe()
        {
            // Arrange: cria solicitação com status enviado (100000001) e ativa (statecode 0)
            var colaboradorId = Guid.NewGuid();
            var sol = new Entity("vi_solicitacaodereembolso", Guid.NewGuid())
            {
                ["vi_colaborador"] = new EntityReference("systemuser", colaboradorId),
                ["vi_status"] = 100000001,
                ["statecode"] = 0
            };
            _ctx.Seed(sol);
            // Act
            var resultado = _repo.TemSolicitacaoEnviadaPendente(colaboradorId, Guid.Empty, _service);
            // Assert
            Assert.IsTrue(resultado);
        }

        [Test]
        public void TemSolicitacaoEnviadaPendente_Deve_Retornar_False_Se_Vazio()
        {
            // Arrange: nenhum registro carregado
            var resultado = _repo.TemSolicitacaoEnviadaPendente(Guid.NewGuid(), Guid.Empty, _service);
            // Assert
            Assert.IsFalse(resultado);
        }

        [Test]
        public void TemAprovacaoProcessada_Deve_Retornar_True_Se_Existe_Aprovacao()
        {
            // Arrange: cria aprovação com resultado (aprovado = 100000002 / rejeitado = 100000003)
            var solicitacaoId = Guid.NewGuid();
            var aprovacao = new Entity("vi_aprovacaodereembolso", Guid.NewGuid())
            {
                ["vi_solicitacaodereembolso"] = new EntityReference("vi_solicitacaodereembolso", solicitacaoId),
                ["vi_resultado"] = 100000002
            };
            _ctx.Seed(aprovacao);
            // Act
            var resultado = _repo.TemAprovacaoProcessada(solicitacaoId, _service);
            // Assert
            Assert.IsTrue(resultado);
        }

        [Test]
        public void TemAprovacaoProcessada_Deve_Retornar_False_Se_Inexistente()
        {
            // Arrange/Act: consulta sem dados
            var resultado = _repo.TemAprovacaoProcessada(Guid.NewGuid(), _service);
            // Assert
            Assert.IsFalse(resultado);
        }
    }
}
