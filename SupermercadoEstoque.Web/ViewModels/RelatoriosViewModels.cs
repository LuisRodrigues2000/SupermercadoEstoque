using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Infrastructure.Models.Enums;

namespace SupermercadoEstoque.Web.ViewModels
{
    // ================================
    // DASHBOARD - VISÃO GERAL
    // ================================
    public class DashboardEstoqueViewModel
    {
        // KPIs Principais
        public int TotalProdutos { get; set; }
        public int ProdutosAtivos { get; set; }
        public int ProdutosEstoqueBaixo { get; set; }
        public int ProdutosEstoqueZerado { get; set; }
        public int TotalItensEstoque { get; set; }

        // Valores Financeiros
        public decimal ValorTotalCusto { get; set; }
        public decimal ValorTotalVenda { get; set; }
        public decimal MargemPotencial => ValorTotalVenda - ValorTotalCusto;
        public decimal PercentualMargem => ValorTotalCusto > 0
            ? Math.Round((MargemPotencial / ValorTotalCusto) * 100, 2)
            : 0;

        // Movimentações (últimos 30 dias)
        public int TotalMovimentacoes { get; set; }
        public decimal TotalEntradas { get; set; }
        public decimal TotalSaidas { get; set; }
        public decimal TotalPerdas { get; set; }

        // Listas para gráficos
        public List<CategoriaResumoViewModel> PorCategoria { get; set; } = new();
        public List<MovimentacaoResumoViewModel> MovimentacoesRecentes { get; set; } = new();
        public List<ProdutoAlertaViewModel> ProdutosAlerta { get; set; } = new();

        public List<MovimentacaoPorDiaViewModel> MovimentacoesPorDia { get; set; } = new();
    }

    public class CategoriaResumoViewModel
    {
        public string Categoria { get; set; } = string.Empty;
        public int QuantidadeProdutos { get; set; }
        public int TotalEstoque { get; set; }
        public decimal ValorTotal { get; set; }
    }

    public class MovimentacaoResumoViewModel
    {
        public DateTime Data { get; set; }
        public string Produto { get; set; } = string.Empty;
        public TipoMovimentacao Tipo { get; set; }
        public decimal Quantidade { get; set; }
    }

