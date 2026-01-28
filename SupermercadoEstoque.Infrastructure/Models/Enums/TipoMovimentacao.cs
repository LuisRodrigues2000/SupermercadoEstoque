using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace SupermercadoEstoque.Infrastructure.Models.Enums
{
    /// <summary>
    /// Tipos de movimentação de estoque
    /// </summary>
    public enum TipoMovimentacao
    {
        /// <summary>
        /// Entrada de produtos (compra, devolução de cliente, etc.)
        /// Efeito: AUMENTA o estoque
        /// </summary>
        [Display(Name = "Entrada")]
        Entrada = 0,

        /// <summary>
        /// Saída de produtos (venda, transferência, etc.)
        /// Efeito: DIMINUI o estoque
        /// </summary>
        [Display(Name = "Saída")]
        Saida = 1,

        /// <summary>
        /// Correção/Ajuste de inventário
        /// Efeito: Pode AUMENTAR ou DIMINUIR (diferença do inventário)
        /// </summary>
        [Display(Name = "Correção")]
        Correcao = 2,

        /// <summary>
        /// Perda de produtos (vencido, danificado, furto, etc.)
        /// Efeito: DIMINUI o estoque
        /// </summary>
        [Display(Name = "Perda")]
        Perda = 3
    }
}
