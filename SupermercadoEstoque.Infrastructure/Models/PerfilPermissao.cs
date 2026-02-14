using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Tabela de relacionamento entre Perfil e Permissão
    /// </summary>
    [Table("PerfilPermissoes")]
    public class PerfilPermissao
    {
        public int PerfilId { get; set; }
        public virtual Perfil Perfil { get; set; } = null!;

        public int PermissaoId { get; set; }
        public virtual Permissao Permissao { get; set; } = null!;
    }
}
