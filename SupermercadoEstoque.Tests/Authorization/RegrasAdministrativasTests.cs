using System.Reflection;
using SupermercadoEstoque.Infrastructure.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupermercadoEstoque.Web.Authorization;
using SupermercadoEstoque.Web.Controllers;
using SupermercadoEstoque.Web.Filters;
using R = SupermercadoEstoque.Web.Authorization.RegrasAdministrativas;
using Xunit;

namespace SupermercadoEstoque.Tests.Authorization;

/// <summary>Valida regras puras de delegação, proteção do perfil e cobertura de filtros.</summary>
public sealed class RegrasAdministrativasTests
{
    private static PerfilAdministrativo Perfil(int id, string nome, bool sistema, bool ativo, params string[] codigos) =>
        new(id, nome, ativo, sistema, codigos.ToHashSet(StringComparer.Ordinal));
    private static PerfilAdministrativo Admin(params string[] adicionais) => Perfil(1, "Administrador", true, true,
        new[] { R.UsuariosVisualizar, R.UsuariosCriar, R.UsuariosEditar, R.UsuariosDesativar, R.AlterarPermissoes,
            R.PerfisVisualizar, R.PerfisCriar, R.PerfisEditar, R.PerfisExcluir,
            R.UsuariosArquivar, R.UsuariosDesarquivar, R.UsuariosExcluir }.Concat(adicionais).ToArray());
    private static AtorAdministrativo Delegado() => new(50, Perfil(10, "Supervisor teste", false, true,
        R.UsuariosVisualizar, R.UsuariosEditar, R.AlterarPermissoes, R.PerfisVisualizar, R.PerfisEditar, "Produtos.Visualizar"));

    /// <summary>O nome Administrador não basta para reconhecer um perfil de recuperação.</summary>
    [Fact] public void NomeReservadoNaoConcedePrivilegio() =>
        Assert.False(R.AdministradorLegitimo(Admin() with { Id = 99, EhSistema = false }));
    /// <summary>Reconhece o perfil original somente com todos os grants mínimos.</summary>
    [Fact] public void AdministradorComGrantsCompletosEhReconhecido() => Assert.True(R.AdministradorLegitimo(Admin()));
    /// <summary>Perfil sem concessão necessária não é administrador de recuperação íntegro.</summary>
    [Fact] public void AdministradorSemGrantNaoEhReconhecido() => Assert.False(R.AdministradorLegitimo(
        Admin() with { Codigos = new HashSet<string> { R.UsuariosVisualizar } }));
    /// <summary>Perfil inativo não satisfaz a invariante.</summary>
    [Fact] public void AdministradorInativoNaoEhReconhecido() => Assert.False(R.AdministradorLegitimo(Admin() with { Ativo = false }));
    /// <summary>O próprio administrador não edita seu perfil de recuperação.</summary>
    [Fact] public void PerfilDeRecuperacaoNaoPodeSerEditado() => Assert.False(R.PodeEditarPerfil(new(1, Admin()), Admin()));
    /// <summary>Um delegado não consegue editar o próprio perfil.</summary>
    [Fact] public void DelegadoNaoEditaProprioPerfil() => Assert.False(R.PodeEditarPerfil(Delegado(), Delegado().Perfil));
    /// <summary>Um delegado pode administrar um perfil personalizado de menor privilégio.</summary>
    [Fact] public void DelegadoGerenciaPerfilOperacionalInferior() => Assert.True(R.PodeGerenciar(Delegado(),
        Perfil(11, "Consulta teste", false, true, "Produtos.Visualizar")));
    /// <summary>Não permite conceder um código que o operador não possui.</summary>
    [Fact] public void DelegadoNaoConcedeGrantAusente() => Assert.False(R.PodeConceder(Delegado(), new[] { "Relatorios.Financeiro" }));
    /// <summary>Permissões administrativas não são propagadas por um delegado.</summary>
    [Fact] public void DelegadoNaoConcedeAdministracaoMesmoQuandoPossuiGrant() => Assert.False(R.PodeConceder(Delegado(), new[] { R.PerfisEditar }));
    /// <summary>Consultas administrativas simples podem ser delegadas quando o operador as possui.</summary>
    [Theory]
    [InlineData(R.UsuariosVisualizar)]
    [InlineData(R.PerfisVisualizar)]
    public void DelegadoPodeConcederConsultaEGerenciarPerfilComConsulta(string codigo)
    {
        var ator = Delegado();
        var alvo = Perfil(11, "Auxiliar cadastrado pelo proprietário", false, true, codigo);
        Assert.False(R.ConcessaoPrivilegiada(codigo));
        Assert.True(R.PodeConceder(ator, alvo.Codigos));
        Assert.True(R.PodeGerenciar(ator, alvo));
        Assert.True(R.PodeAtribuir(ator, alvo));
        Assert.True(R.PodeEditarPerfil(ator, alvo));
    }

