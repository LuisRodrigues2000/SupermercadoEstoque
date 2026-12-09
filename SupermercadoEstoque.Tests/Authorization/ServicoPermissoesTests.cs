using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Web.Authorization;
using Xunit;

namespace SupermercadoEstoque.Tests.Authorization
{
    /// <summary>
    /// Valida as negativas antecipadas do serviço real sem um provedor de banco.
    /// </summary>
    /// <remarks>
    /// Não testa a tradução SQL ou os vínculos persistidos; esses cenários exigem
    /// testes de integração com SQL Server isolado, previstos no NUC-13.
    /// </remarks>
    public sealed class ServicoPermissoesTests
    {
        /// <summary>
        /// Uma identidade não autenticada não pode consultar ou receber permissões.
        /// </summary>
        [Fact]
        public async Task UsuarioAnonimo_DeveReceberConjuntoVazio()
        {
            using var db = CriarContextoSemBanco();
            var servico = new ServicoPermissoes(db);
            var usuario = new ClaimsPrincipal(new ClaimsIdentity());

            Assert.Empty(await servico.ObterPermissoesAsync(usuario));
        }

        /// <summary>
        /// Um perfil no cookie não é suficiente se o ID do usuário for inválido.
        /// </summary>
        /// <param name="id">Identificador ausente, inválido ou não positivo.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("-1")]
        public async Task UsuarioSemIdValido_DeveReceberConjuntoVazio(string? id)
        {
            using var db = CriarContextoSemBanco();
            var servico = new ServicoPermissoes(db);
            var usuario = CriarUsuario(id);

            Assert.Empty(await servico.ObterPermissoesAsync(usuario));
            Assert.False(await servico.TemPermissaoAsync(usuario, "Produtos.Criar"));
            Assert.False(await servico.TemAlgumaPermissaoAsync(usuario, new[] { "Produtos.Criar" }));
        }

        /// <summary>
        /// Uma operação sem códigos válidos deve ser negada sem consultar SQL.
        /// </summary>
        [Fact]
        public async Task CodigosVazios_DeveNegarSemAcessarBanco()
        {
            using var db = CriarContextoSemBanco();
            var servico = new ServicoPermissoes(db);
            var usuario = CriarUsuario("42");

            Assert.False(await servico.TemPermissaoAsync(usuario, " "));
            Assert.False(await servico.TemAlgumaPermissaoAsync(usuario, Array.Empty<string>()));
            Assert.False(await servico.TemAlgumaPermissaoAsync(usuario, new[] { "", " " }));
        }

        private static SupermercadoEstoqueDbContext CriarContextoSemBanco() =>
            new(new DbContextOptionsBuilder<SupermercadoEstoqueDbContext>().Options);

        private static ClaimsPrincipal CriarUsuario(string? id)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Role, "Administrador"),
                new("PerfilId", "1")
            };
            if (id is not null)
                claims.Add(new Claim(ClaimTypes.NameIdentifier, id));

            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Teste"));
        }
    }
}
