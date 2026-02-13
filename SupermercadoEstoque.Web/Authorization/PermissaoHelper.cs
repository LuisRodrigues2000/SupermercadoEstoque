using System.Security.Claims;

namespace SupermercadoEstoque.Web.Authorization
{
    /// <summary>
    /// Helper para verificar permissões do usuário logado
    /// </summary>
    public static class PermissaoHelper
    {
        /// <summary>
        /// Verifica se o usuário tem um dos perfis especificados
        /// </summary>
        public static bool TemPerfil(ClaimsPrincipal user, params string[] perfis)
        {
            if (user?.Identity?.IsAuthenticated != true)
                return false;

            var perfilUsuario = user.FindFirst("Perfil")?.Value
                ?? user.FindFirst(ClaimTypes.Role)?.Value;

            if (string.IsNullOrEmpty(perfilUsuario))
                return false;

            return perfis.Any(p => p.Equals(perfilUsuario, StringComparison.OrdinalIgnoreCase));
        }

        // Métodos específicos para cada permissão
        public static bool PodeGerenciarUsuarios(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador);

        public static bool PodeGerenciarProdutos(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente);

        public static bool PodeExcluirProdutos(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador);

        public static bool PodeMovimentarEstoque(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente, Permissoes.Operador);

        public static bool PodeAjustarEstoque(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente);

        public static bool PodeEstornarMovimentacao(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente);

        public static bool PodeVerRelatoriosFinanceiros(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta);

        public static bool PodeVerIndicadoresFinanceiros(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta);

        public static bool PodeVerPrecoCusto(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta);

        public static bool PodeAcessarConfiguracoes(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador);

        public static bool PodeVerLogsAuditoria(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente);

        public static bool PodeExportarRelatorios(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta);

        public static bool EhAdministrador(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Administrador);

        public static bool EhGerente(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Gerente);

        public static bool EhOperador(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Operador);

        public static bool EhConsulta(ClaimsPrincipal user)
            => TemPerfil(user, Permissoes.Consulta);
    }
}
