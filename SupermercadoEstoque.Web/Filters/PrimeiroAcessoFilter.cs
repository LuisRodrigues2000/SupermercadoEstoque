using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using System.Security.Claims;

namespace SupermercadoEstoque.Web.Filters
{
    public class PrimeiroAcessoFilter : IAsyncActionFilter
    {
        private readonly SupermercadoEstoqueDbContext _context;

        public PrimeiroAcessoFilter(SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var user = context.HttpContext.User;

            // Se não está autenticado, continua normalmente
            if (!user.Identity?.IsAuthenticated ?? true)
            {
                await next();
                return;
            }

            // Obtém o controller e action atuais
            var controller = context.RouteData.Values["controller"]?.ToString();
            var action = context.RouteData.Values["action"]?.ToString();

            // Permite acesso às ações de AlterarSenha e Logout sem redirecionamento
            var acoesPermitidas = new List<(string Controller, string Action)>
            {
                ("Account", "AlterarSenha"),
                ("Account", "Logout")
            };

            if (acoesPermitidas.Any(a =>
                a.Controller.Equals(controller, StringComparison.OrdinalIgnoreCase) &&
                a.Action.Equals(action, StringComparison.OrdinalIgnoreCase)))
            {
                await next();
                return;
            }

            // Verifica se é primeiro acesso
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(userId) && int.TryParse(userId, out int id))
            {
                var usuario = await _context.Usuarios
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (usuario != null && usuario.PrimeiroAcesso)
                {
                    // Redireciona para alteração de senha
                    context.Result = new RedirectToActionResult("AlterarSenha", "Account", null);
                    return;
                }
            }

            await next();
        }
    }
}
