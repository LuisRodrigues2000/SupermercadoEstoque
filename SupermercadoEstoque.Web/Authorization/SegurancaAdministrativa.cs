using SupermercadoEstoque.Infrastructure.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;

namespace SupermercadoEstoque.Web.Authorization;

/// <summary>Estado administrativo de um perfil consultado no banco.</summary>
/// <param name="Id">Identificador persistido.</param>
/// <param name="Nome">Nome persistido do perfil.</param>
/// <param name="Ativo">Indica se o perfil pode ser utilizado.</param>
/// <param name="EhSistema">Indica se é um perfil reservado do sistema.</param>
/// <param name="Codigos">Concessões efetivas, com comparação ordinal.</param>
public sealed record PerfilAdministrativo(int Id, string Nome, bool Ativo,
    bool EhSistema, IReadOnlySet<string> Codigos);

/// <summary>Identidade administrativa revalidada, sem confiar no papel do cookie.</summary>
/// <param name="UsuarioId">Identificador do operador.</param>
/// <param name="Perfil">Perfil efetivo e suas concessões.</param>
public sealed record AtorAdministrativo(int UsuarioId, PerfilAdministrativo Perfil)
{
    /// <summary>Verifica uma concessão exata, sem privilégio implícito.</summary>
    /// <param name="codigo">Código cadastrado no catálogo.</param>
    /// <returns>Verdadeiro quando o código está concedido.</returns>
    public bool Tem(string codigo) => Perfil.Codigos.Contains(codigo);
}

/// <summary>Regras puras de delegação e proteção do administrador de recuperação.</summary>
/// <remarks>Os códigos são definidos pelo catálogo canônico compartilhado.</remarks>
public static class RegrasAdministrativas
{
    /// <summary>Identificador estável do perfil Administrador no seed canônico.</summary>
    public const int PerfilAdministradorId = 1;
    /// <summary>Identificador do perfil gerencial padrão, reservado à administração superior.</summary>
    public const int PerfilGerenteId = 2;
    /// <summary>Identificador do perfil operacional padrão no seed.</summary>
    public const int PerfilOperadorId = 3;
    /// <summary>Identificador do perfil de consulta padrão no seed.</summary>
    public const int PerfilConsultaId = 4;
    /// <summary>Consulta de usuários.</summary>
    public const string UsuariosVisualizar = CodigosPermissao.Usuarios.Visualizar;
    /// <summary>Criação de usuários.</summary>
    public const string UsuariosCriar = CodigosPermissao.Usuarios.Criar;
    /// <summary>Edição de usuários.</summary>
    public const string UsuariosEditar = CodigosPermissao.Usuarios.Editar;
    /// <summary>Alteração de status de usuários.</summary>
    public const string UsuariosDesativar = CodigosPermissao.Usuarios.Desativar;
    /// <summary>Arquivamento de usuários.</summary>
    public const string UsuariosArquivar = CodigosPermissao.Usuarios.Arquivar;
    /// <summary>Recuperação de contas arquivadas.</summary>
    public const string UsuariosDesarquivar = CodigosPermissao.Usuarios.Desarquivar;
    /// <summary>Exclusão definitiva condicional.</summary>
    public const string UsuariosExcluir = CodigosPermissao.Usuarios.Excluir;
    /// <summary>Delegação de concessões administrativas.</summary>
    public const string AlterarPermissoes = CodigosPermissao.Usuarios.AlterarPermissoes;
    /// <summary>Consulta de perfis.</summary>
    public const string PerfisVisualizar = CodigosPermissao.Perfis.Visualizar;
    /// <summary>Criação de perfis.</summary>
    public const string PerfisCriar = CodigosPermissao.Perfis.Criar;
    /// <summary>Edição de perfis.</summary>
    public const string PerfisEditar = CodigosPermissao.Perfis.Editar;
    /// <summary>Exclusão de perfis sem vínculos.</summary>
    public const string PerfisExcluir = CodigosPermissao.Perfis.Excluir;

