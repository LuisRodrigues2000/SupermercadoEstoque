using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SupermercadoEstoque.Web.ViewModels
{
    /// <summary>
    /// ViewModel para criação de nova movimentação de estoque
    /// Encapsula os dados do formulário com validações específicas
    /// </summary>
    public class MovimentacaoEstoqueViewModel
    {
        /// <summary>
        /// ID do produto selecionado
        /// </summary>
        [Required(ErrorMessage = "Selecione um produto")]
        [Display(Name = "Produto")]
        public int ProdutoId { get; set; }

        /// <summary>
        /// Tipo da movimentação (Entrada, Saída, Correção, Perda)
        /// </summary>
        [Required(ErrorMessage = "Selecione o tipo de movimentação")]
        [Display(Name = "Tipo de Movimentação")]
        public int TipoMovimentacao { get; set; }

        /// <summary>
        /// Quantidade a ser movimentada (sempre positiva no formulário)
        /// </summary>
        [Required(ErrorMessage = "Informe a quantidade")]
        [Range(0.001, double.MaxValue, ErrorMessage = "Quantidade deve ser maior que zero")]
        [Display(Name = "Quantidade")]
        public decimal Quantidade { get; set; }

        /// <summary>
        /// Motivo/Descrição da movimentação
        /// </summary>
        [Required(ErrorMessage = "Informe o motivo da movimentação")]
        [StringLength(500, ErrorMessage = "Motivo não pode exceder 500 caracteres")]
        [Display(Name = "Motivo")]
        public string Motivo { get; set; } = string.Empty;

        /// <summary>
        /// Observações adicionais (opcional)
        /// </summary>
        [StringLength(500, ErrorMessage = "Observações não podem exceder 500 caracteres")]
        [Display(Name = "Observações")]
        public string? Observacoes { get; set; }

        /// <summary>
        /// Número do documento relacionado (NF, cupom, etc.)
        /// </summary>
        [StringLength(50, ErrorMessage = "Número do documento não pode exceder 50 caracteres")]
        [Display(Name = "Nº Documento")]
        public string? NumeroDocumento { get; set; }

        /// <summary>
        /// Preço unitário (opcional, para cálculo de valor total)
        /// </summary>
        [Range(0, double.MaxValue, ErrorMessage = "Preço deve ser maior ou igual a zero")]
        [Display(Name = "Preço Unitário")]
        public decimal? PrecoUnitario { get; set; }

        // ================================
        // PROPRIEDADES PARA O FORMULÁRIO
        // ================================

        /// <summary>
        /// Lista de produtos para o dropdown
        /// </summary>
        public SelectList? Produtos { get; set; }

        /// <summary>
        /// Lista de tipos de movimentação para o dropdown
        /// </summary>
        public SelectList? TiposMovimentacao { get; set; }

        // ================================
        // PROPRIEDADES DE EXIBIÇÃO (preenchidas pelo controller)
        // ================================

        /// <summary>
        /// Nome do produto selecionado (para exibição)
        /// </summary>
        public string? ProdutoNome { get; set; }

        /// <summary>
        /// Estoque atual do produto selecionado
        /// </summary>
        public int EstoqueAtualProduto { get; set; }

        /// <summary>
        /// Unidade de medida do produto
        /// </summary>
        public string? UnidadeMedida { get; set; }

        /// <summary>
        /// Direção da correção: "adicionar" ou "remover"
        /// Usado apenas quando TipoMovimentacao = Correção
        /// </summary>
        public string? DirecaoCorrecao { get; set; }
    }
}
