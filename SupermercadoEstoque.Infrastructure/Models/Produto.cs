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
        [Required]
        [StringLength(200)]
        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// Código de barras ou código interno do produto
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Codigo { get; set; } = string.Empty;

        /// <summary>
        /// Descrição detalhada do produto
        /// </summary>
        [StringLength(1000)]
        public string? Descricao { get; set; }

        /// <summary>
        /// Unidade de medida (UN, KG, L, etc.)
        /// </summary>
        [Required]
        [StringLength(10)]
        public string UnidadeMedida { get; set; } = string.Empty;

        /// <summary>
        /// Quantidade atual em estoque
        /// </summary>
        public int QuantidadeEstoque { get; set; }

        /// <summary>
        /// Quantidade mínima em estoque (para alertas)
        /// </summary>
        public int EstoqueMinimo { get; set; }

        /// <summary>
        /// Preço de venda do produto
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecoVenda { get; set; }

        /// <summary>
        /// Preço de custo do produto
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecoCusto { get; set; }

        /// <summary>
        /// Indica se o produto está ativo no sistema
        /// </summary>
        public bool Ativo { get; set; } = true;

        /// <summary>
        /// Data e hora da criação do produto
        /// </summary>
        
        //public DateTime DataCriacao { get; set; } = DateTime.Now;

        /// <summary>
        /// Data e hora da última atualização
        /// </summary>
        public DateTime? DataUltimaAtualizacao { get; set; }

        /// <summary>
        /// Categoria do produto (propriedade faltante)
        /// </summary>
        [StringLength(100)]
        public string? Categoria { get; set; }

        /// <summary>
        /// Data de cadastro (propriedade faltante)
        /// </summary>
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
