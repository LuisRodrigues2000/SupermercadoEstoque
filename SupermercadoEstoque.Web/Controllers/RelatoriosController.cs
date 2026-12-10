using SupermercadoEstoque.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models.Enums;
using SupermercadoEstoque.Web.Filters;
using SupermercadoEstoque.Web.ViewModels;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller responsável pelos relatórios gerenciais do sistema
    /// Fornece visões analíticas do estoque para tomada de decisão
    /// </summary>
    // NUC-03: telas que ainda expõem custos exigem concessões adicionais.
    // A NUC-04 separará a apresentação e as projeções financeiras.
    [Authorize]
    public class RelatoriosController : Controller
    {
        private readonly SupermercadoEstoqueDbContext _context;

        public RelatoriosController(SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        // ================================
        // GET: Relatorios - Página Principal (Dashboard)
        // ================================
        /// <summary>
        /// Dashboard com visão geral do estoque e KPIs principais
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Estoque)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Movimentacoes)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Financeiro)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        [AutorizaPermissao(CodigosPermissao.Dashboard.IndicadoresFinanceiros)]
        public async Task<IActionResult> Index()
        {
            var hoje = DateTime.Today;
            var ultimos30Dias = hoje.AddDays(-30);

            // Buscar dados de produtos
            var produtos = await _context.Produtos
                .Where(p => p.Ativo)
                .ToListAsync();

            // Buscar movimentações dos últimos 30 dias (APENAS ATÉ HOJE)
            var movimentacoes = await _context.MovimentacoesEstoque
                .Include(m => m.Produto)
                .Where(m => m.DataMovimentacao >= ultimos30Dias && m.DataMovimentacao <= hoje.AddDays(1).AddTicks(-1)) // Filtro adicionado
                .OrderByDescending(m => m.DataMovimentacao)
                .ToListAsync();

            var viewModel = new DashboardEstoqueViewModel
            {
                // KPIs de Produtos
                TotalProdutos = produtos.Count,
                ProdutosAtivos = produtos.Count(p => p.QuantidadeEstoque > 0),
                ProdutosEstoqueBaixo = produtos.Count(p => p.QuantidadeEstoque > 0 && p.QuantidadeEstoque <= p.EstoqueMinimo),
                ProdutosEstoqueZerado = produtos.Count(p => p.QuantidadeEstoque <= 0),
                TotalItensEstoque = produtos.Sum(p => p.QuantidadeEstoque),

                // Valores Financeiros
                ValorTotalCusto = produtos.Sum(p => p.QuantidadeEstoque * p.PrecoCusto),
                ValorTotalVenda = produtos.Sum(p => p.QuantidadeEstoque * p.PrecoVenda),

                // Movimentações
                TotalMovimentacoes = movimentacoes.Count,
                TotalEntradas = movimentacoes.Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada).Sum(m => m.Quantidade),
                TotalSaidas = movimentacoes.Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida).Sum(m => m.Quantidade),
                TotalPerdas = movimentacoes.Where(m => m.TipoMovimentacao == TipoMovimentacao.Perda).Sum(m => m.Quantidade),

                // Por Categoria
                PorCategoria = produtos
                    .GroupBy(p => p.Categoria)
                    .Select(g => new CategoriaResumoViewModel
                    {
                        Categoria = g.Key,
                        QuantidadeProdutos = g.Count(),
                        TotalEstoque = g.Sum(p => p.QuantidadeEstoque),
                        ValorTotal = g.Sum(p => p.QuantidadeEstoque * p.PrecoCusto)
                    })
                    .OrderByDescending(c => c.ValorTotal)
                    .ToList(),

                // Movimentações Recentes (últimas 10)
                MovimentacoesRecentes = movimentacoes
                    .Take(10)
                    .Select(m => new MovimentacaoResumoViewModel
                    {
                        Data = m.DataMovimentacao,
                        Produto = m.Produto?.Nome ?? "N/A",
                        Tipo = m.TipoMovimentacao,
                        Quantidade = m.Quantidade
                    })
                    .ToList(),

                // Produtos em Alerta
                ProdutosAlerta = produtos
                    .Where(p => p.QuantidadeEstoque <= p.EstoqueMinimo)
                    .OrderBy(p => p.QuantidadeEstoque)
                    .Take(10)
                    .Select(p => new ProdutoAlertaViewModel
                    {
                        Id = p.Id,
                        Codigo = p.Codigo,
                        Nome = p.Nome,
                        Categoria = p.Categoria,
                        QuantidadeEstoque = p.QuantidadeEstoque,
                        EstoqueMinimo = p.EstoqueMinimo,
                        UnidadeMedida = p.UnidadeMedida
                    })
                    .ToList(),

                // Movimentações por Dia (para o gráfico)
                MovimentacoesPorDia = movimentacoes
                    .GroupBy(m => m.DataMovimentacao.Date)
                    .Select(g => new MovimentacaoPorDiaViewModel
                    {
                        Data = g.Key,
                        TotalMovimentacoes = g.Count(),
                        Entradas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada).Sum(m => m.Quantidade),
                        Saidas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida).Sum(m => m.Quantidade),
                        Perdas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Perda).Sum(m => m.Quantidade)
                    })
                    .OrderBy(d => d.Data)
                    .ToList()
            };

            return View(viewModel);
        }


        // ================================
        // GET: Relatorios/EstoqueCritico
        // ================================
        /// <summary>
        /// Relatório de produtos com estoque baixo ou zerado
        /// Essencial para planejamento de compras
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Estoque)]
        public async Task<IActionResult> EstoqueCritico(string? categoria, string? status)
        {
            var query = _context.Produtos
                .Where(p => p.Ativo && p.QuantidadeEstoque <= p.EstoqueMinimo)
                .AsQueryable();

            // Filtro por categoria
            if (!string.IsNullOrWhiteSpace(categoria))
            {
                query = query.Where(p => p.Categoria == categoria);
            }

            // Filtro por status
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = status.ToLower() switch
                {
                    "zerado" => query.Where(p => p.QuantidadeEstoque <= 0),
                    "baixo" => query.Where(p => p.QuantidadeEstoque > 0),
                    _ => query
                };
            }

            var produtos = await query
                .OrderBy(p => p.QuantidadeEstoque)
                .ThenBy(p => p.Nome)
                .Select(p => new ProdutoAlertaViewModel
                {
                    Id = p.Id,
                    Codigo = p.Codigo,
                    Nome = p.Nome,
                    Categoria = p.Categoria,
                    QuantidadeEstoque = p.QuantidadeEstoque,
                    EstoqueMinimo = p.EstoqueMinimo,
                    UnidadeMedida = p.UnidadeMedida
                })
                .ToListAsync();

            // Categorias para filtro
            ViewBag.Categorias = await _context.Produtos
                .Where(p => p.Ativo)
                .Select(p => p.Categoria)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.CategoriaFiltro = categoria;
            ViewBag.StatusFiltro = status;
            ViewBag.TotalZerados = produtos.Count(p => p.QuantidadeEstoque <= 0);
            ViewBag.TotalBaixos = produtos.Count(p => p.QuantidadeEstoque > 0);

            return View(produtos);
        }

        // ================================
        // GET: Relatorios/ValorEstoque
        // ================================
        /// <summary>
        /// Relatório de valoração do estoque
        /// Usado para contabilidade e análise financeira
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Estoque)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Financeiro)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> ValorEstoque(string? categoria, string? ordenacao)
        {
            var query = _context.Produtos
                .Where(p => p.Ativo)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(categoria))
            {
                query = query.Where(p => p.Categoria == categoria);
            }

            var produtos = await query.ToListAsync();

            // Criar ViewModel com produtos
            var produtosViewModel = produtos.Select(p => new ProdutoValorViewModel
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nome = p.Nome,
                Categoria = p.Categoria,
                QuantidadeEstoque = p.QuantidadeEstoque,
                UnidadeMedida = p.UnidadeMedida,
                PrecoCusto = p.PrecoCusto,
                PrecoVenda = p.PrecoVenda
            }).ToList();

            // Ordenação
            produtosViewModel = ordenacao?.ToLower() switch
            {
                "valor_desc" => produtosViewModel.OrderByDescending(p => p.ValorTotalCusto).ToList(),
                "valor_asc" => produtosViewModel.OrderBy(p => p.ValorTotalCusto).ToList(),
                "margem_desc" => produtosViewModel.OrderByDescending(p => p.PercentualMargem).ToList(),
                "margem_asc" => produtosViewModel.OrderBy(p => p.PercentualMargem).ToList(),
                "nome" => produtosViewModel.OrderBy(p => p.Nome).ToList(),
                _ => produtosViewModel.OrderByDescending(p => p.ValorTotalCusto).ToList()
            };

            // Agrupamento por categoria
            var porCategoria = produtos
                .GroupBy(p => p.Categoria)
                .Select(g => new CategoriaValorViewModel
                {
                    Categoria = g.Key,
                    QuantidadeProdutos = g.Count(),
                    TotalItens = g.Sum(p => p.QuantidadeEstoque),
                    ValorCusto = g.Sum(p => p.QuantidadeEstoque * p.PrecoCusto),
                    ValorVenda = g.Sum(p => p.QuantidadeEstoque * p.PrecoVenda)
                })
                .OrderByDescending(c => c.ValorCusto)
                .ToList();

            var valorTotal = porCategoria.Sum(c => c.ValorCusto);
            foreach (var cat in porCategoria)
            {
                cat.PercentualDoTotal = valorTotal > 0
                    ? Math.Round((cat.ValorCusto / valorTotal) * 100, 2)
                    : 0;
            }

            var viewModel = new ValorEstoqueViewModel
            {
                Produtos = produtosViewModel,
                PorCategoria = porCategoria,
                ValorTotalCusto = produtos.Sum(p => p.QuantidadeEstoque * p.PrecoCusto),
                ValorTotalVenda = produtos.Sum(p => p.QuantidadeEstoque * p.PrecoVenda),
                TotalItens = produtos.Sum(p => p.QuantidadeEstoque),
                TotalProdutos = produtos.Count
            };

            // Filtros para a View
            ViewBag.Categorias = await _context.Produtos
                .Where(p => p.Ativo)
                .Select(p => p.Categoria)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.CategoriaFiltro = categoria;
            ViewBag.OrdenacaoAtual = ordenacao ?? "valor_desc";

            return View(viewModel);
        }

        // ================================
        // GET: Relatorios/Movimentacoes
        // ================================
        /// <summary>
        /// Relatório detalhado de movimentações por período
        /// Essencial para auditoria e controle
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Movimentacoes)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Financeiro)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> Movimentacoes(
            DateTime? dataInicio,
            DateTime? dataFim,
            TipoMovimentacao? tipo,
            int? produtoId,
            string? categoria)
        {
            // Padrão: últimos 30 dias
            dataInicio ??= DateTime.Today.AddDays(-30);
            dataFim ??= DateTime.Today;

            var query = _context.MovimentacoesEstoque
                .Include(m => m.Produto)
                .Where(m => m.DataMovimentacao >= dataInicio.Value.Date &&
                           m.DataMovimentacao <= dataFim.Value.Date.AddDays(1).AddTicks(-1))
                .AsQueryable();

            // Aplicar filtros
            if (tipo.HasValue)
            {
                query = query.Where(m => m.TipoMovimentacao == tipo.Value);
            }

            if (produtoId.HasValue && produtoId > 0)
            {
                query = query.Where(m => m.ProdutoId == produtoId.Value);
            }

            if (!string.IsNullOrWhiteSpace(categoria))
            {
                query = query.Where(m => m.Produto!.Categoria == categoria);
            }

            var movimentacoes = await query
                .OrderByDescending(m => m.DataMovimentacao)
                .ToListAsync();

            // Criar ViewModel
            var movimentacoesViewModel = movimentacoes.Select(m => new MovimentacaoDetalhadaViewModel
            {
                Id = m.Id,
                DataMovimentacao = m.DataMovimentacao,
                ProdutoCodigo = m.Produto?.Codigo ?? "N/A",
                ProdutoNome = m.Produto?.Nome ?? "N/A",
                Categoria = m.Produto?.Categoria ?? "N/A",
                Tipo = m.TipoMovimentacao,
                Quantidade = m.Quantidade,
                UnidadeMedida = m.Produto?.UnidadeMedida ?? "UN",
                PrecoUnitario = m.PrecoUnitario ?? 0,
                Motivo = m.Motivo,
                NumeroDocumento = m.NumeroDocumento,
                Usuario = m.UsuarioResponsavel,
                EstoqueAnterior = m.EstoqueAnterior,
                EstoqueAtual = m.EstoqueAtual
            }).ToList();

            // Agrupamento por dia
            var porDia = movimentacoes
                .GroupBy(m => m.DataMovimentacao.Date)
                .Select(g => new MovimentacaoPorDiaViewModel
                {
                    Data = g.Key,
                    TotalMovimentacoes = g.Count(),
                    Entradas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada).Sum(m => m.Quantidade),
                    Saidas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida).Sum(m => m.Quantidade),
                    Perdas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Perda).Sum(m => m.Quantidade)
                })
                .OrderByDescending(d => d.Data)
                .ToList();

            // Agrupamento por produto (top 10)
            var porProduto = movimentacoes
                .GroupBy(m => new { m.ProdutoId, m.Produto?.Nome, m.Produto?.Codigo })
                .Select(g => new MovimentacaoPorProdutoViewModel
                {
                    ProdutoId = g.Key.ProdutoId,
                    ProdutoNome = g.Key.Nome ?? "N/A",
                    Codigo = g.Key.Codigo ?? "N/A",
                    TotalMovimentacoes = g.Count(),
                    TotalEntradas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada).Sum(m => m.Quantidade),
                    TotalSaidas = g.Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida).Sum(m => m.Quantidade)
                })
                .OrderByDescending(p => p.TotalMovimentacoes)
                .Take(10)
                .ToList();

            var viewModel = new RelatorioMovimentacoesViewModel
            {
                DataInicio = dataInicio.Value,
                DataFim = dataFim.Value,
                TipoFiltro = tipo,
                ProdutoIdFiltro = produtoId,
                CategoriaFiltro = categoria,
                Movimentacoes = movimentacoesViewModel,
                TotalRegistros = movimentacoes.Count,
                QuantidadeEntradas = movimentacoes
                    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada)
                    .Sum(m => (decimal)m.Quantidade),
                QuantidadeSaidas = movimentacoes
                    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida)
                    .Sum(m => (decimal)m.Quantidade),
                QuantidadeCorrecoes = movimentacoes
                    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Correcao)
                    .Sum(m => (decimal)m.Quantidade),
                QuantidadePerdas = movimentacoes
                    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Perda)
                    .Sum(m => (decimal)m.Quantidade),
                ValorTotalEntradas = movimentacoes
                    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada)
                    .Sum(m => (decimal)(m.Quantidade * m.PrecoUnitario)),
                ValorTotalSaidas = movimentacoes
                    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida)
                    .Sum(m => (decimal)(m.Quantidade * m.PrecoUnitario)),
                PorDia = porDia,
                PorProduto = porProduto
            };

            // Dados para filtros
            ViewBag.Produtos = new SelectList(
                await _context.Produtos.Where(p => p.Ativo).OrderBy(p => p.Nome).ToListAsync(),
                "Id", "Nome", produtoId);

            ViewBag.Categorias = await _context.Produtos
                .Where(p => p.Ativo)
                .Select(p => p.Categoria)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return View(viewModel);
        }

        // ================================
        // GET: Relatorios/CurvaABC
        // ================================
        /// <summary>
        /// Análise de Curva ABC - Classificação por valor de estoque
        /// Ferramenta estratégica para gestão de estoque
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Estoque)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Financeiro)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> CurvaABC()
        {
            var produtos = await _context.Produtos
                .Where(p => p.Ativo && p.QuantidadeEstoque > 0)
                .OrderByDescending(p => p.QuantidadeEstoque * p.PrecoCusto)
                .ToListAsync();

            var valorTotal = produtos.Sum(p => p.QuantidadeEstoque * p.PrecoCusto);

            // Calcular percentuais e classificação
            decimal percentualAcumulado = 0;
            var produtosABC = new List<ProdutoCurvaABCViewModel>();

            foreach (var p in produtos)
            {
                var valorProduto = p.QuantidadeEstoque * p.PrecoCusto;
                var percentualIndividual = valorTotal > 0
                    ? Math.Round((valorProduto / valorTotal) * 100, 4)
                    : 0;

                percentualAcumulado += percentualIndividual;

                // Classificação ABC
                // A: até 80% do valor (geralmente 20% dos itens)
                // B: de 80% a 95% do valor (geralmente 30% dos itens)
                // C: de 95% a 100% do valor (geralmente 50% dos itens)
                string classificacao = percentualAcumulado <= 80 ? "A" :
                                       percentualAcumulado <= 95 ? "B" : "C";

                produtosABC.Add(new ProdutoCurvaABCViewModel
                {
                    Id = p.Id,
                    Codigo = p.Codigo,
                    Nome = p.Nome,
                    Categoria = p.Categoria,
                    QuantidadeEstoque = p.QuantidadeEstoque,
                    PrecoCusto = p.PrecoCusto,
                    ValorTotal = valorProduto,
                    PercentualIndividual = percentualIndividual,
                    PercentualAcumulado = Math.Round(percentualAcumulado, 2),
                    Classificacao = classificacao
                });
            }

            // Resumo por classe
            var classeA = produtosABC.Where(p => p.Classificacao == "A").ToList();
            var classeB = produtosABC.Where(p => p.Classificacao == "B").ToList();
            var classeC = produtosABC.Where(p => p.Classificacao == "C").ToList();

            var viewModel = new CurvaABCViewModel
            {
                Produtos = produtosABC,
                ValorTotalEstoque = valorTotal,
                TotalProdutos = produtos.Count,
                ClasseA = new ResumoClassificacaoViewModel
                {
                    Classe = "A",
                    QuantidadeProdutos = classeA.Count,
                    PercentualProdutos = produtos.Count > 0 ? Math.Round((decimal)classeA.Count / produtos.Count * 100, 1) : 0,
                    ValorTotal = classeA.Sum(p => p.ValorTotal),
                    PercentualValor = valorTotal > 0 ? Math.Round(classeA.Sum(p => p.ValorTotal) / valorTotal * 100, 1) : 0
                },
                ClasseB = new ResumoClassificacaoViewModel
                {
                    Classe = "B",
                    QuantidadeProdutos = classeB.Count,
                    PercentualProdutos = produtos.Count > 0 ? Math.Round((decimal)classeB.Count / produtos.Count * 100, 1) : 0,
                    ValorTotal = classeB.Sum(p => p.ValorTotal),
                    PercentualValor = valorTotal > 0 ? Math.Round(classeB.Sum(p => p.ValorTotal) / valorTotal * 100, 1) : 0
                },
                ClasseC = new ResumoClassificacaoViewModel
                {
                    Classe = "C",
                    QuantidadeProdutos = classeC.Count,
                    PercentualProdutos = produtos.Count > 0 ? Math.Round((decimal)classeC.Count / produtos.Count * 100, 1) : 0,
                    ValorTotal = classeC.Sum(p => p.ValorTotal),
                    PercentualValor = valorTotal > 0 ? Math.Round(classeC.Sum(p => p.ValorTotal) / valorTotal * 100, 1) : 0
                }
            };

            return View(viewModel);
        }

        // ================================
        // GET: Relatorios/ProdutosSemMovimentacao
        // ================================
        /// <summary>
        /// Relatório de produtos parados (sem movimentação)
        /// Útil para identificar produtos para liquidação
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Estoque)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Movimentacoes)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Financeiro)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> ProdutosSemMovimentacao(int? dias)
        {
            dias ??= 30; // Padrão: 30 dias
            var dataCorte = DateTime.Today.AddDays(-dias.Value);

            // IDs de produtos com movimentação no período
            var produtosComMovimentacao = await _context.MovimentacoesEstoque
                .Where(m => m.DataMovimentacao >= dataCorte)
                .Select(m => m.ProdutoId)
                .Distinct()
                .ToListAsync();

            // Produtos ativos SEM movimentação no período
            var produtosParados = await _context.Produtos
                .Where(p => p.Ativo && p.QuantidadeEstoque > 0 && !produtosComMovimentacao.Contains(p.Id))
                .ToListAsync();

            // Buscar última movimentação de cada produto
            var ultimasMovimentacoes = await _context.MovimentacoesEstoque
                .Where(m => produtosParados.Select(p => p.Id).Contains(m.ProdutoId))
                .GroupBy(m => m.ProdutoId)
                .Select(g => new { ProdutoId = g.Key, UltimaData = g.Max(m => m.DataMovimentacao) })
                .ToListAsync();

            var produtosViewModel = produtosParados.Select(p =>
            {
                var ultimaMov = ultimasMovimentacoes.FirstOrDefault(u => u.ProdutoId == p.Id);
                return new ProdutoParadoViewModel
                {
                    Id = p.Id,
                    Codigo = p.Codigo,
                    Nome = p.Nome,
                    Categoria = p.Categoria,
                    QuantidadeEstoque = p.QuantidadeEstoque,
                    UnidadeMedida = p.UnidadeMedida,
                    PrecoCusto = p.PrecoCusto,
                    PrecoVenda = p.PrecoVenda,
                    UltimaMovimentacao = ultimaMov?.UltimaData,
                    DiasParado = ultimaMov?.UltimaData != null
                        ? (int)(DateTime.Today - ultimaMov.UltimaData).TotalDays
                        : 999 // Nunca teve movimentação
                };
            })
            .OrderByDescending(p => p.DiasParado)
            .ThenByDescending(p => p.ValorParado)
            .ToList();

            var viewModel = new ProdutosSemMovimentacaoViewModel
            {
                DiasAnalise = dias.Value,
                DataCorte = dataCorte,
                Produtos = produtosViewModel,
                TotalProdutosParados = produtosViewModel.Count,
                ValorTotalParado = produtosViewModel.Sum(p => p.ValorParado)
            };

            return View(viewModel);
        }

        // ================================
        // GET: Relatorios/HistoricoProduto
        // ================================
        /// <summary>
        /// Histórico completo de movimentações de um produto específico
        /// Essencial para rastreabilidade e auditoria
        /// </summary>
        [AutorizaPermissao(CodigosPermissao.Relatorios.Movimentacoes)]
        [AutorizaPermissao(CodigosPermissao.Relatorios.Financeiro)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> HistoricoProduto(int? id, DateTime? dataInicio, DateTime? dataFim)
        {
            // Carregar lista de produtos para seleção
            ViewBag.Produtos = new SelectList(
                await _context.Produtos.Where(p => p.Ativo).OrderBy(p => p.Nome).ToListAsync(),
                "Id", "Nome", id);

            if (!id.HasValue)
            {
                return View(null);
            }

            var produto = await _context.Produtos.FindAsync(id.Value);
            if (produto == null)
            {
                TempData["Erro"] = "Produto não encontrado.";
                return View(null);
            }

            // Padrão: últimos 90 dias
            dataInicio ??= DateTime.Today.AddDays(-90);
            dataFim ??= DateTime.Today;

            var movimentacoes = await _context.MovimentacoesEstoque
                .Include(m => m.Produto)
                .Where(m => m.ProdutoId == id.Value &&
                           m.DataMovimentacao >= dataInicio.Value.Date &&
                           m.DataMovimentacao <= dataFim.Value.Date.AddDays(1).AddTicks(-1))
                .OrderByDescending(m => m.DataMovimentacao)
                .ToListAsync();

            var viewModel = new HistoricoProdutoViewModel
            {
                ProdutoId = produto.Id,
                ProdutoCodigo = produto.Codigo,
                ProdutoNome = produto.Nome,
                Categoria = produto.Categoria,
                EstoqueAtual = produto.QuantidadeEstoque,
                UnidadeMedida = produto.UnidadeMedida,
                DataInicio = dataInicio.Value,
                DataFim = dataFim.Value,
                Movimentacoes = movimentacoes.Select(m => new MovimentacaoDetalhadaViewModel
                {
                    Id = m.Id,
                    DataMovimentacao = m.DataMovimentacao,
                    ProdutoCodigo = produto.Codigo,
                    ProdutoNome = produto.Nome,
                    Categoria = produto.Categoria,
                    Tipo = m.TipoMovimentacao,
                    Quantidade = m.Quantidade,
                    UnidadeMedida = produto.UnidadeMedida,
                    PrecoUnitario = m.PrecoUnitario ?? 0,
                    Motivo = m.Motivo,
                    NumeroDocumento = m.NumeroDocumento,
                    Usuario = m.UsuarioResponsavel,
                    EstoqueAnterior = m.EstoqueAnterior,
                    EstoqueAtual = m.EstoqueAtual
                }).ToList(),
                TotalEntradas = movimentacoes
    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Entrada)
    .Sum(m => (decimal)m.Quantidade),
                TotalSaidas = movimentacoes
    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Saida)
    .Sum(m => (decimal)m.Quantidade),
                TotalPerdas = movimentacoes
    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Perda)
    .Sum(m => (decimal)m.Quantidade),
                TotalCorrecoes = movimentacoes
    .Where(m => m.TipoMovimentacao == TipoMovimentacao.Correcao)
    .Sum(m => (decimal)m.Quantidade)
            };

            return View(viewModel);
        }
    }
}