    public class ProdutoAlertaViewModel
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int QuantidadeEstoque { get; set; }
        public int EstoqueMinimo { get; set; }
        public string UnidadeMedida { get; set; } = string.Empty;
        public string Status => QuantidadeEstoque <= 0 ? "Zerado" : "Baixo";
        public string StatusClass => QuantidadeEstoque <= 0 ? "danger" : "warning";
    }

    // ================================
    // RELATÓRIO DE VALOR DO ESTOQUE
    // ================================
    public class ValorEstoqueViewModel
    {
        public List<ProdutoValorViewModel> Produtos { get; set; } = new();
        public List<CategoriaValorViewModel> PorCategoria { get; set; } = new();

        // Totais Gerais
        public decimal ValorTotalCusto { get; set; }
        public decimal ValorTotalVenda { get; set; }
        public decimal MargemTotal => ValorTotalVenda - ValorTotalCusto;
        public int TotalItens { get; set; }
        public int TotalProdutos { get; set; }
    }

    public class ProdutoValorViewModel
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int QuantidadeEstoque { get; set; }
        public string UnidadeMedida { get; set; } = string.Empty;
        public decimal PrecoCusto { get; set; }
        public decimal PrecoVenda { get; set; }
        public decimal ValorTotalCusto => QuantidadeEstoque * PrecoCusto;
        public decimal ValorTotalVenda => QuantidadeEstoque * PrecoVenda;
        public decimal Margem => ValorTotalVenda - ValorTotalCusto;
        public decimal PercentualMargem => PrecoCusto > 0
            ? Math.Round(((PrecoVenda - PrecoCusto) / PrecoCusto) * 100, 2)
            : 0;
    }

    public class CategoriaValorViewModel
    {
        public string Categoria { get; set; } = string.Empty;
        public int QuantidadeProdutos { get; set; }
        public int TotalItens { get; set; }
        public decimal ValorCusto { get; set; }
        public decimal ValorVenda { get; set; }
        public decimal Margem => ValorVenda - ValorCusto;
        public decimal PercentualDoTotal { get; set; }
    }

    // ================================
    // RELATÓRIO DE MOVIMENTAÇÕES
    // ================================
    public class RelatorioMovimentacoesViewModel
    {
        // Filtros aplicados
        public DateTime DataInicio { get; set; }
        public DateTime DataFim { get; set; }
        public TipoMovimentacao? TipoFiltro { get; set; }
        public int? ProdutoIdFiltro { get; set; }
        public string? CategoriaFiltro { get; set; }

        // Dados
        public List<MovimentacaoDetalhadaViewModel> Movimentacoes { get; set; } = new();

        // Estatísticas
        public int TotalRegistros { get; set; }
        public decimal QuantidadeEntradas { get; set; }
        public decimal QuantidadeSaidas { get; set; }
        public decimal QuantidadeCorrecoes { get; set; }
        public decimal QuantidadePerdas { get; set; }
        public decimal ValorTotalEntradas { get; set; }
        public decimal ValorTotalSaidas { get; set; }

        // Agrupamentos
        public List<MovimentacaoPorDiaViewModel> PorDia { get; set; } = new();
        public List<MovimentacaoPorProdutoViewModel> PorProduto { get; set; } = new();
    }

    public class MovimentacaoDetalhadaViewModel
    {
        public int Id { get; set; }
        public DateTime DataMovimentacao { get; set; }
        public string ProdutoCodigo { get; set; } = string.Empty;
        public string ProdutoNome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public TipoMovimentacao Tipo { get; set; }
        public decimal Quantidade { get; set; }
        public string UnidadeMedida { get; set; } = string.Empty;
        public decimal PrecoUnitario { get; set; }
        public decimal ValorTotal => Quantidade * PrecoUnitario;
        public string Motivo { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string Usuario { get; set; } = string.Empty;
        public int EstoqueAnterior { get; set; }
        public int EstoqueAtual { get; set; }
    }

    public class MovimentacaoPorDiaViewModel
    {
        public DateTime Data { get; set; }
        public int TotalMovimentacoes { get; set; }
        public decimal Entradas { get; set; }
        public decimal Saidas { get; set; }
        public decimal Perdas { get; set; }
    }

    public class MovimentacaoPorProdutoViewModel
    {
        public int ProdutoId { get; set; }
        public string ProdutoNome { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public int TotalMovimentacoes { get; set; }
        public decimal TotalEntradas { get; set; }
        public decimal TotalSaidas { get; set; }
    }

    // ================================
    // CURVA ABC
    // ================================
    public class CurvaABCViewModel
    {
        public List<ProdutoCurvaABCViewModel> Produtos { get; set; } = new();

        // Resumo por Classificação
        public ResumoClassificacaoViewModel ClasseA { get; set; } = new();
        public ResumoClassificacaoViewModel ClasseB { get; set; } = new();
        public ResumoClassificacaoViewModel ClasseC { get; set; } = new();

        public decimal ValorTotalEstoque { get; set; }
        public int TotalProdutos { get; set; }
    }

    public class ProdutoCurvaABCViewModel
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int QuantidadeEstoque { get; set; }
        public decimal PrecoCusto { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal PercentualIndividual { get; set; }
        public decimal PercentualAcumulado { get; set; }
        public string Classificacao { get; set; } = string.Empty; // A, B ou C
        public string ClassificacaoClass => Classificacao switch
        {
            "A" => "success",
            "B" => "warning",
            "C" => "secondary",
            _ => "light"
        };
    }

    public class ResumoClassificacaoViewModel
    {
        public string Classe { get; set; } = string.Empty;
        public int QuantidadeProdutos { get; set; }
        public decimal PercentualProdutos { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal PercentualValor { get; set; }
    }

    // ================================
    // PRODUTOS SEM MOVIMENTAÇÃO
    // ================================
    public class ProdutosSemMovimentacaoViewModel
    {
        public int DiasAnalise { get; set; }
        public DateTime DataCorte { get; set; }
        public List<ProdutoParadoViewModel> Produtos { get; set; } = new();

        public int TotalProdutosParados { get; set; }
        public decimal ValorTotalParado { get; set; }
    }

    public class ProdutoParadoViewModel
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int QuantidadeEstoque { get; set; }
        public string UnidadeMedida { get; set; } = string.Empty;
        public decimal PrecoCusto { get; set; }
        public decimal PrecoVenda { get; set; }
        public decimal ValorParado => QuantidadeEstoque * PrecoCusto;
        public DateTime? UltimaMovimentacao { get; set; }
        public int DiasParado { get; set; }
    }

    // ================================
    // HISTÓRICO POR PRODUTO
    // ================================
    public class HistoricoProdutoViewModel
    {
        public int ProdutoId { get; set; }
        public string ProdutoCodigo { get; set; } = string.Empty;
        public string ProdutoNome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int EstoqueAtual { get; set; }
        public string UnidadeMedida { get; set; } = string.Empty;

        public DateTime DataInicio { get; set; }
        public DateTime DataFim { get; set; }

        public List<MovimentacaoDetalhadaViewModel> Movimentacoes { get; set; } = new();

        // Estatísticas do período
        public decimal TotalEntradas { get; set; }
        public decimal TotalSaidas { get; set; }
        public decimal TotalPerdas { get; set; }
        public decimal TotalCorrecoes { get; set; }
        public decimal SaldoPeriodo => TotalEntradas - TotalSaidas - TotalPerdas + TotalCorrecoes;
    }

}
