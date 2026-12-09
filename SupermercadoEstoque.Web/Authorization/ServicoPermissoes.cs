
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;

namespace SupermercadoEstoque.Web.Authorization
{
    public sealed class ServicoPermissoes
    {
        private readonly SupermercadoEstoqueDbContext _context;

        public ServicoPermissoes(
            SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        public async Task<HashSet<string>> ObterPermissoesAsync(
            ClaimsPrincipal usuario,
            CancellationToken cancellationToken = default)
        {
            if (usuario.Identity?.IsAuthenticated != true)
            {
                return new HashSet<string>(
                    StringComparer.Ordinal);
            }

            var usuarioIdClaim = usuario.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(usuarioIdClaim, out int usuarioId))
            {
                return new HashSet<string>(
                    StringComparer.Ordinal);
            }

            var codigos = await (
                from u in _context.Usuarios.AsNoTracking()
                join pp in _context.PerfilPermissoes.AsNoTracking()
                    on u.PerfilId equals pp.PerfilId
                where u.Id == usuarioId
                    && u.Ativo
                    && u.Perfil.Ativo
                select pp.Permissao.Codigo
            )
            .Distinct()
            .ToListAsync(cancellationToken);

            return new HashSet<string>(
                codigos,
                StringComparer.Ordinal);
        }

        public async Task<bool> TemPermissaoAsync(
            ClaimsPrincipal usuario,
            string codigo,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return false;

            var permissoes = await ObterPermissoesAsync(
                usuario,
                cancellationToken);

            return permissoes.Contains(codigo);
        }

        public async Task<bool> TemAlgumaPermissaoAsync(
            ClaimsPrincipal usuario,
            IEnumerable<string> codigos,
            CancellationToken cancellationToken = default)
        {
            var permissoes = await ObterPermissoesAsync(
                usuario,
                cancellationToken);

            return codigos.Any(
                codigo => permissoes.Contains(codigo));
        }
    }
}
