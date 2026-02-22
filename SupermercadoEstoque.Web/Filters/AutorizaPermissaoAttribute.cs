using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;

namespace SupermercadoEstoque.Web.Filters
{
    /// <summary>
    /// Atributo para autorização baseada em permissões específicas
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class AutorizaPermissaoAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string[] _permissoes;

        /// <summary>
        /// Exige que o usuário tenha pelo menos uma das permissões especificadas
        /// </summary>
        /// <param name="permissoes">Códigos das permissões (ex: "PRODUTOS_CADASTRAR")</param>
        public AutorizaPermissaoAttribute(params string[] permissoes)
        {
            _permissoes = permissoes;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;

            // Verifica se está autenticado
            if (!user.Identity?.IsAuthenticated ?? true)
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return;
            }

            // Obtém o PerfilId do usuário logado
            var perfilIdClaim = user.FindFirst("PerfilId")?.Value;
            if (string.IsNullOrEmpty(perfilIdClaim) || !int.TryParse(perfilIdClaim, out int perfilId))
            {
                context.Result = new ForbidResult();
                return;
            }

            // Busca as permissões do perfil no banco
            var dbContext = context.HttpContext.RequestServices.GetRequiredService<SupermercadoEstoqueDbContext>();

            var permissoesUsuario = await dbContext.PerfilPermissoes
                .Where(pp => pp.PerfilId == perfilId)
                .Include(pp => pp.Permissao)
                .Select(pp => pp.Permissao.Codigo)
                .ToListAsync();

            // Verifica se o usuário tem pelo menos uma das permissões exigidas
            var temPermissao = _permissoes.Any(p => permissoesUsuario.Contains(p));

            if (!temPermissao)
            {
                // Redireciona para página de acesso negado
                context.Result = new RedirectToActionResult("AcessoNegado", "Home", null);
            }
        }
    }
}