    private static readonly string[] CodigosRecuperacao =
    {
        UsuariosVisualizar, UsuariosCriar, UsuariosEditar, UsuariosDesativar,
        AlterarPermissoes, PerfisVisualizar, PerfisCriar, PerfisEditar, PerfisExcluir,
        UsuariosArquivar, UsuariosDesarquivar, UsuariosExcluir
    };

    /// <summary>Reconhece os nomes reservados para os perfis iniciais do sistema.</summary>
    /// <param name="nome">Nome a verificar, inclusive quando vem do formulário.</param>
    /// <returns>Verdadeiro se o nome coincide com um papel reservado.</returns>
    public static bool NomeReservado(string? nome) => new[]
    {
        Permissoes.Administrador, Permissoes.Gerente, Permissoes.Operador, Permissoes.Consulta
    }.Contains(nome?.Trim(), StringComparer.OrdinalIgnoreCase);

    /// <summary>Reconhece o perfil de recuperação pelo ID, marcador, nome e grants.</summary>
    /// <param name="perfil">Perfil obtido do banco.</param>
    /// <returns>Verdadeiro se o perfil permanece íntegro e ativo.</returns>
    public static bool AdministradorLegitimo(PerfilAdministrativo perfil) =>
        perfil.Id == PerfilAdministradorId && perfil.EhSistema && perfil.Ativo &&
        string.Equals(perfil.Nome, Permissoes.Administrador, StringComparison.Ordinal) &&
        CodigosRecuperacao.All(perfil.Codigos.Contains);

