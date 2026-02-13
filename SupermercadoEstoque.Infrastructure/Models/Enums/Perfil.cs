using System.ComponentModel.DataAnnotations;

namespace SupermercadoEstoque.Infrastructure.Models.Enums
{
    /// <summary>
    /// Perfis de usuário do sistema com suas respectivas permissões
    /// </summary>
    public enum Perfil
    {
        /// <summary>
        /// Acesso total ao sistema - Dono, TI, Gerente Geral
        /// </summary>
        [Display(Name = "Administrador")]
        Administrador = 1,

        /// <summary>
        /// Gestão completa de estoque e relatórios - Gerente de loja, Supervisor
        /// </summary>
        [Display(Name = "Gerente")]
        Gerente = 2,

        /// <summary>
        /// Operações do dia-a-dia - Estoquista, Repositor
        /// </summary>
        [Display(Name = "Operador")]
        Operador = 3,

        /// <summary>
        /// Apenas visualização - Auditoria, Contabilidade
        /// </summary>
        [Display(Name = "Consulta")]
        Consulta = 4
    }
}
