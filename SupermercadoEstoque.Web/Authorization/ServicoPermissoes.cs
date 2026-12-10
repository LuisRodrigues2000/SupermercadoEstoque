using SupermercadoEstoque.Infrastructure.Authorization;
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
    /// <summary>
    /// Consulta as permissões efetivas do usuário no banco de dados canônico.
    /// </summary>
    /// <remarks>
    /// O identificador do usuário vem da identidade autenticada. O perfil e os
    /// vínculos de permissões são obtidos do banco, não do cookie. Este serviço
    /// não substitui a revogação de sessões feita pelo <see cref="ValidadorSessao"/>.
    /// </remarks>
    public sealed class ServicoPermissoes : IServicoPermissoes
    {
        private readonly SupermercadoEstoqueDbContext _context;

        /// <summary>
        /// Inicializa o serviço com o contexto de dados da aplicação.
        /// </summary>
        /// <param name="context">Contexto registrado no escopo da requisição.</param>
        /// <exception cref="ArgumentNullException">Contexto não informado.</exception>
        public ServicoPermissoes(SupermercadoEstoqueDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<HashSet<string>> ObterPermissoesAsync(
            ClaimsPrincipal usuario,
            CancellationToken cancellationToken = default)
        {
            if (usuario?.Identity?.IsAuthenticated != true)
                return new HashSet<string>(StringComparer.Ordinal);

            var usuarioIdClaim = usuario.FindFirstValue(ClaimTypes.NameIdentifier);

            // Uma identidade sem identificador válido não pode receber permissões.
            if (!int.TryParse(usuarioIdClaim, out int usuarioId) || usuarioId <= 0)
                return new HashSet<string>(StringComparer.Ordinal);

            // O perfil efetivo é determinado pelo vínculo atual do usuário.
            // Não há exceção para Administrador nem uso do PerfilId do cookie.
            var codigos = await (
                from u in _context.Usuarios.AsNoTracking()
                join pp in _context.PerfilPermissoes.AsNoTracking()
                    on u.PerfilId equals pp.PerfilId
                where u.Id == usuarioId && u.Ativo && u.DataArquivamentoUtc == null && u.Perfil.Ativo
                select pp.Permissao.Codigo
            )
            .Distinct()
            .ToListAsync(cancellationToken);

            // Mantém a comparação exata já utilizada no layout e no filtro.
            // Não armazena grants em cache entre requisições nem converte códigos legados.
            var oficiais = CodigosPermissao.ObterCatalogo().Values.ToHashSet(StringComparer.Ordinal);
            return new HashSet<string>(codigos.Where(oficiais.Contains), StringComparer.Ordinal);
        }

        /// <inheritdoc />
        public async Task<bool> TemPermissaoAsync(
            ClaimsPrincipal usuario,
            string codigo,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return false;

            var permissoes = await ObterPermissoesAsync(usuario, cancellationToken);
            return permissoes.Contains(codigo);
        }

        /// <inheritdoc />
        public async Task<bool> TemAlgumaPermissaoAsync(
            ClaimsPrincipal usuario,
            IEnumerable<string> codigos,
            CancellationToken cancellationToken = default)
        {
            if (codigos is null)
                return false;

            var solicitadas = codigos.Where(c => !string.IsNullOrWhiteSpace(c)).ToArray();

            // Uma operação sem códigos válidos não deve ser autorizada por engano.
            if (solicitadas.Length == 0)
                return false;

            var permissoes = await ObterPermissoesAsync(usuario, cancellationToken);
            return solicitadas.Any(permissoes.Contains);
        }
    }
}
