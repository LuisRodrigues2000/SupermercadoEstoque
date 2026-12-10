
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;

namespace SupermercadoEstoque.Web.Authorization
{
    public static class ValidadorSessao
    {
        public const string ClaimVersaoUsuario = "VersaoSessaoUsuario";
        public const string ClaimVersaoPerfil = "VersaoSessaoPerfil";

        public static async Task ValidarAsync(
            CookieValidatePrincipalContext context)
        {
            var principal = context.Principal;

            if (principal?.Identity?.IsAuthenticated != true)
            {
                await InvalidarAsync(context);
                return;
            }

            var usuarioIdClaim =
                principal.FindFirstValue(ClaimTypes.NameIdentifier);

            var perfilIdClaim =
                principal.FindFirstValue("PerfilId");

            var versaoUsuarioClaim =
                principal.FindFirstValue(ClaimVersaoUsuario);

            var versaoPerfilClaim =
                principal.FindFirstValue(ClaimVersaoPerfil);

            if (!int.TryParse(usuarioIdClaim, out var usuarioId) ||
                !int.TryParse(perfilIdClaim, out var perfilId) ||
                !Guid.TryParse(versaoUsuarioClaim, out var versaoUsuario) ||
                !Guid.TryParse(versaoPerfilClaim, out var versaoPerfil))
            {
                await InvalidarAsync(context);
                return;
            }

            var dbContext = context.HttpContext.RequestServices
                .GetRequiredService<SupermercadoEstoqueDbContext>();

            var usuario = await dbContext.Usuarios
                .AsNoTracking()
                .Where(u => u.Id == usuarioId)
                .Select(u => new
                {
                    u.Ativo,
                    u.DataArquivamentoUtc,
                    u.PerfilId,
                    u.VersaoSessao,
                    PerfilAtivo = u.Perfil.Ativo,
                    VersaoPerfil = u.Perfil.VersaoSessao
                })
                .SingleOrDefaultAsync(
                    context.HttpContext.RequestAborted);

            if (usuario == null ||
                !usuario.Ativo ||
                usuario.DataArquivamentoUtc != null ||
                !usuario.PerfilAtivo ||
                usuario.PerfilId != perfilId ||
                usuario.VersaoSessao != versaoUsuario ||
                usuario.VersaoPerfil != versaoPerfil)
            {
                await InvalidarAsync(context);
                return;
            }
        }

        private static async Task InvalidarAsync(
            CookieValidatePrincipalContext context)
        {
            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
