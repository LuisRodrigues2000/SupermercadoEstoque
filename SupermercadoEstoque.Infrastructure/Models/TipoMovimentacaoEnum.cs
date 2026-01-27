using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace SupermercadoEstoque.Infrastructure.Models
{
    /// <summary>
    /// Tipos de movimentação de estoque do sistema
    /// Define como a quantidade afeta o estoque do produto
    /// </summary>
    public enum TipoMovimentacao
    {
        /// <summary>
        /// Entrada de produtos no estoque
        /// Exemplos: Compra de fornecedor, Devolução de cliente, Bonificação
        /// Efeito: AUMENTA o estoque
        /// </summary>
        [Display(Name = "Entrada")]
        Entrada = 0,

        /// <summary>
        /// Saída de produtos do estoque
        /// Exemplos: Venda, Transferência para outra loja
        /// Efeito: DIMINUI o estoque
        /// </summary>
        [Display(Name = "Saída")]
        Saida = 1,

        /// <summary>
        /// Correção/Ajuste de inventário
        /// Exemplos: Acerto após contagem física, Correção de erro de lançamento
        /// Efeito: Pode AUMENTAR ou DIMINUIR (quantidade negativa = diminui)
        /// </summary>
        [Display(Name = "Correção de Inventário")]
        Correcao = 2,

        /// <summary>
        /// Perda de produtos
        /// Exemplos: Produto vencido, Danificado, Furto, Quebra
        /// Efeito: DIMINUI o estoque
        /// </summary>
        [Display(Name = "Perda")]
        Perda = 4
    }

    /// <summary>
    /// Classe auxiliar com métodos de extensão para TipoMovimentacao
    /// </summary>
    public static class TipoMovimentacaoExtensions
    {
        /// <summary>
        /// Retorna se o tipo de movimentação AUMENTA o estoque
        /// </summary>
        public static bool AumentaEstoque(this TipoMovimentacao tipo)
        {
            return tipo == TipoMovimentacao.Entrada;
        }

        /// <summary>
        /// Retorna se o tipo de movimentação DIMINUI o estoque
        /// </summary>
        public static bool DiminuiEstoque(this TipoMovimentacao tipo)
        {
            return tipo == TipoMovimentacao.Saida || tipo == TipoMovimentacao.Perda;
        }

        /// <summary>
        /// Retorna a cor CSS associada ao tipo (para badges)
        /// </summary>
        public static string GetCorBadge(this TipoMovimentacao tipo)
        {
            return tipo switch
            {
                TipoMovimentacao.Entrada => "success",
                TipoMovimentacao.Saida => "danger",
                TipoMovimentacao.Correcao => "warning",
                TipoMovimentacao.Perda => "dark",
                _ => "secondary"
            };
        }

        /// <summary>
        /// Retorna o ícone Bootstrap Icons associado ao tipo
        /// </summary>
        public static string GetIcone(this TipoMovimentacao tipo)
        {
            return tipo switch
            {
                TipoMovimentacao.Entrada => "bi-arrow-up-circle",
                TipoMovimentacao.Saida => "bi-arrow-down-circle",
                TipoMovimentacao.Correcao => "bi-pencil-square",
                TipoMovimentacao.Perda => "bi-trash",
                _ => "bi-question-circle"
            };
        }
    }
}
