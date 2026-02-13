using Microsoft.AspNetCore.Authorization;

namespace SupermercadoEstoque.Web.Authorization
{
    /// <summary>
    /// Configuração das políticas de autorização do sistema
    /// </summary>
    public static class PoliticasAutorizacao
    {
        // Nomes das políticas
        public const string PodeGerenciarUsuarios = "PodeGerenciarUsuarios";
        public const string PodeGerenciarProdutos = "PodeGerenciarProdutos";
        public const string PodeExcluirProdutos = "PodeExcluirProdutos";
        public const string PodeMovimentarEstoque = "PodeMovimentarEstoque";
        public const string PodeAjustarEstoque = "PodeAjustarEstoque";
        public const string PodeEstornarMovimentacao = "PodeEstornarMovimentacao";
        public const string PodeVerRelatoriosFinanceiros = "PodeVerRelatoriosFinanceiros";
        public const string PodeVerIndicadoresFinanceiros = "PodeVerIndicadoresFinanceiros";
        public const string PodeVerPrecoCusto = "PodeVerPrecoCusto";
        public const string PodeAcessarConfiguracoes = "PodeAcessarConfiguracoes";
        public const string PodeVerLogsAuditoria = "PodeVerLogsAuditoria";
        public const string PodeExportarRelatorios = "PodeExportarRelatorios";

        /// <summary>
        /// Registra todas as políticas de autorização
        /// </summary>
        public static void ConfigurarPoliticas(AuthorizationOptions options)
        {
            // Usuários - Apenas Administrador
            options.AddPolicy(PodeGerenciarUsuarios, policy =>
                policy.RequireRole(Permissoes.Administrador));

            // Produtos - Cadastrar/Editar: Admin e Gerente
            options.AddPolicy(PodeGerenciarProdutos, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente));

            // Produtos - Excluir: Apenas Admin
            options.AddPolicy(PodeExcluirProdutos, policy =>
                policy.RequireRole(Permissoes.Administrador));

            // Estoque - Entrada/Saída: Admin, Gerente, Operador
            options.AddPolicy(PodeMovimentarEstoque, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente, Permissoes.Operador));

            // Estoque - Ajustar: Admin e Gerente
            options.AddPolicy(PodeAjustarEstoque, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente));

            // Movimentações - Estornar: Admin e Gerente
            options.AddPolicy(PodeEstornarMovimentacao, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente));

            // Relatórios Financeiros: Admin, Gerente, Consulta
            options.AddPolicy(PodeVerRelatoriosFinanceiros, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta));

            // Indicadores Financeiros no Dashboard: Admin, Gerente, Consulta
            options.AddPolicy(PodeVerIndicadoresFinanceiros, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta));

            // Preço de Custo: Admin, Gerente, Consulta
            options.AddPolicy(PodeVerPrecoCusto, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta));

            // Configurações: Apenas Admin
            options.AddPolicy(PodeAcessarConfiguracoes, policy =>
                policy.RequireRole(Permissoes.Administrador));

            // Logs de Auditoria: Admin e Gerente
            options.AddPolicy(PodeVerLogsAuditoria, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente));

            // Exportar Relatórios: Admin, Gerente, Consulta
            options.AddPolicy(PodeExportarRelatorios, policy =>
                policy.RequireRole(Permissoes.Administrador, Permissoes.Gerente, Permissoes.Consulta));
        }
    }
}
