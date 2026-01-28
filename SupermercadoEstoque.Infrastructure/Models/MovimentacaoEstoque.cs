using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Representa uma movimentação de estoque (entrada ou saída) de um produto
    /// </summary>
    [Table("MovimentacoesEstoque")]
    public class MovimentacaoEstoque
    {
        /// <summary>
        /// Identificador único da movimentação
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// ID do produto relacionado à movimentação
        /// </summary>
        [Required]
        public int ProdutoId { get; set; }

        /// <summary>
        /// Produto relacionado à movimentação
        /// </summary>
        [ForeignKey("ProdutoId")]
        public virtual Produto Produto { get; set; } = null!;

        /// <summary>
        /// Tipo de movimentação: 0 = Entrada, 1 = Saída
        /// </summary>
        [Required]
        public int TipoMovimentacao { get; set; }

        /// <summary>
        /// Quantidade movimentada (sempre positiva)
        /// </summary>
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Quantidade deve ser maior que zero")]
        [Column(TypeName = "decimal(18,3)")]
        public decimal Quantidade { get; set; }

        /// <summary>
        /// Motivo ou observação da movimentação
        /// </summary>
        [Required]
        [StringLength(500, ErrorMessage = "Motivo não pode exceder 500 caracteres")]
        public string Motivo { get; set; } = string.Empty;

        /// <summary>
        /// Data e hora da movimentação
        /// </summary>
        [Required]
        public DateTime DataMovimentacao { get; set; }

        /// <summary>
        /// Usuário responsável pela movimentação
        /// </summary>
        [Required]
        [StringLength(100)]
        public string UsuarioResponsavel { get; set; } = string.Empty;

        // ================================
        // PROPRIEDADES FALTANTES DOS ERROS
        // ================================

        /// <summary>
        /// Preço unitário da movimentação
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal? PrecoUnitario { get; set; }

        /// <summary>
        /// Observações adicionais
        /// </summary>
        [StringLength(500)]
        public string? Observacoes { get; set; }

        /// <summary>
        /// Número do documento relacionado
        /// </summary>
        [StringLength(50)]
        public string? NumeroDocumento { get; set; }

        // ================================
        // CAMPOS DE HISTÓRICO DE ESTOQUE
        // ================================

        /// <summary>
        /// Quantidade em estoque ANTES da movimentação
        /// </summary>
        [Required]
        public int EstoqueAnterior { get; set; }

        /// <summary>
        /// Quantidade em estoque APÓS a movimentação
        /// </summary>
        [Required]
        public int EstoqueAtual { get; set; }

        // ================================
        // PROPRIEDADES CALCULADAS
        // ================================

        /// <summary>
        /// Indica se é uma entrada de estoque
        /// </summary>
        [NotMapped]
        public bool IsEntrada => TipoMovimentacao == 0;

        /// <summary>
        /// Indica se é uma saída de estoque
        /// </summary>
        [NotMapped]
        public bool IsSaida => TipoMovimentacao == 1;

        /// <summary>
        /// Retorna o tipo de movimentação como string
        /// </summary>
        [NotMapped]
        public string TipoMovimentacaoTexto => TipoMovimentacao == 0 ? "Entrada" : "Saída";

        /// <summary>
        /// Valor total da movimentação
        /// </summary>
        [NotMapped]
        public decimal? ValorTotal => PrecoUnitario.HasValue ? Quantidade * PrecoUnitario.Value : null;

        /// <summary>
        /// Retorna uma representação string da movimentação
        /// </summary>
        public override string ToString()
        {
            return $"{TipoMovimentacaoTexto}: {Quantidade} {Produto?.UnidadeMedida} - {Produto?.Nome}";
        }
    }

    /// <summary>
    /// Enum para tipos de movimentação de estoque
    /// </summary>
    public enum TipoMovimentacaoEnum
    {
        /// <summary>
        /// Entrada de produtos no estoque
        /// </summary>
        Entrada = 0,

        /// <summary>
        /// Saída de produtos do estoque
        /// </summary>
        Saida = 1
    }
}
