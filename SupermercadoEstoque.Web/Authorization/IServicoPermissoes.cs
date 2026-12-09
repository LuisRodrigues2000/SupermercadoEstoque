using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace SupermercadoEstoque.Web.Authorization
{
    /// <summary>
    /// Define a consulta central de permissões efetivas do usuário autenticado.
    /// </summary>
    /// <remarks>
    /// A implementação deve consultar os vínculos atuais no banco de dados,
    /// negar acesso por padrão e não conceder privilégios pelo nome do perfil.
    /// </remarks>
    public interface IServicoPermissoes
    {
        /// <summary>
        /// Obtém os códigos concedidos ao usuário e ao seu perfil ativo.
        /// </summary>
        /// <param name="usuario">Identidade autenticada da requisição.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Conjunto independente de códigos, vazio quando não há acesso.</returns>
        Task<HashSet<string>> ObterPermissoesAsync(
            ClaimsPrincipal usuario,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifica se o usuário possui o código exato solicitado.
        /// </summary>
        /// <param name="usuario">Identidade autenticada da requisição.</param>
        /// <param name="codigo">Código de permissão requerido.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Verdadeiro somente quando o código foi concedido.</returns>
        Task<bool> TemPermissaoAsync(
            ClaimsPrincipal usuario,
            string codigo,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifica se o usuário possui pelo menos um dos códigos solicitados.
        /// </summary>
        /// <param name="usuario">Identidade autenticada da requisição.</param>
        /// <param name="codigos">Códigos alternativos aceitos pela operação.</param>
        /// <param name="cancellationToken">Token de cancelamento da operação.</param>
        /// <returns>Verdadeiro se houver ao menos uma permissão correspondente.</returns>
        Task<bool> TemAlgumaPermissaoAsync(
            ClaimsPrincipal usuario,
            IEnumerable<string> codigos,
            CancellationToken cancellationToken = default);
    }
}
