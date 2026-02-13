using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SupermercadoEstoque.Infrastructure.Models.Enums;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Representa uma movimentação de estoque de um produto
    /// </summary>
    [Table("MovimentacoesEstoque")]
    public class MovimentacaoEstoque
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProdutoId { get; set; }

        [ForeignKey("ProdutoId")]
        public virtual Produto Produto { get; set; } = null!;

        /// <summary>
        /// Tipo de movimentação (usa o Enum TipoMovimentacao)
        /// </summary>
        [Required]
        public TipoMovimentacao TipoMovimentacao { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Quantidade deve ser maior que zero")]
        [Column(TypeName = "decimal(18,3)")]
        public decimal Quantidade { get; set; }

        [Required]
        [StringLength(500, ErrorMessage = "Motivo não pode exceder 500 caracteres")]
        public string Motivo { get; set; } = string.Empty;

        [Required]
        public DateTime DataMovimentacao { get; set; }

        [Required]
        [StringLength(100)]
        public string UsuarioResponsavel { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? PrecoUnitario { get; set; }

        [StringLength(500)]
        public string? Observacoes { get; set; }

        [StringLength(50)]
        public string? NumeroDocumento { get; set; }

        [Required]
        public int EstoqueAnterior { get; set; }

        [Required]
        public int EstoqueAtual { get; set; }

        // ================================
        // PROPRIEDADES CALCULADAS
        // ================================

        [NotMapped]
        public bool IsEntrada => TipoMovimentacao == TipoMovimentacao.Entrada;

        [NotMapped]
        public bool IsSaida => TipoMovimentacao == TipoMovimentacao.Saida;

        [NotMapped]
        public bool IsCorrecao => TipoMovimentacao == TipoMovimentacao.Correcao;

        [NotMapped]
        public bool IsPerda => TipoMovimentacao == TipoMovimentacao.Perda;

        [NotMapped]
        public string TipoMovimentacaoTexto => TipoMovimentacao switch
        {
            TipoMovimentacao.Entrada => "Entrada",
            TipoMovimentacao.Saida => "Saída",
            TipoMovimentacao.Correcao => "Correção",
            TipoMovimentacao.Perda => "Perda",
            _ => "Desconhecido"
        };

        /// <summary>
        /// Indica se a movimentação AUMENTA o estoque
        /// </summary>
        [NotMapped]
        public bool AumentaEstoque => TipoMovimentacao == TipoMovimentacao.Entrada;

        /// <summary>
        /// Indica se a movimentação DIMINUI o estoque
        /// </summary>
        [NotMapped]
        public bool DiminuiEstoque => TipoMovimentacao == TipoMovimentacao.Saida ||
                                       TipoMovimentacao == TipoMovimentacao.Perda;

        [NotMapped]
        public decimal? ValorTotal => PrecoUnitario.HasValue ? Quantidade * PrecoUnitario.Value : null;

        public override string ToString()
        {
            return $"{TipoMovimentacaoTexto}: {Quantidade} {Produto?.UnidadeMedida} - {Produto?.Nome}";
        }

        /// <summary>
        /// ID do usuário que realizou a movimentação
        /// </summary>
        public int? UsuarioId { get; set; }

        /// <summary>
        /// Usuário que realizou a movimentação
        /// </summary>
        [ForeignKey("UsuarioId")]
        public virtual Usuario? Usuario { get; set; }

    }
}
