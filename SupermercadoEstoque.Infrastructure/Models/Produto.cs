using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Representa um produto do supermercado
    /// </summary>
    [Table("Produtos")]
    public class Produto
    {
        /// <summary>
        /// Identificador único do produto
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Nome do produto
        /// </summary>
        [Required(ErrorMessage = "O campo Nome é obrigatório.")]
        [StringLength(200, ErrorMessage = "O Nome deve ter no máximo {1} caracteres.")]
        [Display(Name = "Nome do Produto")]
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// Código de barras ou código interno do produto
        /// </summary>
        [Required(ErrorMessage = "O campo Código é obrigatório.")]
        [StringLength(50, ErrorMessage = "O Código deve ter no máximo {1} caracteres.")]
        [Display(Name = "Código")]
        public string Codigo { get; set; } = string.Empty;

        /// <summary>
        /// Descrição detalhada do produto
        /// </summary>
        [StringLength(1000, ErrorMessage = "A Descrição deve ter no máximo {1} caracteres.")]
        [Display(Name = "Descrição")]
        public string? Descricao { get; set; }

        /// <summary>
        /// Unidade de medida (UN, KG, L, etc.)
        /// </summary>
        [Required(ErrorMessage = "Selecione a Unidade de Medida.")]
        [StringLength(10, ErrorMessage = "A Unidade de Medida deve ter no máximo {1} caracteres.")]
        [Display(Name = "Unidade de Medida")]
        public string UnidadeMedida { get; set; } = string.Empty;

        /// <summary>
        /// Quantidade atual em estoque
        /// </summary>
        [Required(ErrorMessage = "Informe a Quantidade em Estoque.")]
        [Range(0, int.MaxValue, ErrorMessage = "A Quantidade em Estoque deve ser maior ou igual a zero.")]
        [Display(Name = "Quantidade em Estoque")]
        public int QuantidadeEstoque { get; set; }

        /// <summary>
        /// Quantidade mínima em estoque (para alertas)
        /// </summary>
        [Required(ErrorMessage = "Informe o Estoque Mínimo.")]
        [Range(0, int.MaxValue, ErrorMessage = "O Estoque Mínimo deve ser maior ou igual a zero.")]
        [Display(Name = "Estoque Mínimo")]
        public int EstoqueMinimo { get; set; }

        /// <summary>
        /// Preço de venda do produto
        /// </summary>
        [Required(ErrorMessage = "O campo Preço de Venda é obrigatório.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "O Preço de Venda deve ser maior que zero.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Preço de Venda")]
        [DisplayFormat(DataFormatString = "{0:C2}", ApplyFormatInEditMode = false)]
        public decimal PrecoVenda { get; set; }

        /// <summary>
        /// Preço de custo do produto
        /// </summary>
        [Required(ErrorMessage = "O campo Preço de Custo é obrigatório.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "O Preço de Custo deve ser maior que zero.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Preço de Custo")]
        [DisplayFormat(DataFormatString = "{0:C2}", ApplyFormatInEditMode = false)]
        public decimal PrecoCusto { get; set; }

        /// <summary>
        /// Indica se o produto está ativo no sistema
        /// </summary>
        [Display(Name = "Produto Ativo")]
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Data e hora da criação do produto
        /// </summary>

        //public DateTime DataCriacao { get; set; } = DateTime.Now;

        /// <summary>
        /// Data e hora da última atualização
        /// </summary>
        [Display(Name = "Última Atualização")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = false)]
        public DateTime? DataUltimaAtualizacao { get; set; }

        /// <summary>
        /// Categoria do produto (propriedade faltante)
        /// </summary>
        [Required(ErrorMessage = "Selecione uma Categoria.")]
        [StringLength(100, ErrorMessage = "A Categoria deve ter no máximo {1} caracteres.")]
        [Display(Name = "Categoria")]
        public string? Categoria { get; set; }

        /// <summary>
        /// Data de cadastro (propriedade faltante)
        /// </summary>
        [Display(Name = "Data de Cadastro")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = false)]
        public DateTime? DataCadastro { get; set; }

        /// <summary>
        /// Preço unitário (propriedade faltante)
        /// </summary>

        //[Column(TypeName = "decimal(18,2)")]
        //public decimal? PrecoUnitario { get; set; }

        /// <summary>
        /// Observações (propriedade faltante)
        /// </summary>

        //[StringLength(500)]
        //public string? Observacoes { get; set; }

        /// <summary>
        /// Número do documento (propriedade faltante)
        /// </summary>

        //[StringLength(50)]
        //public string? NumeroDocumento { get; set; }

        /// <summary>
        /// Movimentações de estoque relacionadas
        /// </summary>
        public virtual ICollection<MovimentacaoEstoque>? MovimentacoesEstoque { get; set; }

        // ================================
        // PROPRIEDADES CALCULADAS
        // ================================

        /// <summary>
        /// Indica se o estoque está baixo
        /// </summary>
        [NotMapped]
        public bool EstoqueBaixo => QuantidadeEstoque <= EstoqueMinimo;

        /// <summary>
        /// Valor total do estoque
        /// </summary>
        [NotMapped]
        public decimal ValorTotalEstoque => QuantidadeEstoque * PrecoCusto;

        /// <summary>
        /// Indica se o produto é de produção própria do estabelecimento
        /// (ex: padaria, confeitaria, rotisseria)
        /// </summary>
        [Display(Name = "Produção Própria")]
        public bool ProducaoPropria { get; set; } = false;


        /// <summary>
        /// Retorna uma representação string do produto
        /// </summary>
        public override string ToString()
        {
            return $"{Nome} ({Codigo})";
        }
    }
}
