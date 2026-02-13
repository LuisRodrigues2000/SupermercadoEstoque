using System.ComponentModel.DataAnnotations;

namespace SupermercadoEstoque.Web.ViewModels
{
    /// <summary>
    /// ViewModel para a tela de login
    /// </summary>
    public class LoginViewModel
    {
        /// <summary>
        /// E-mail do usuário
        /// </summary>
        [Required(ErrorMessage = "Informe seu e-mail.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Senha do usuário
        /// </summary>
        [Required(ErrorMessage = "Informe sua senha.")]
        [DataType(DataType.Password)]
        [Display(Name = "Senha")]
        public string Senha { get; set; } = string.Empty;

        /// <summary>
        /// Indica se deve manter o usuário logado
        /// </summary>
        [Display(Name = "Lembrar-me")]
        public bool LembrarMe { get; set; }

        /// <summary>
        /// URL para redirecionamento após login
        /// </summary>
        public string? ReturnUrl { get; set; }
    }
}