    /// <summary>Uma consulta não possuída pelo ator continua fora do limite de delegação.</summary>
    [Fact]
    public void DelegadoNaoConcedeConsultaAusente()
    {
        var ator = Delegado();
        ator = ator with { Perfil = ator.Perfil with { Codigos = new HashSet<string> { R.UsuariosVisualizar } } };
        var alvo = Perfil(11, "Consulta superior", false, true, R.PerfisVisualizar);
        Assert.False(R.PodeConceder(ator, alvo.Codigos));
        Assert.False(R.PodeGerenciar(ator, alvo));
    }

    /// <summary>Configurações, auditoria e mutações administrativas não são repassáveis.</summary>
    [Theory]
    [InlineData(R.UsuariosCriar)]
    [InlineData(R.UsuariosEditar)]
    [InlineData(R.UsuariosDesativar)]
    [InlineData(R.UsuariosArquivar)]
    [InlineData(R.UsuariosDesarquivar)]
    [InlineData(R.UsuariosExcluir)]
    [InlineData(R.AlterarPermissoes)]
    [InlineData(R.PerfisCriar)]
    [InlineData(R.PerfisEditar)]
    [InlineData(R.PerfisExcluir)]
    [InlineData(CodigosPermissao.Configuracoes.Acessar)]
    [InlineData(CodigosPermissao.Configuracoes.Backup)]
    [InlineData(CodigosPermissao.Configuracoes.Logs)]
    public void DelegadoNaoGerenciaNemConcedePoderSensivelMesmoQuandoPossui(string codigo)
    {
        var ator = new AtorAdministrativo(50, Perfil(2, "Gerente", true, true, codigo));
        var alvo = Perfil(11, "Perfil sensível", false, true, codigo);
        Assert.True(R.ConcessaoPrivilegiada(codigo));
        Assert.False(R.PodeConceder(ator, alvo.Codigos));
        Assert.False(R.PodeGerenciar(ator, alvo));
        Assert.False(R.PodeAtribuir(ator, alvo));
    }

    /// <summary>Um código legado não é equivalente a um código pontuado.</summary>
    [Fact] public void CodigoLegadoNaoEquivaleAoCanonico() => Assert.False(R.PodeConceder(Delegado(), new[] { "PRODUTOS_VISUALIZAR" }));
    /// <summary>Perfis operacionais padrão podem ser gerenciados quando subordinados.</summary>
    [Theory]
    [InlineData(3, "Operador")]
    [InlineData(4, "Consulta")]
    public void DelegadoPodeAdministrarPerfilOperacionalPadrao(int id, string nome)
    {
        var perfil = Perfil(id, nome, true, true, CodigosPermissao.Produtos.Visualizar);
        Assert.True(R.PodeGerenciar(Delegado(), perfil));
        Assert.True(R.PodeAtribuir(Delegado(), perfil));
        Assert.True(R.PodeEditarPerfil(Delegado(), perfil));
    }

    /// <summary>Perfis padrão não recebem exceção ao limite de concessões.</summary>
    [Theory]
    [InlineData("Relatorios.Financeiro")]
    [InlineData(R.PerfisEditar)]
    public void OperadorComGrantSuperiorOuAdministrativoNaoEhDelegavel(string codigo)
    {
        var perfil = Perfil(3, "Operador", true, true, codigo);
        Assert.False(R.PodeGerenciar(Delegado(), perfil));
        Assert.False(R.PodeAtribuir(Delegado(), perfil));
        Assert.False(R.PodeEditarPerfil(Delegado(), perfil));
    }

    /// <summary>Gerente, Administrador e outros perfis reservados não são alvos do delegado.</summary>
    [Theory]
    [InlineData(1, "Administrador")]
    [InlineData(2, "Gerente")]
    [InlineData(15, "Sistema futuro")]
    public void DelegadoNaoGerenciaPerfisReservados(int id, string nome) =>
        Assert.False(R.PodeGerenciar(Delegado(), Perfil(id, nome, true, true)));

