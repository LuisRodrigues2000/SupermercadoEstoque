using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using SupermercadoEstoque.Web.Authorization;

namespace SupermercadoEstoque.Web.Filters
{
    /// <summary>
    /// Protege actions e controllers consultando o serviço central de permissões.
    /// </summary>
    /// <remarks>
    /// Os códigos de um mesmo atributo são alternativas (OU). A aplicação de
    /// múltiplos atributos exige a satisfação de cada filtro (E). Não substitui
    /// a autenticação, a validação de sessão ou a proteção antiforgery.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class AutorizaPermissaoAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string[] _permissoes;

        /// <summary>
        /// Define as permissões alternativas aceitas pela operação protegida.
        /// </summary>
        /// <param name="permissoes">Códigos exatos de permissão.</param>
        public AutorizaPermissaoAttribute(params string[] permissoes)
        {
            // Copia os códigos para impedir mudanças acidentais no atributo.
            _permissoes = permissoes?.ToArray() ?? Array.Empty<string>();
        }

        /// <summary>
        /// Verifica o acesso antes da execução da action.
        /// </summary>
        /// <param name="context">Contexto de autorização da requisição MVC.</param>
        /// <returns>Tarefa que representa a verificação assíncrona.</returns>
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var usuario = context.HttpContext.User;

            if (usuario.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            if (!_permissoes.Any(c => !string.IsNullOrWhiteSpace(c)))
            {
                context.Result = new ForbidResult();
                return;
            }

            // O filtro e a Navbar usam a mesma implementação registrada por requisição.
            // A resolução por DI evita dependência direta do Entity Framework no atributo.
            var servico = context.HttpContext.RequestServices
                .GetRequiredService<IServicoPermissoes>();

            var autorizado = await servico.TemAlgumaPermissaoAsync(
                usuario,
                _permissoes,
                context.HttpContext.RequestAborted);

            // Preserva o tratamento de acesso negado do AUTH-06A.
            // Falhas de infraestrutura não são convertidas em autorização concedida.
            if (!autorizado)
                context.Result = new ForbidResult();
        }
    }
}
