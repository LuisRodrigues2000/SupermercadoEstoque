
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    [Table("Perfis")]
    public class Perfil
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Nome { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Descricao { get; set; }

        public bool Ativo { get; set; } = true;

        public bool EhSistema { get; set; } = false;

        public Guid VersaoSessao { get; set; } = Guid.Empty;

        public DateTime DataCriacao { get; set; } = DateTime.Now;

        public virtual ICollection<Usuario> Usuarios { get; set; }
            = new List<Usuario>();

        public virtual ICollection<PerfilPermissao>
            PerfilPermissoes
        { get; set; }
            = new List<PerfilPermissao>();
    }
}
