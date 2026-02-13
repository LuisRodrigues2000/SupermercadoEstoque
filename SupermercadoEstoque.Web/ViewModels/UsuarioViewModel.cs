using System.ComponentModel.DataAnnotations;
using SupermercadoEstoque.Infrastructure.Models.Enums;

namespace SupermercadoEstoque.Web.ViewModels
{
    /// <summary>
    /// ViewModel para criação e edição de usuários
    /// </summary>
    public class UsuarioViewModel
    {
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
        /// Senha do usuário (apenas para criação)
        /// </summary>
        [StringLength(100, MinimumLength = 6, ErrorMessage = "A Senha deve ter entre {2} e {1} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Senha")]
        public string? Senha { get; set; }

        /// <summary>
        /// Confirmação da senha
        /// </summary>
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar Senha")]
        [Compare("Senha", ErrorMessage = "As senhas não conferem.")]
        public string? ConfirmarSenha { get; set; }

        /// <summary>
        /// Perfil do usuário
        /// </summary>
        [Required(ErrorMessage = "Selecione um Perfil.")]
        [Display(Name = "Perfil")]
        public Perfil Perfil { get; set; }

        /// <summary>
        /// Indica se o usuário está ativo
        /// </summary>
        [Display(Name = "Usuário Ativo")]
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Indica se é edição (para controlar validação de senha)
        /// </summary>
        public bool IsEdicao => Id > 0;
    }

    /// <summary>
    /// ViewModel para listagem de usuários
    /// </summary>
    public class UsuarioListViewModel
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public Perfil Perfil { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime? UltimoAcesso { get; set; }
    }
}
