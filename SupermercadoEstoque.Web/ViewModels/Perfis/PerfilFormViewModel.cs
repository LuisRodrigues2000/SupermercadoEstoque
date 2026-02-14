using System.ComponentModel.DataAnnotations;

namespace SupermercadoEstoque.Web.ViewModels.Perfis;

public class PerfilFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "O nome é obrigatório")]
    [StringLength(50, ErrorMessage = "O nome deve ter no máximo 50 caracteres")]
    [Display(Name = "Nome do Perfil")]
    public string Nome { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "A descrição deve ter no máximo 255 caracteres")]
    [Display(Name = "Descrição")]
    public string? Descricao { get; set; }

    [Display(Name = "Ativo")]
    public bool Ativo { get; set; } = true;

    public bool EhSistema { get; set; }

    [Display(Name = "Permissões")]
    public List<ModuloPermissoesViewModel> Modulos { get; set; } = new();

    public List<int> PermissoesSelecionadas { get; set; } = new();
}

public class ModuloPermissoesViewModel
{
    public string NomeModulo { get; set; } = string.Empty;
    public List<PermissaoCheckboxViewModel> Permissoes { get; set; } = new();
}

public class PermissaoCheckboxViewModel
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public bool Selecionada { get; set; }
}
