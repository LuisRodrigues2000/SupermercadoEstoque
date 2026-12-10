using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;

namespace SupermercadoEstoque.Web.Authorization;

/// <summary>Regras do ciclo de vida de contas operacionais.</summary>
/// <remarks>As regras de delegação da NUC-02B continuam sendo aplicadas. Nenhuma operação aceita o perfil ou o estado enviados pelo cliente.</remarks>
public static class CicloVidaUsuarios
{
    /// <summary>Confere a autorização de uma operação sobre outra conta não administrativa.</summary>
    /// <param name="ator">Responsável revalidado no banco.</param>
    /// <param name="alvo">Conta persistida.</param>
    /// <param name="perfil">Perfil efetivo da conta-alvo.</param>
    /// <param name="codigo">Permissão específica da operação.</param>
    /// <returns>Verdadeiro quando o alvo está dentro dos limites administrativos.</returns>
    public static bool PodeOperar(AtorAdministrativo ator, Usuario alvo, PerfilAdministrativo perfil, string codigo) =>
        (codigo is RegrasAdministrativas.UsuariosArquivar or RegrasAdministrativas.UsuariosDesarquivar or RegrasAdministrativas.UsuariosExcluir) &&
        ator.Tem(RegrasAdministrativas.UsuariosVisualizar) && ator.Tem(codigo) &&
        alvo.Id != ator.UsuarioId && alvo.PerfilId != RegrasAdministrativas.PerfilAdministradorId &&
        alvo.PerfilId == perfil.Id && RegrasAdministrativas.PodeGerenciar(ator, perfil);

    /// <summary>Limita a exclusão a contas nunca autenticadas e com primeiro acesso pendente.</summary>
    /// <param name="id">Identificador da conta previamente autorizada.</param>
    /// <returns>Predicado traduzível para SQL, usado novamente no momento da exclusão.</returns>
    /// <remarks>Movimentações antigas podem ter apenas o nome do responsável. O veto por nome é conservador;
    /// não tentamos adivinhar a identidade de registros legados. Na dúvida, arquive a conta.</remarks>
    public static Expression<Func<Usuario, bool>> ElegibilidadeBasica(int id) => u =>
        u.Id == id && u.PerfilId != RegrasAdministrativas.PerfilAdministradorId &&
        u.PrimeiroAcesso && u.UltimoAcesso == null && !u.MovimentacoesEstoque.Any();

    /// <summary>Registra o acesso somente se a conta e o perfil mantiverem as versões autenticadas.</summary>
    /// <param name="db">Contexto canônico da requisição de login.</param>
    /// <param name="usuarioId">Identificador persistido da conta.</param>
    /// <param name="perfilId">Identificador do perfil consultado antes da verificação da senha.</param>
    /// <param name="versaoUsuario">Versão da conta usada na autenticação.</param>
    /// <param name="versaoPerfil">Versão do perfil usada na autenticação.</param>
    /// <param name="agora">Horário do último acesso, seguindo a convenção existente.</param>
    /// <param name="ct">Cancelamento da requisição.</param>
    /// <returns>Quantidade de contas atualizadas; zero indica que a tentativa perdeu validade.</returns>
    /// <remarks>O cookie só deve ser emitido após o retorno de uma linha atualizada.</remarks>
    public static Task<int> RegistrarAcessoAsync(SupermercadoEstoqueDbContext db, int usuarioId,
        int perfilId, Guid versaoUsuario, Guid versaoPerfil, DateTime agora, CancellationToken ct = default) =>
        db.Usuarios.Where(u => u.Id == usuarioId && u.Ativo && u.DataArquivamentoUtc == null &&
            u.VersaoSessao == versaoUsuario && u.PerfilId == perfilId && u.Perfil.Ativo &&
            u.Perfil.VersaoSessao == versaoPerfil)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.UltimoAcesso, (DateTime?)agora), ct);
}
