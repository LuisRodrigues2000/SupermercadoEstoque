using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SupermercadoEstoque.Web.Authorization;
using SupermercadoEstoque.Web.Filters;
using Xunit;

namespace SupermercadoEstoque.Tests.Authorization
{
    /// <summary>
    /// Testes unitários do filtro MVC, sem iniciar a aplicação ou acessar SQL Server.
    /// </summary>
    public sealed class AutorizaPermissaoAttributeTests
    {
        /// <summary>
        /// Um visitante deve receber o desafio de autenticação sem consultar grants.
        /// </summary>
        [Fact]
        public async Task UsuarioAnonimo_DeveReceberChallengeSemConsultarServico()
        {
            var contexto = CriarContexto(new ClaimsPrincipal(new ClaimsIdentity()));
            await new AutorizaPermissaoAttribute("Produtos.Criar")
                .OnAuthorizationAsync(contexto);

            Assert.IsType<ChallengeResult>(contexto.Result);
        }

        /// <summary>
        /// Verifica que uma permissão concedida permite continuar a execução da action.
        /// </summary>
        [Fact]
        public async Task PermissaoConcedida_DevePermitirContinuar()
        {
            var servico = new ServicoPermissoesFake("Produtos.Criar");
            using var provider = CriarProvider(servico);
            var contexto = CriarContexto(CriarUsuario(), provider);

            await new AutorizaPermissaoAttribute("Produtos.Criar")
                .OnAuthorizationAsync(contexto);

            Assert.Null(contexto.Result);
            Assert.Equal(1, servico.Consultas);
            Assert.Same(contexto.HttpContext.User, servico.UltimoUsuario);
            Assert.Equal(new[] { "Produtos.Criar" }, servico.UltimosCodigos);
        }

        /// <summary>
        /// A identidade Administrador não pode substituir uma concessão efetiva.
        /// </summary>
        [Fact]
        public async Task AdministradorSemGrant_DeveReceberForbid()
        {
            var servico = new ServicoPermissoesFake("Produtos.Visualizar");
            using var provider = CriarProvider(servico);
            var contexto = CriarContexto(CriarUsuario("Administrador"), provider);

            await new AutorizaPermissaoAttribute("Produtos.Criar")
                .OnAuthorizationAsync(contexto);

            Assert.IsType<ForbidResult>(contexto.Result);
        }

        /// <summary>
        /// Uma lista de códigos em um único atributo representa alternativas.
        /// </summary>
        [Fact]
        public async Task MultiplosCodigosNoMesmoAtributo_UmGrantDeveSerSuficiente()
        {
            var servico = new ServicoPermissoesFake("Estoque.Saida");
            using var provider = CriarProvider(servico);
            var contexto = CriarContexto(CriarUsuario(), provider);

            await new AutorizaPermissaoAttribute("Estoque.Entrada", "Estoque.Saida")
                .OnAuthorizationAsync(contexto);

            Assert.Null(contexto.Result);
        }

        /// <summary>
        /// Um conjunto de alternativas sem correspondência deve negar acesso.
        /// </summary>
        [Fact]
        public async Task NenhumCodigoAlternativoConcedido_DeveReceberForbid()
        {
            using var provider = CriarProvider(new ServicoPermissoesFake("Estoque.Ajustar"));
            var contexto = CriarContexto(CriarUsuario(), provider);

            await new AutorizaPermissaoAttribute("Estoque.Entrada", "Estoque.Saida")
                .OnAuthorizationAsync(contexto);

            Assert.IsType<ForbidResult>(contexto.Result);
        }

        /// <summary>
        /// Simula a chamada de dois filtros independentes: o segundo pode negar
        /// acesso mesmo quando o primeiro permitiu. Não é um teste do pipeline MVC.
        /// </summary>
        [Fact]
        public async Task AtributosSeparados_SegundoGrantAusenteDeveNegar()
        {
            var servico = new ServicoPermissoesFake("Estoque.Entrada");
            using var provider = CriarProvider(servico);
            var contexto = CriarContexto(CriarUsuario(), provider);

            await new AutorizaPermissaoAttribute("Estoque.Entrada")
                .OnAuthorizationAsync(contexto);
            Assert.Null(contexto.Result);

            await new AutorizaPermissaoAttribute("Estoque.Saida")
                .OnAuthorizationAsync(contexto);
            Assert.IsType<ForbidResult>(contexto.Result);
            Assert.Equal(2, servico.Consultas);
        }

