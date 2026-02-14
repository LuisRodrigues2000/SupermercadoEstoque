using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Representa um perfil de acesso do sistema
    /// </summary>
    [Table("Perfis")]
    public class Perfil
    {
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Nome do perfil
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// Descrição do perfil
        /// </summary>
        [StringLength(255)]
        public string? Descricao { get; set; }

        /// <summary>
        /// Indica se o perfil está ativo
        /// </summary>
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Indica se é um perfil do sistema (não pode ser excluído)
        /// </summary>
        public bool EhSistema { get; set; } = false;

        /// <summary>
        /// Data de criação
        /// </summary>
        public DateTime DataCriacao { get; set; } = DateTime.Now;

        /// <summary>
        /// Usuários com este perfil
        /// </summary>
        public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();

        /// <summary>
        /// Permissões deste perfil
        /// </summary>
        public virtual ICollection<PerfilPermissao> PerfilPermissoes { get; set; } = new List<PerfilPermissao>();
    }
}