    /// <summary>O marcador e a identidade do perfil padrão precisam ser coerentes.</summary>
    [Theory]
    [InlineData(3, "Operador", false)]
    [InlineData(3, "Consulta", true)]
    [InlineData(4, "Operador", true)]
    public void PerfilPadraoInconsistenteNaoEhDelegavel(int id, string nome, bool sistema) =>
        Assert.False(R.PodeGerenciar(Delegado(), Perfil(id, nome, sistema, true)));

    /// <summary>Nem um ator de recuperação pode conceder código fora do catálogo.</summary>
    [Fact]
    public void CodigoForaDoCatalogoNaoEhDelegavelMesmoSeConcedido() =>
        Assert.False(R.PodeConceder(new(1, Admin("Grant.Inexistente")), new[] { "Grant.Inexistente" }));

    /// <summary>Um perfil inativo pode ser reativado pelo delegado, mas não atribuído.</summary>
    [Fact]
    public void OperadorInativoPodeSerEditadoMasNaoAtribuido()
    {
        var perfil = Perfil(3, "Operador", true, false, CodigosPermissao.Produtos.Visualizar);
        Assert.True(R.PodeEditarPerfil(Delegado(), perfil));
        Assert.False(R.PodeAtribuir(Delegado(), perfil));
    }

    /// <summary>O gerente não pode editar nem atribuir o próprio perfil.</summary>
    [Fact]
    public void GerenteNaoGerenciaSeuProprioPerfil()
    {
        var gerente = new AtorAdministrativo(50, Perfil(2, "Gerente", true, true, R.PerfisEditar));
        Assert.False(R.PodeEditarPerfil(gerente, gerente.Perfil));
        Assert.False(R.PodeAtribuir(gerente, gerente.Perfil));
    }
    /// <summary>Um perfil personalizado que imita papel reservado permanece protegido.</summary>
    [Fact] public void DelegadoNaoAtribuiPerfilComNomeReservado() => Assert.False(R.PodeAtribuir(Delegado(), Perfil(11, "Gerente", false, true, "Produtos.Visualizar")));
    /// <summary>O destino precisa estar ativo mesmo para administrador.</summary>
    [Fact] public void PerfilInativoNaoPodeSerAtribuido() => Assert.False(R.PodeAtribuir(new(1, Admin()), Perfil(11, "Teste", false, false)));
    /// <summary>Administrador não pode conceder um código que não possui.</summary>
    [Fact] public void AdministradorNaoPossuiBypassDeGrants() => Assert.False(R.PodeConceder(new(1, Admin()), new[] { "Grant.Inexistente" }));
    /// <summary>Administrador pode atribuir o perfil de recuperação íntegro a outra conta.</summary>
    [Fact] public void AdministradorPodeAtribuirPerfilDeRecuperacao() => Assert.True(R.PodeAtribuir(new(1, Admin()), Admin()));
    /// <summary>Conta não pode mudar seu próprio perfil nem ficar inativa.</summary>
    [Theory]
    [InlineData(1, false, false)] [InlineData(2, true, false)] [InlineData(1, true, true)]
    public void MudancaPropriaTemRestricoes(int perfilNovo, bool ativo, bool esperado) =>
        Assert.Equal(esperado, R.MudancaPropriaPermitida(new(1, Admin()), 1, 1, perfilNovo, ativo));
    /// <summary>Reconhece nomes reservados inclusive com caixa e espaços diferentes.</summary>
    [Theory]
    [InlineData(" administrador ")] [InlineData("GERENTE")] [InlineData("Operador")] [InlineData("Consulta")]
    public void NomesDeSistemaSaoReservados(string nome) => Assert.True(R.NomeReservado(nome));
    /// <summary>Garante que todos os POSTs administrativos conhecidos declaram antiforgery e autorização.</summary>
    [Theory]
    [InlineData(typeof(UsuariosController), 7)] [InlineData(typeof(PerfisController), 3)]
    public void PostsAdministrativosTemProtecoes(Type tipo, int quantidade)
    {
        Assert.NotEmpty(tipo.GetCustomAttributes<AutorizaPermissaoAttribute>());
        Assert.Contains(tipo.GetCustomAttributes<TypeFilterAttribute>(), a => a.ImplementationType == typeof(TransacaoAdministrativaFilter));
        var posts = tipo.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.IsDefined(typeof(HttpPostAttribute), true)).ToArray();
        Assert.Equal(quantidade, posts.Length);
        Assert.All(posts, m => { Assert.True(m.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), true));
            Assert.NotEmpty(m.GetCustomAttributes<AutorizaPermissaoAttribute>()); });
    }
}
