using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    [Table("Usuarios")]
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Nome { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string SenhaHash { get; set; } = string.Empty;

        /// <summary>
        /// FK para o perfil do usuário
        /// </summary>
        [Required]
        public int PerfilId { get; set; }

        /// <summary>
        /// Perfil do usuário (navegação)
        /// </summary>
        [ForeignKey("PerfilId")]
        public virtual Perfil Perfil { get; set; } = null!;

        public bool Ativo { get; set; } = true;

        public bool PrimeiroAcesso { get; set; } = true;

        public DateTime DataCriacao { get; set; } = DateTime.Now;

        public DateTime? DataAtualizacao { get; set; }

        public DateTime? UltimoAcesso { get; set; }

        /// <summary>
        /// Movimentações realizadas pelo usuário
        /// </summary>
        public virtual ICollection<MovimentacaoEstoque> MovimentacoesEstoque { get; set; } = new List<MovimentacaoEstoque>();
    }
}
