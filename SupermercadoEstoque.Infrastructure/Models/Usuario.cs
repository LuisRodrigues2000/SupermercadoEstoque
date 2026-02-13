using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SupermercadoEstoque.Infrastructure.Models.Enums;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Representa um usuário do sistema
    /// </summary>
    [Table("Usuarios")]
    public class Usuario
    {
        /// <summary>
        /// Identificador único do usuário
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Nome completo do usuário
        /// </summary>
        [Required(ErrorMessage = "O campo Nome é obrigatório.")]
        [StringLength(150, ErrorMessage = "O Nome deve ter no máximo {1} caracteres.")]
        [Display(Name = "Nome Completo")]
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// E-mail do usuário (usado para login)
        /// </summary>
        [Required(ErrorMessage = "O campo E-mail é obrigatório.")]
        [StringLength(200, ErrorMessage = "O E-mail deve ter no máximo {1} caracteres.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Hash da senha do usuário
        /// </summary>
        [Required]
        [StringLength(500)]
        public string SenhaHash { get; set; } = string.Empty;

        /// <summary>
        /// Perfil/Papel do usuário no sistema
        /// </summary>
        [Required(ErrorMessage = "Selecione um Perfil.")]
        [Display(Name = "Perfil")]
        public Perfil Perfil { get; set; }

        /// <summary>
        /// Indica se o usuário está ativo no sistema
        /// </summary>
        [Display(Name = "Usuário Ativo")]
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Data e hora de criação do usuário
        /// </summary>
        [Display(Name = "Data de Cadastro")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = false)]
        public DateTime DataCriacao { get; set; } = DateTime.Now;

        /// <summary>
        /// Data e hora do último acesso
        /// </summary>
        [Display(Name = "Último Acesso")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = false)]
        public DateTime? UltimoAcesso { get; set; }

        /// <summary>
        /// Data e hora da última atualização do cadastro
        /// </summary>
        [Display(Name = "Última Atualização")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = false)]
        public DateTime? DataAtualizacao { get; set; }

        /// <summary>
        /// Token para recuperação de senha
        /// </summary>
        [StringLength(500)]
        public string? TokenRecuperacaoSenha { get; set; }

        /// <summary>
        /// Data de expiração do token de recuperação
        /// </summary>
        public DateTime? TokenExpiracao { get; set; }

        /// <summary>
        /// Indica se é o primeiro acesso (força troca de senha)
        /// </summary>
        [Display(Name = "Primeiro Acesso")]
        public bool PrimeiroAcesso { get; set; } = true;

        // ================================
        // PROPRIEDADES DE NAVEGAÇÃO
        // ================================

        /// <summary>
        /// Movimentações de estoque realizadas por este usuário
        /// </summary>
        public virtual ICollection<MovimentacaoEstoque>? MovimentacoesEstoque { get; set; }

        // ================================
        // MÉTODOS AUXILIARES
        // ================================

        /// <summary>
        /// Verifica se o usuário tem determinado perfil
        /// </summary>
        public bool TemPerfil(Perfil perfil) => Perfil == perfil;

        /// <summary>
        /// Verifica se o usuário tem permissão igual ou superior ao perfil informado
        /// </summary>
        public bool TemPermissaoMinima(Perfil perfilMinimo) => (int)Perfil <= (int)perfilMinimo;

        /// <summary>
        /// Retorna uma representação string do usuário
        /// </summary>
        public override string ToString() => $"{Nome} ({Email})";
    }
}