        /// <summary>
        /// A ausência de códigos válidos deve falhar de forma fechada.
        /// </summary>
        [Fact]
        public async Task AtributoSemCodigosValidos_DeveNegarSemConsultarServico()
        {
            var contexto = CriarContexto(CriarUsuario());
            await new AutorizaPermissaoAttribute("", " ")
                .OnAuthorizationAsync(contexto);

            Assert.IsType<ForbidResult>(contexto.Result);
        }

        /// <summary>
        /// O cancelamento da requisição deve ser repassado ao serviço.
        /// </summary>
        [Fact]
        public async Task TokenDaRequisicao_DeveSerEncaminhadoAoServico()
        {
            using var cancelamento = new CancellationTokenSource();
            var servico = new ServicoPermissoesFake("Produtos.Criar");
            using var provider = CriarProvider(servico);
            var contexto = CriarContexto(CriarUsuario(), provider);
            contexto.HttpContext.RequestAborted = cancelamento.Token;

            await new AutorizaPermissaoAttribute("Produtos.Criar")
                .OnAuthorizationAsync(contexto);

            Assert.Equal(cancelamento.Token, servico.UltimoToken);
        }

        /// <summary>
        /// Uma falha no serviço deve interromper o fluxo, e não liberar a action.
        /// </summary>
        [Fact]
        public async Task FalhaNoServico_NaoDeveSerConvertidaEmAcessoPermitido()
        {
            var servico = new ServicoPermissoesFake { Erro = new InvalidOperationException("Falha simulada") };
            using var provider = CriarProvider(servico);
            var contexto = CriarContexto(CriarUsuario(), provider);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new AutorizaPermissaoAttribute("Produtos.Criar").OnAuthorizationAsync(contexto));
        }

        /// <summary>
        /// Um código legado ou com capitalização diferente não substitui o código solicitado.
        /// O dublê usa a mesma comparação ordinal do contrato do serviço.
        /// </summary>
        [Theory]
        [InlineData("PRODUTOS_CRIAR")]
        [InlineData("produtos.criar")]
        public async Task CodigoDiferente_DoSolicitadoDeveReceberForbid(string codigoConcedido)
        {
            using var provider = CriarProvider(new ServicoPermissoesFake(codigoConcedido));
            var contexto = CriarContexto(CriarUsuario(), provider);

            await new AutorizaPermissaoAttribute("Produtos.Criar")
                .OnAuthorizationAsync(contexto);

            Assert.IsType<ForbidResult>(contexto.Result);
        }

        private static ClaimsPrincipal CriarUsuario(string perfil = "Teste") =>
            new(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "42"),
                new Claim(ClaimTypes.Role, perfil),
                new Claim("PerfilId", "1")
            }, "Teste"));

        private static AuthorizationFilterContext CriarContexto(
            ClaimsPrincipal usuario, IServiceProvider? provider = null)
        {
            var http = new DefaultHttpContext { User = usuario };
            if (provider is not null)
                http.RequestServices = provider;

            var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
            return new AuthorizationFilterContext(action, new List<IFilterMetadata>());
        }

        private static ServiceProvider CriarProvider(IServicoPermissoes servico) =>
            new ServiceCollection().AddSingleton<IServicoPermissoes>(servico).BuildServiceProvider();

        /// <summary>
        /// Dublê de testes que fornece grants controlados e registra chamadas do filtro.
        /// </summary>
        private sealed class ServicoPermissoesFake : IServicoPermissoes
        {
            private readonly HashSet<string> _codigos;
            public int Consultas { get; private set; }
            public ClaimsPrincipal? UltimoUsuario { get; private set; }
            public string[] UltimosCodigos { get; private set; } = Array.Empty<string>();
            public CancellationToken UltimoToken { get; private set; }
            public Exception? Erro { get; init; }

            public ServicoPermissoesFake(params string[] codigos) =>
                _codigos = new HashSet<string>(codigos, StringComparer.Ordinal);

            public Task<HashSet<string>> ObterPermissoesAsync(
                ClaimsPrincipal usuario, CancellationToken cancellationToken = default) =>
                Task.FromResult(new HashSet<string>(_codigos, StringComparer.Ordinal));

            public Task<bool> TemPermissaoAsync(ClaimsPrincipal usuario, string codigo,
                CancellationToken cancellationToken = default) =>
                Task.FromResult(_codigos.Contains(codigo));

            public Task<bool> TemAlgumaPermissaoAsync(ClaimsPrincipal usuario,
                IEnumerable<string> codigos, CancellationToken cancellationToken = default)
            {
                Consultas++;
                UltimoUsuario = usuario;
                UltimosCodigos = codigos.ToArray();
                UltimoToken = cancellationToken;
                return Erro is null
                    ? Task.FromResult(UltimosCodigos.Any(_codigos.Contains))
                    : Task.FromException<bool>(Erro);
            }
        }
    }
}
