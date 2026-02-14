using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Representa uma permissão do sistema
    /// </summary>
    [Table("Permissoes")]
    public class Permissao
    {
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Código único da permissão (ex: "Produtos.Criar")
        /// </summary>
        [Required]
        [StringLength(100)]
        public string Codigo { get; set; } = string.Empty;

        /// <summary>
        /// Nome amigável (ex: "Cadastrar Produto")
        /// </summary>
        [Required]
        [StringLength(100)]
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// Descrição da permissão
        /// </summary>
        [StringLength(255)]
        public string? Descricao { get; set; }

        /// <summary>
        /// Módulo ao qual pertence (ex: "Produtos", "Estoque", "Usuários")
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Modulo { get; set; } = string.Empty;

        /// <summary>
        /// Ordem de exibição dentro do módulo
        /// </summary>
        public int Ordem { get; set; }

        /// <summary>
        /// Perfis que possuem esta permissão
        /// </summary>
        public virtual ICollection<PerfilPermissao> PerfilPermissoes { get; set; } = new List<PerfilPermissao>();
    }
}
