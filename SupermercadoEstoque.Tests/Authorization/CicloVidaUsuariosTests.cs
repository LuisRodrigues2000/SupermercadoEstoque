using SupermercadoEstoque.Infrastructure.Authorization;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Authorization;
using R = SupermercadoEstoque.Web.Authorization.RegrasAdministrativas;
using Xunit;

namespace SupermercadoEstoque.Tests.Authorization;

/// <summary>Testes puros de direitos e critérios de exclusão, sem conexão SQL.</summary>
public sealed class CicloVidaUsuariosTests
{
    /// <summary>Perfil operacional mínimo para os cenários de delegação.</summary>
    private static PerfilAdministrativo Operador => new(3, "Operador", true, true,
        new HashSet<string> { CodigosPermissao.Produtos.Visualizar });
    /// <summary>Constrói um delegado com as permissões explícitas do cenário.</summary>
    /// <param name="codigos">Concessões de teste.</param>
    /// <returns>Ator gerencial simulado.</returns>
    private static AtorAdministrativo Gerente(params string[] codigos) => new(50,
        new PerfilAdministrativo(2, "Gerente", true, true, codigos.ToHashSet(StringComparer.Ordinal)));

    /// <summary>Cada direito exige consulta e sua própria autorização; não autoriza as demais ações.</summary>
    [Theory]
    [InlineData(R.UsuariosArquivar)]
    [InlineData(R.UsuariosDesarquivar)]
    [InlineData(R.UsuariosExcluir)]
    public void DireitosSaoIndependentes(string codigo)
    {
        var ator = Gerente(R.UsuariosVisualizar, codigo, CodigosPermissao.Produtos.Visualizar);
        var alvo = new Usuario { Id = 51, PerfilId = 3 };
        Assert.True(CicloVidaUsuarios.PodeOperar(ator, alvo, Operador, codigo));
        Assert.False(CicloVidaUsuarios.PodeOperar(Gerente(codigo, CodigosPermissao.Produtos.Visualizar), alvo, Operador, codigo));
        foreach (var outro in new[] { R.UsuariosArquivar, R.UsuariosDesarquivar, R.UsuariosExcluir }.Where(c => c != codigo))
            Assert.False(CicloVidaUsuarios.PodeOperar(ator, alvo, Operador, outro));
        Assert.False(CicloVidaUsuarios.PodeOperar(ator, alvo, Operador, R.UsuariosVisualizar));
    }

    /// <summary>Nem administrador pode remover a própria conta ou uma conta de recuperação.</summary>
    [Theory]
    [InlineData(R.UsuariosArquivar)]
    [InlineData(R.UsuariosDesarquivar)]
    [InlineData(R.UsuariosExcluir)]
    public void AdministradorEPropriaContaProtegidos(string codigo)
    {
        var perfil = new PerfilAdministrativo(1, "Administrador", true, true,
            CodigosPermissao.ObterCatalogo().Values.ToHashSet(StringComparer.Ordinal));
        var ator = new AtorAdministrativo(50, perfil);
        Assert.False(CicloVidaUsuarios.PodeOperar(ator, new Usuario { Id = 50, PerfilId = 1 }, perfil, codigo));
        Assert.False(CicloVidaUsuarios.PodeOperar(ator, new Usuario { Id = 51, PerfilId = 1 }, perfil, codigo));
        Assert.False(CicloVidaUsuarios.PodeOperar(Gerente(R.UsuariosVisualizar, codigo, CodigosPermissao.Produtos.Visualizar),
            new Usuario { Id = 50, PerfilId = 3 }, Operador, codigo));
    }

    /// <summary>Um login anterior, primeiro acesso concluído ou histórico vinculado veta a exclusão.</summary>
    [Fact]
    public void ElegibilidadeNaoDependeApenasDoStatus()
    {
        var u = new Usuario { Id = 51, PerfilId = 3, PrimeiroAcesso = true, Ativo = true };
        var elegivel = CicloVidaUsuarios.ElegibilidadeBasica(51).Compile();
        Assert.True(elegivel(u));
        u.UltimoAcesso = DateTime.Now; Assert.False(elegivel(u));
        u.UltimoAcesso = null; u.PrimeiroAcesso = false; Assert.False(elegivel(u));
        u.PrimeiroAcesso = true; u.MovimentacoesEstoque.Add(new MovimentacaoEstoque()); Assert.False(elegivel(u));
        u.MovimentacoesEstoque.Clear(); u.PerfilId = 1; Assert.False(elegivel(u));
        u.PerfilId = 3; u.Id = 52; Assert.False(elegivel(u));
    }
}
