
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

        [Required]
        public int PerfilId { get; set; }

        [ForeignKey("PerfilId")]
        public virtual Perfil Perfil { get; set; } = null!;

        public bool Ativo { get; set; } = true;

        /// <summary>Instante UTC de arquivamento; nulo para contas não arquivadas.</summary>
        /// <remarks>Uma conta arquivada deve permanecer inativa. O histórico e o e-mail são preservados.</remarks>
        public DateTime? DataArquivamentoUtc { get; set; }

        public bool PrimeiroAcesso { get; set; } = true;

        public Guid VersaoSessao { get; set; } = Guid.Empty;

        public DateTime DataCriacao { get; set; } = DateTime.Now;

        public DateTime? DataAtualizacao { get; set; }

        public DateTime? UltimoAcesso { get; set; }

        public virtual ICollection<MovimentacaoEstoque>
            MovimentacoesEstoque
        { get; set; }
            = new List<MovimentacaoEstoque>();
    }
}
