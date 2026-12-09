
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;

namespace SupermercadoEstoque.Web.Filters
{
    /// <summary>
    /// Atributo para autorização baseada em permissões específicas.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Class | AttributeTargets.Method,
        AllowMultiple = true)]
    public class AutorizaPermissaoAttribute
        : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string[] _permissoes;

        /// <summary>
        /// Exige que o usuário tenha pelo menos uma
        /// das permissões especificadas.
        /// </summary>
        public AutorizaPermissaoAttribute(
            params string[] permissoes)
        {
            _permissoes = permissoes;
        }

        public async Task OnAuthorizationAsync(
            AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;

            // Verifica se o usuário está autenticado.
            if (user.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            // Obtém o identificador do perfil autenticado.
            var perfilIdClaim =
                user.FindFirst("PerfilId")?.Value;

            if (string.IsNullOrEmpty(perfilIdClaim) ||
                !int.TryParse(perfilIdClaim, out int perfilId))
            {
                context.Result = new ForbidResult();
                return;
            }

            // Obtém o contexto de banco de dados.
            var dbContext = context.HttpContext
                .RequestServices
                .GetRequiredService<SupermercadoEstoqueDbContext>();

            // Consulta as permissões cadastradas para o perfil.
            var permissoesUsuario = await dbContext.PerfilPermissoes
                .Where(pp => pp.PerfilId == perfilId)
                .Include(pp => pp.Permissao)
                .Select(pp => pp.Permissao.Codigo)
                .ToListAsync(context.HttpContext.RequestAborted);

            // Verifica se possui pelo menos uma
            // das permissões exigidas.
            var temPermissao = _permissoes.Any(
                p => permissoesUsuario.Contains(p));

            if (!temPermissao)
            {
                context.Result = new ForbidResult();
                return;
            }
        }
    }
}
