using SupermercadoEstoque.Infrastructure.Authorization;
using SupermercadoEstoque.Web.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Web.Models;
using System.Diagnostics;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller principal da aplicação - responsável pelo Dashboard e páginas gerais
    /// Exibe estatísticas e indicadores importantes do estoque
    /// </summary>
    public class HomeController : Controller
    {
        // Contexto do banco injetado via Dependency Injection
        private readonly SupermercadoEstoqueDbContext _context;

        /// <summary>
        /// Construtor do HomeController
        /// </summary>
        /// <param name="context">Contexto do Entity Framework</param>
        public HomeController(SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        // ================================
        // GET: Home/Index - Dashboard Principal
        // ================================
        /// <summary>
        /// Action principal que exibe o dashboard com indicadores de estoque
        /// Calcula métricas importantes e produtos em situação crítica
        /// </summary>
        /// <returns>View do dashboard com estatísticas</returns>
        [AutorizaPermissao(CodigosPermissao.Dashboard.Visualizar)]
        public async Task<IActionResult> Index()
        {
            // ================================
            // CÁLCULO DE INDICADORES (KPIs)
            // ================================

            // Total de produtos ativos no sistema
            var totalProdutos = await _context.Produtos
                .Where(p => p.Ativo)                    // Apenas produtos ativos
                .CountAsync();                          // Contagem assíncrona

            // Produtos com estoque baixo (quantidade <= estoque mínimo)
            var produtosEstoqueBaixo = await _context.Produtos
                .Where(p => p.Ativo && p.QuantidadeEstoque <= p.EstoqueMinimo)
                .CountAsync();

            // Produtos completamente sem estoque (quantidade = 0)
            var produtosSemEstoque = await _context.Produtos
                .Where(p => p.Ativo && p.QuantidadeEstoque == 0)
                .CountAsync();

            // ================================
            // PASSAR DADOS PARA A VIEW
            // ================================

            // Usar ViewBag para passar estatísticas para a view
            // ViewBag é dinâmico - ideal para dados simples e esporádicos
            ViewBag.TotalProdutos = totalProdutos;
            ViewBag.ProdutosEstoqueBaixo = produtosEstoqueBaixo;
            ViewBag.ProdutosSemEstoque = produtosSemEstoque;

            // ================================
            // BUSCAR PRODUTOS EM SITUAÇÃO CRÍTICA
            // ================================

            // Lista de produtos que precisam de atenção imediata
            // Limita a 10 para não sobrecarregar a tela
            var produtosAlerta = await _context.Produtos
                .Where(p => p.Ativo && p.QuantidadeEstoque <= p.EstoqueMinimo)
                .OrderBy(p => p.QuantidadeEstoque)      // Priorizar os com menos estoque
                .Take(10)                               // Apenas os 10 mais críticos
                .ToListAsync();

            // Retornar view passando lista de produtos críticos como model
            return View(produtosAlerta);
        }

        // ================================
        // GET: Home/Privacy - Página de Privacidade
        // ================================
        /// <summary>
        /// Action para exibir política de privacidade
        /// Página estática padrão do template ASP.NET
        /// </summary>
        /// <returns>View estática de privacidade</returns>
        public IActionResult Privacy()
        {
            return View();
        }

        // ================================
        // GET: Home/Error - Página de Erro
        // ================================
        /// <summary>
        /// Action para tratamento de erros não capturados
        /// Configurada para não fazer cache (dados sensíveis)
        /// </summary>
        /// <returns>View de erro com informações de diagnóstico</returns>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            // Criar modelo de erro com ID do request para rastreamento
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
