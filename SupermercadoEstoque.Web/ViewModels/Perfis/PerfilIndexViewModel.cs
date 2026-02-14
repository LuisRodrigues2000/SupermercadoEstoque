namespace SupermercadoEstoque.Web.ViewModels.Perfis;

public class PerfilIndexViewModel
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public bool Ativo { get; set; }
    public bool EhSistema { get; set; }
    public int QuantidadeUsuarios { get; set; }
    public int QuantidadePermissoes { get; set; }
}
