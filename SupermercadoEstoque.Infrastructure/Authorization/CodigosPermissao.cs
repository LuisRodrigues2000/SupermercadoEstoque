namespace SupermercadoEstoque.Infrastructure.Authorization;

/// <summary>Catálogo canônico de códigos de autorização, compartilhado pelo seed e pela aplicação.</summary>
public static class CodigosPermissao
{
    /// <summary>Permissões do módulo Dashboard.</summary>
    public static class Dashboard
    {
        /// <summary>Visualizar Dashboard.</summary>
        public const string Visualizar = "Dashboard.Visualizar";
        /// <summary>Ver Indicadores Financeiros.</summary>
        public const string IndicadoresFinanceiros = "Dashboard.IndicadoresFinanceiros";
    }

    /// <summary>Permissões do módulo Produtos.</summary>
    public static class Produtos
    {
        /// <summary>Listar Produtos.</summary>
        public const string Visualizar = "Produtos.Visualizar";
        /// <summary>Cadastrar Produto.</summary>
        public const string Criar = "Produtos.Criar";
        /// <summary>Editar Produto.</summary>
        public const string Editar = "Produtos.Editar";
        /// <summary>Excluir Produto.</summary>
        public const string Excluir = "Produtos.Excluir";
        /// <summary>Ver Preço de Custo.</summary>
        public const string VerPrecoCusto = "Produtos.VerPrecoCusto";
    }

    /// <summary>Permissões do módulo Estoque.</summary>
    public static class Estoque
    {
        /// <summary>Visualizar Estoque.</summary>
        public const string Visualizar = "Estoque.Visualizar";
        /// <summary>Registrar Entrada.</summary>
        public const string Entrada = "Estoque.Entrada";
        /// <summary>Registrar Saída.</summary>
        public const string Saida = "Estoque.Saida";
        /// <summary>Ajustar Estoque.</summary>
        public const string Ajustar = "Estoque.Ajustar";
    }

    /// <summary>Permissões do módulo Movimentacoes.</summary>
    public static class Movimentacoes
    {
        /// <summary>Visualizar Movimentações.</summary>
        public const string Visualizar = "Movimentacoes.Visualizar";
        /// <summary>Estornar Movimentação.</summary>
        public const string Estornar = "Movimentacoes.Estornar";
    }

    /// <summary>Permissões do módulo Relatorios.</summary>
    public static class Relatorios
    {
        /// <summary>Relatório de Estoque.</summary>
        public const string Estoque = "Relatorios.Estoque";
        /// <summary>Relatório de Movimentações.</summary>
        public const string Movimentacoes = "Relatorios.Movimentacoes";
        /// <summary>Relatório Financeiro.</summary>
        public const string Financeiro = "Relatorios.Financeiro";
        /// <summary>Exportar Relatórios.</summary>
        public const string Exportar = "Relatorios.Exportar";
    }

    /// <summary>Permissões do módulo Usuarios.</summary>
    public static class Usuarios
    {
        /// <summary>Listar Usuários.</summary>
        public const string Visualizar = "Usuarios.Visualizar";
        /// <summary>Cadastrar Usuário.</summary>
        public const string Criar = "Usuarios.Criar";
        /// <summary>Editar Usuário.</summary>
        public const string Editar = "Usuarios.Editar";
        /// <summary>Desativar Usuário.</summary>
        public const string Desativar = "Usuarios.Desativar";
        /// <summary>Alterar Permissões.</summary>
        public const string AlterarPermissoes = "Usuarios.AlterarPermissoes";
        /// <summary>Arquivar contas operacionais e suspender acesso.</summary>
        public const string Arquivar = "Usuarios.Arquivar";
        /// <summary>Desarquivar contas sem reativar o acesso.</summary>
        public const string Desarquivar = "Usuarios.Desarquivar";
        /// <summary>Excluir definitivamente contas elegíveis sem histórico.</summary>
        public const string Excluir = "Usuarios.Excluir";
    }

    /// <summary>Permissões do módulo Perfis.</summary>
    public static class Perfis
    {
        /// <summary>Listar Perfis.</summary>
        public const string Visualizar = "Perfis.Visualizar";
        /// <summary>Criar Perfil.</summary>
        public const string Criar = "Perfis.Criar";
        /// <summary>Editar Perfil.</summary>
        public const string Editar = "Perfis.Editar";
        /// <summary>Excluir Perfil.</summary>
        public const string Excluir = "Perfis.Excluir";
    }

    /// <summary>Permissões do módulo Configuracoes.</summary>
    public static class Configuracoes
    {
        /// <summary>Acessar Configurações.</summary>
        public const string Acessar = "Configuracoes.Acessar";
        /// <summary>Backup/Restore.</summary>
        public const string Backup = "Configuracoes.Backup";
        /// <summary>Logs de Auditoria.</summary>
        public const string Logs = "Configuracoes.Logs";
    }

    /// <summary>IDs estáveis e códigos oficiais, na ordem histórica do seed.</summary>
    /// <returns>Cópia do catálogo; alterar a cópia não modifica o catálogo original.</returns>
    public static IReadOnlyDictionary<int, string> ObterCatalogo() => new Dictionary<int, string>
    {
        [1] = Dashboard.Visualizar,
        [2] = Dashboard.IndicadoresFinanceiros,
        [3] = Produtos.Visualizar,
        [4] = Produtos.Criar,
        [5] = Produtos.Editar,
        [6] = Produtos.Excluir,
        [7] = Produtos.VerPrecoCusto,
        [8] = Estoque.Visualizar,
        [9] = Estoque.Entrada,
        [10] = Estoque.Saida,
        [11] = Estoque.Ajustar,
        [12] = Movimentacoes.Visualizar,
        [13] = Movimentacoes.Estornar,
        [14] = Relatorios.Estoque,
        [15] = Relatorios.Movimentacoes,
        [16] = Relatorios.Financeiro,
        [17] = Relatorios.Exportar,
        [18] = Usuarios.Visualizar,
        [19] = Usuarios.Criar,
        [20] = Usuarios.Editar,
        [21] = Usuarios.Desativar,
        [22] = Usuarios.AlterarPermissoes,
        [23] = Perfis.Visualizar,
        [24] = Perfis.Criar,
        [25] = Perfis.Editar,
        [26] = Perfis.Excluir,
        [27] = Configuracoes.Acessar,
        [28] = Configuracoes.Backup,
        [29] = Configuracoes.Logs,
        [30] = Usuarios.Arquivar,
        [31] = Usuarios.Desarquivar,
        [32] = Usuarios.Excluir,
    };
}
