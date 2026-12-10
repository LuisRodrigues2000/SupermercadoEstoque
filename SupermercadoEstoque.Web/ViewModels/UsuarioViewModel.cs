using System.ComponentModel.DataAnnotations;

namespace SupermercadoEstoque.Web.ViewModels
{
    /// <summary>
    /// ViewModel para criação e edição de usuários
    /// </summary>
    public class UsuarioViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "O campo Nome é obrigatório.")]
        [StringLength(150, ErrorMessage = "O Nome deve ter no máximo {1} caracteres.")]
        [Display(Name = "Nome Completo")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O campo E-mail é obrigatório.")]
        [StringLength(200, ErrorMessage = "O E-mail deve ter no máximo {1} caracteres.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [StringLength(100, MinimumLength = 6, ErrorMessage = "A Senha deve ter entre {2} e {1} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Senha")]
        public string? Senha { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar Senha")]
        [Compare("Senha", ErrorMessage = "As senhas não conferem.")]
        public string? ConfirmarSenha { get; set; }

        [Required(ErrorMessage = "Selecione um Perfil.")]
        [Display(Name = "Perfil")]
        public int PerfilId { get; set; }

        /// <summary>
        /// Nome do perfil (para exibição)
        /// </summary>
        public string? PerfilNome { get; set; }

        [Display(Name = "Usuário Ativo")]
        public bool Ativo { get; set; } = true;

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
        public int PerfilId { get; set; }
        public string PerfilNome { get; set; } = string.Empty;
        public bool Ativo { get; set; }
        public DateTime DataCriacao { get; set; }
        public DateTime? UltimoAcesso { get; set; }
        public bool PrimeiroAcesso { get; set; }

        /// <summary>Data UTC de arquivamento para exibição, nunca recebida como alteração.</summary>
        public DateTime? DataArquivamentoUtc { get; set; }
    }

    /// <summary>
    /// ViewModel para criação de usuário
    /// </summary>
    public class CriarUsuarioViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        [Display(Name = "Nome Completo")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        [StringLength(150, ErrorMessage = "O e-mail deve ter no máximo 150 caracteres.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A senha é obrigatória.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 100 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Senha")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
            ErrorMessage = "A senha deve conter: 1 maiúscula, 1 minúscula, 1 número e 1 caractere especial.")]
        public string Senha { get; set; } = string.Empty;

        [Required(ErrorMessage = "A confirmação de senha é obrigatória.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar Senha")]
        [Compare("Senha", ErrorMessage = "As senhas não conferem.")]
        public string ConfirmarSenha { get; set; } = string.Empty;

        [Required(ErrorMessage = "O perfil é obrigatório.")]
        [Display(Name = "Perfil de Acesso")]
        public int PerfilId { get; set; }

        [Display(Name = "Usuário Ativo")]
        public bool Ativo { get; set; } = true;
    }

    /// <summary>
    /// ViewModel para edição de usuário
    /// </summary>
    public class EditarUsuarioViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        [Display(Name = "Nome Completo")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        [StringLength(150, ErrorMessage = "O e-mail deve ter no máximo 150 caracteres.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "O perfil é obrigatório.")]
        [Display(Name = "Perfil de Acesso")]
        public int PerfilId { get; set; }

        [Display(Name = "Usuário Ativo")]
        public bool Ativo { get; set; }

        [Display(Name = "Data de Criação")]
        public DateTime DataCriacao { get; set; }

        [Display(Name = "Último Acesso")]
        public DateTime? UltimoAcesso { get; set; }
    }

    /// <summary>
    /// ViewModel para redefinir senha
    /// </summary>
    public class RedefinirSenhaViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Nome")]
        public string Nome { get; set; } = string.Empty;

        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A nova senha é obrigatória.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 100 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nova Senha")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
            ErrorMessage = "A senha deve conter: 1 maiúscula, 1 minúscula, 1 número e 1 caractere especial.")]
        public string NovaSenha { get; set; } = string.Empty;

        [Required(ErrorMessage = "A confirmação de senha é obrigatória.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar Nova Senha")]
        [Compare("NovaSenha", ErrorMessage = "As senhas não conferem.")]
        public string ConfirmarNovaSenha { get; set; } = string.Empty;

        [Display(Name = "Forçar troca de senha no próximo login")]
        public bool ForcarTrocaSenha { get; set; } = true;
    }
}