    /// <summary>Identifica concessões administrativas que somente o administrador de recuperação pode repassar.</summary>
    /// <param name="codigo">Código de permissão persistido.</param>
    /// <returns>Verdadeiro para concessões administrativas sensíveis; falso para consultas simples.</returns>
    /// <remarks>Listar usuários e perfis não autoriza criar, editar, redefinir senhas ou conceder direitos.
    /// Configurações, backup e auditoria permanecem protegidos. Novos códigos das famílias administrativas
    /// são protegidos por padrão; a existência no catálogo é validada em <see cref="PodeConceder"/>.</remarks>
    public static bool ConcessaoPrivilegiada(string codigo)
    {
        // Exceções estritas: somente os dois códigos canônicos de consulta administrativa.
        if (codigo is UsuariosVisualizar or PerfisVisualizar) return false;
        return new[] { "Usuarios.", "Perfis.", "Configuracoes." }
            .Any(prefixo => codigo.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Verifica se o operador pode conceder todos os códigos solicitados.</summary>
    /// <param name="ator">Operador revalidado.</param>
    /// <param name="codigos">Concessões propostas ou efetivas do alvo.</param>
    /// <returns>Verdadeiro quando todos os códigos são oficiais, pertencem ao operador
    /// e respeitam a restrição de delegação administrativa.</returns>
    public static bool PodeConceder(AtorAdministrativo ator, IEnumerable<string> codigos)
    {
        if (!ator.Perfil.Ativo) return false;
        var oficiais = CodigosPermissao.ObterCatalogo().Values.ToHashSet(StringComparer.Ordinal);
        var administrador = AdministradorLegitimo(ator.Perfil);
        // Um delegado pode repassar consultas que possui, mas nunca poderes administrativos sensíveis.
        return codigos.All(c => oficiais.Contains(c) && ator.Tem(c) &&
            (administrador || !ConcessaoPrivilegiada(c)));
    }

    /// <summary>Identifica os perfis operacionais padrão que admitem delegação.</summary>
    /// <param name="alvo">Perfil persistido, nunca construído a partir de dados do POST.</param>
    /// <returns>Verdadeiro somente para Operador e Consulta íntegros.</returns>
    /// <remarks>Outros perfis de sistema permanecem reservados. O nome isolado
    /// não é suficiente para reconhecer um perfil padrão.</remarks>
    private static bool PerfilOperacionalPadrao(PerfilAdministrativo alvo) =>
        alvo.EhSistema &&
        ((alvo.Id == PerfilOperadorId && string.Equals(alvo.Nome, Permissoes.Operador, StringComparison.Ordinal)) ||
         (alvo.Id == PerfilConsultaId && string.Equals(alvo.Nome, Permissoes.Consulta, StringComparison.Ordinal)));

    /// <summary>Autoriza o gerenciamento de uma conta conforme o perfil do alvo.</summary>
    /// <param name="ator">Operador revalidado.</param>
    /// <param name="alvo">Perfil atual da conta ou perfil de destino, consultado no banco.</param>
    /// <returns>Verdadeiro se o alvo está dentro dos limites de delegação.</returns>
    /// <remarks>O administrador legítimo continua sujeito ao catálogo e aos próprios grants.
    /// Delegados podem administrar perfis operacionais padrão e personalizados inferiores,
    /// mas nunca o próprio perfil, o perfil de recuperação ou um perfil com concessões sensíveis.
    /// A origem do cadastro (administrador ou delegado) não interfere na autorização.
    /// Esta regra não substitui a autorização específica da action.</remarks>
    public static bool PodeGerenciar(AtorAdministrativo ator, PerfilAdministrativo alvo)
    {
        if (!PodeConceder(ator, alvo.Codigos)) return false;
        if (AdministradorLegitimo(ator.Perfil)) return true;

        if (alvo.Id == PerfilAdministradorId || alvo.Id == ator.Perfil.Id) return false;

        // IDs reservados do seed não podem ser tratados como perfis personalizados.
        if (alvo.EhSistema || alvo.Id is PerfilGerenteId or PerfilOperadorId or PerfilConsultaId)
            return PerfilOperacionalPadrao(alvo);

        return !NomeReservado(alvo.Nome);
    }

    /// <summary>Verifica se um perfil pode receber um novo vínculo de usuário.</summary>
    /// <param name="ator">Operador revalidado.</param>
    /// <param name="destino">Perfil de destino.</param>
    /// <returns>Verdadeiro para perfil ativo e delegável.</returns>
    public static bool PodeAtribuir(AtorAdministrativo ator, PerfilAdministrativo destino) =>
        destino.Ativo && PodeGerenciar(ator, destino) &&
        (destino.Id != PerfilAdministradorId || AdministradorLegitimo(destino));

    /// <summary>Verifica se um perfil pode ser modificado pela administração.</summary>
    /// <param name="ator">Operador revalidado.</param>
    /// <param name="alvo">Perfil atual.</param>
    /// <returns>Falso para o perfil de recuperação e para o próprio perfil.</returns>
    public static bool PodeEditarPerfil(AtorAdministrativo ator, PerfilAdministrativo alvo) =>
        alvo.Id != PerfilAdministradorId && alvo.Id != ator.Perfil.Id && PodeGerenciar(ator, alvo);

    /// <summary>Impede a alteração do próprio perfil ou a própria desativação.</summary>
    /// <param name="ator">Operador revalidado.</param>
    /// <param name="usuarioId">Usuário alvo.</param>
    /// <param name="perfilAtual">Perfil persistido.</param>
    /// <param name="perfilNovo">Perfil solicitado.</param>
    /// <param name="ativoNovo">Estado solicitado.</param>
    /// <returns>Verdadeiro se a mudança não viola a proteção da própria conta.</returns>
    public static bool MudancaPropriaPermitida(AtorAdministrativo ator, int usuarioId,
        int perfilAtual, int perfilNovo, bool ativoNovo) =>
        usuarioId != ator.UsuarioId || (perfilAtual == perfilNovo && ativoNovo);
}

/// <summary>Consulta o estado administrativo e aplica as regras de delegação.</summary>
/// <remarks>Nas mutações, usar somente dentro da transação do filtro administrativo.
/// O serviço central de permissões continua sendo a fonte dos grants do operador.</remarks>
public sealed class SegurancaAdministrativa
{
    private readonly SupermercadoEstoqueDbContext _db;
    private readonly IServicoPermissoes _permissoes;

    /// <summary>Inicializa o serviço com dependências da requisição.</summary>
    /// <param name="db">Contexto canônico do EF Core.</param>
    /// <param name="permissoes">Serviço de autorização da NUC-01.</param>
    public SegurancaAdministrativa(SupermercadoEstoqueDbContext db, IServicoPermissoes permissoes)
    { _db = db; _permissoes = permissoes; }

    /// <summary>Revalida conta, perfil, versões do cookie e primeiro acesso.</summary>
    /// <param name="principal">Identidade autenticada.</param>
    /// <param name="ct">Cancelamento da requisição.</param>
    /// <returns>Operador atual ou nulo se a sessão não é mais válida.</returns>
    public async Task<AtorAdministrativo?> ObterAtorAsync(ClaimsPrincipal principal, CancellationToken ct)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) || id <= 0 ||
            !int.TryParse(principal.FindFirstValue("PerfilId"), out var perfilId) ||
            !Guid.TryParse(principal.FindFirstValue(ValidadorSessao.ClaimVersaoUsuario), out var vu) ||
            !Guid.TryParse(principal.FindFirstValue(ValidadorSessao.ClaimVersaoPerfil), out var vp))
            return null;

        // Reconsulta após adquirir a trava: uma requisição em espera pode ter sido revogada.
        var u = await _db.Usuarios.AsNoTracking().Where(u => u.Id == id)
            .Select(u => new { u.Ativo, u.DataArquivamentoUtc, u.PrimeiroAcesso, u.PerfilId, u.VersaoSessao,
                Nome = u.Perfil.Nome, PerfilAtivo = u.Perfil.Ativo,
                u.Perfil.EhSistema, VersaoPerfil = u.Perfil.VersaoSessao })
            .SingleOrDefaultAsync(ct);
        if (u is null || !u.Ativo || u.DataArquivamentoUtc != null || !u.PerfilAtivo || u.PrimeiroAcesso ||
            u.PerfilId != perfilId || u.VersaoSessao != vu || u.VersaoPerfil != vp)
            return null;
        var codigos = await _permissoes.ObterPermissoesAsync(principal, ct);
        return new AtorAdministrativo(id, new PerfilAdministrativo(u.PerfilId, u.Nome,
            u.PerfilAtivo, u.EhSistema, codigos));
    }

    /// <summary>Carrega os perfis e concessões persistidas para validar alvos.</summary>
    /// <param name="ct">Cancelamento da requisição.</param>
    /// <returns>Perfis indexados por ID, sem rastreamento EF.</returns>
    public async Task<Dictionary<int, PerfilAdministrativo>> ObterPerfisAsync(CancellationToken ct)
    {
        var perfis = await _db.Perfis.AsNoTracking().Include(p => p.PerfilPermissoes)
            .ThenInclude(pp => pp.Permissao).ToListAsync(ct);
        return perfis.ToDictionary(p => p.Id, p => new PerfilAdministrativo(p.Id, p.Nome,
            p.Ativo, p.EhSistema, p.PerfilPermissoes.Select(pp => pp.Permissao.Codigo)
                .ToHashSet(StringComparer.Ordinal)));
    }

    /// <summary>Verifica se existe uma conta ativa vinculada ao perfil de recuperação íntegro.</summary>
    /// <param name="ct">Cancelamento da requisição.</param>
    /// <returns>Verdadeiro quando a invariante administrativa está satisfeita.</returns>
    public async Task<bool> ExisteAdministradorAsync(CancellationToken ct)
    {
        var perfis = await ObterPerfisAsync(ct);
        return perfis.TryGetValue(RegrasAdministrativas.PerfilAdministradorId, out var perfil) &&
            RegrasAdministrativas.AdministradorLegitimo(perfil) &&
            await _db.Usuarios.AsNoTracking().AnyAsync(u => u.Ativo && u.DataArquivamentoUtc == null && u.PerfilId == perfil.Id, ct);
    }
}
