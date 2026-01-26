using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using System.Diagnostics; // Para Debug.WriteLine

namespace SupermercadoEstoque.Web.Controllers
{
    // resto do código...
}

namespace SupermercadoEstoque.Web.Controllers
{
    // resto do código...
}


namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller responsável por gerenciar movimentações de estoque
    /// Permite entrada e saída de produtos com controle de auditoria
    /// </summary>
    public class MovimentacoesController : Controller
    {
        // Contexto do banco de dados injetado via DI
        private readonly SupermercadoEstoqueDbContext _context;

        /// <summary>
        /// Construtor do controller de movimentações
        /// </summary>
        /// <param name="context">Contexto do Entity Framework</param>
        public MovimentacoesController(SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        // ================================
        // GET: Movimentacoes - Listagem de movimentações
        // ================================
        /// <summary>
        /// Action que exibe o histórico de movimentações de estoque
        /// Permite filtros por data, produto e tipo de movimentação
        /// </summary>
        /// <param name="produtoId">Filtro por produto específico</param>
        /// <param name="tipo">Filtro por tipo (0=Entrada, 1=Saída)</param>
        /// <param name="dataInicio">Data inicial do filtro</param>
        /// <param name="dataFim">Data final do filtro</param>
        /// <returns>View com lista de movimentações</returns>
        public async Task<IActionResult> Index(int? produtoId = null, int? tipo = null,
                                              DateTime? dataInicio = null, DateTime? dataFim = null)
        {
            // Query base incluindo produto relacionado
            var query = _context.MovimentacoesEstoque
                .Include(m => m.Produto)
                .AsQueryable();

            // ================================
            // APLICAR FILTROS CONFORME PARÂMETROS
            // ================================

            // Filtro por produto específico
            if (produtoId.HasValue)
            {
                query = query.Where(m => m.ProdutoId == produtoId.Value);
            }

            // Filtro por tipo de movimentação - DEBUGGING
            if (tipo.HasValue)
            {
                // Log para debug - remover depois
                System.Diagnostics.Debug.WriteLine($"Filtro tipo aplicado: {tipo.Value}");
                query = query.Where(m => m.TipoMovimentacao == tipo.Value);
            }

            // Filtro por data de início
            if (dataInicio.HasValue)
            {
                query = query.Where(m => m.DataMovimentacao >= dataInicio.Value);
            }

            // Filtro por data fim
            if (dataFim.HasValue)
            {
                // Adicionar 23:59:59 para incluir todo o dia
                var dataFimCompleta = dataFim.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(m => m.DataMovimentacao <= dataFimCompleta);
            }

            // Ordenar por data decrescente (mais recentes primeiro)
            var movimentacoes = await query
                .OrderByDescending(m => m.DataMovimentacao)
                .Take(100) // Limitar a 100 registros por performance
                .ToListAsync();

            // Debug: Log quantidade encontrada
            System.Diagnostics.Debug.WriteLine($"Total movimentações encontradas: {movimentacoes.Count}");

            // ================================
            // PREPARAR DADOS PARA A VIEW
            // ================================

            // Passar filtros atuais via ViewBag para manter estado do formulário
            ViewBag.ProdutoIdFiltro = produtoId;
            ViewBag.TipoFiltro = tipo;
            ViewBag.DataInicioFiltro = dataInicio?.ToString("yyyy-MM-dd");
            ViewBag.DataFimFiltro = dataFim?.ToString("yyyy-MM-dd");

            // Lista de produtos para dropdown de filtro
            ViewBag.Produtos = await _context.Produtos
                .Where(p => p.Ativo)
                .OrderBy(p => p.Nome)
                .Select(p => new { p.Id, p.Nome })
                .ToListAsync();

            return View(movimentacoes);
        }

        // ================================
        // GET: Movimentacoes/Entrada/5 - Formulário de entrada
        // ================================
        /// <summary>
        /// Action que exibe formulário para entrada de estoque
        /// </summary>
        /// <param name="produtoId">ID do produto para entrada</param>
        /// <returns>View com formulário ou NotFound se produto não existir</returns>
        public async Task<IActionResult> Entrada(int? produtoId)
        {
            // Se não foi especificado produto, mostrar seleção
            if (!produtoId.HasValue)
            {
                ViewBag.Produtos = await _context.Produtos
                    .Where(p => p.Ativo)
                    .OrderBy(p => p.Nome)
                    .ToListAsync();
                return View("SelecionarProduto");
            }

            // Buscar produto específico
            var produto = await _context.Produtos.FindAsync(produtoId.Value);
            if (produto == null || !produto.Ativo)
            {
                return NotFound();
            }

            // Criar objeto de movimentação pré-preenchido
            var movimentacao = new MovimentacaoEstoque
            {
                ProdutoId = produto.Id,
                Produto = produto,
                TipoMovimentacao = 0, // CORRIGIDO: Entrada = 0
                DataMovimentacao = DateTime.Now,
                UsuarioResponsavel = "Sistema" // TODO: Substituir por usuário logado
            };

            return View(movimentacao);
        }

        // ================================
        // POST: Movimentacoes/Entrada - Processar entrada
        // ================================
        /// <summary>
        /// Action que processa entrada de estoque
        /// Atualiza quantidade do produto e registra movimentação
        /// </summary>
        /// <param name="movimentacao">Dados da movimentação de entrada</param>
        /// <returns>Redirect para listagem ou View com erros</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Entrada(MovimentacaoEstoque movimentacao)
        {
            // Validar dados básicos
            if (movimentacao.Quantidade <= 0)
            {
                ModelState.AddModelError("Quantidade", "Quantidade deve ser maior que zero");
            }

            if (string.IsNullOrWhiteSpace(movimentacao.Motivo))
            {
                ModelState.AddModelError("Motivo", "Motivo é obrigatório");
            }

            if (ModelState.IsValid)
            {
                // Buscar produto para atualizar
                var produto = await _context.Produtos.FindAsync(movimentacao.ProdutoId);
                if (produto == null)
                {
                    return NotFound();
                }

                try
                {
                    // Iniciar transação para garantir consistência
                    using var transaction = await _context.Database.BeginTransactionAsync();

                    // ================================
                    // ATUALIZAR ESTOQUE DO PRODUTO - CORREÇÃO AQUI
                    // ================================
                    produto.QuantidadeEstoque += (int)movimentacao.Quantidade; // Cast explícito
                    produto.DataUltimaAtualizacao = DateTime.Now;

                    // ================================
                    // REGISTRAR MOVIMENTAÇÃO
                    // ================================
                    movimentacao.DataMovimentacao = DateTime.Now;
                    movimentacao.TipoMovimentacao = 0; // CORRIGIDO: Entrada = 0
                    movimentacao.UsuarioResponsavel = "Sistema"; // TODO: Usuário logado

                    _context.MovimentacoesEstoque.Add(movimentacao);
                    await _context.SaveChangesAsync();

                    // Confirmar transação
                    await transaction.CommitAsync();

                    // Sucesso: redirecionar com mensagem
                    TempData["Sucesso"] = $"Entrada registrada! Adicionadas {movimentacao.Quantidade:N0} unidades ao estoque.";
                    return RedirectToAction("Details", "Produtos", new { id = produto.Id });
                }
                catch (Exception ex)
                {
                    // Em caso de erro, fazer rollback
                    ModelState.AddModelError("", $"Erro ao processar entrada: {ex.Message}");
                }
            }

            // Se chegou até aqui, houve erro - recarregar produto e mostrar form
            movimentacao.Produto = await _context.Produtos.FindAsync(movimentacao.ProdutoId);
            return View(movimentacao);
        }

        // ================================
        // GET: Movimentacoes/Saida/5 - Formulário de saída
        // ================================
        /// <summary>
        /// Action que exibe formulário para saída de estoque
        /// </summary>
        /// <param name="produtoId">ID do produto para saída</param>
        /// <returns>View com formulário ou NotFound se produto não existir</returns>
        public async Task<IActionResult> Saida(int? produtoId)
        {
            // Se não foi especificado produto, mostrar seleção
            if (!produtoId.HasValue)
            {
                ViewBag.Produtos = await _context.Produtos
                    .Where(p => p.Ativo && p.QuantidadeEstoque > 0) // Apenas produtos com estoque
                    .OrderBy(p => p.Nome)
                    .ToListAsync();
                return View("SelecionarProduto");
            }

            // Buscar produto específico
            var produto = await _context.Produtos.FindAsync(produtoId.Value);
            if (produto == null || !produto.Ativo)
            {
                return NotFound();
            }

            // Verificar se tem estoque disponível
            if (produto.QuantidadeEstoque <= 0)
            {
                TempData["Erro"] = "Este produto não possui estoque disponível para saída.";
                return RedirectToAction("Details", "Produtos", new { id = produto.Id });
            }

            // Criar objeto de movimentação pré-preenchido
            var movimentacao = new MovimentacaoEstoque
            {
                ProdutoId = produto.Id,
                Produto = produto,
                TipoMovimentacao = 1, // CORRIGIDO: Saída = 1
                DataMovimentacao = DateTime.Now,
                UsuarioResponsavel = "Sistema" // TODO: Substituir por usuário logado
            };

            return View(movimentacao);
        }

        // ================================
        // POST: Movimentacoes/Saida - Processar saída
        // ================================
        /// <summary>
        /// Action que processa saída de estoque
        /// Valida disponibilidade e atualiza quantidade do produto
        /// </summary>
        /// <param name="movimentacao">Dados da movimentação de saída</param>
        /// <returns>Redirect para listagem ou View com erros</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Saida(MovimentacaoEstoque movimentacao)
        {
            // Validar dados básicos
            if (movimentacao.Quantidade <= 0)
            {
                ModelState.AddModelError("Quantidade", "Quantidade deve ser maior que zero");
            }

            if (string.IsNullOrWhiteSpace(movimentacao.Motivo))
            {
                ModelState.AddModelError("Motivo", "Motivo é obrigatório");
            }

            // Buscar produto para validar estoque
            var produto = await _context.Produtos.FindAsync(movimentacao.ProdutoId);
            if (produto == null)
            {
                return NotFound();
            }

            // Validar se há estoque suficiente
            if ((int)movimentacao.Quantidade > produto.QuantidadeEstoque) // Cast explícito
            {
                ModelState.AddModelError("Quantidade",
                    $"Quantidade solicitada ({movimentacao.Quantidade:N0}) maior que estoque disponível ({produto.QuantidadeEstoque:N0})");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Iniciar transação
                    using var transaction = await _context.Database.BeginTransactionAsync();

                    // ================================
                    // ATUALIZAR ESTOQUE DO PRODUTO - CORREÇÃO AQUI
                    // ================================
                    produto.QuantidadeEstoque -= (int)movimentacao.Quantidade; // Cast explícito
                    produto.DataUltimaAtualizacao = DateTime.Now;

                    // ================================
                    // REGISTRAR MOVIMENTAÇÃO
                    // ================================
                    movimentacao.DataMovimentacao = DateTime.Now;
                    movimentacao.TipoMovimentacao = 1; // CORRIGIDO: Saída = 1
                    movimentacao.UsuarioResponsavel = "Sistema"; // TODO: Usuário logado

                    _context.MovimentacoesEstoque.Add(movimentacao);
                    await _context.SaveChangesAsync();

                    // Confirmar transação
                    await transaction.CommitAsync();

                    // Sucesso: redirecionar com mensagem
                    var mensagem = $"Saída registrada! Retiradas {movimentacao.Quantidade:N0} unidades do estoque.";

                    // Adicionar alerta se estoque ficou baixo
                    if (produto.QuantidadeEstoque <= produto.EstoqueMinimo)
                    {
                        mensagem += $" ⚠️ ATENÇÃO: Estoque abaixo do mínimo ({produto.EstoqueMinimo:N0})!";
                    }

                    TempData["Sucesso"] = mensagem;
                    return RedirectToAction("Details", "Produtos", new { id = produto.Id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Erro ao processar saída: {ex.Message}");
                }
            }

            // Se chegou até aqui, houve erro - recarregar produto
            movimentacao.Produto = produto;
            return View(movimentacao);
        }

        // ================================
        // Método auxiliar para estatísticas
        // ================================
        /// <summary>
        /// Método privado para calcular estatísticas das movimentações
        /// </summary>
        /// <returns>Objeto anônimo com estatísticas</returns>
        private async Task<object> ObterEstatisticas()
        {
            var hoje = DateTime.Today;
            var inicioMes = new DateTime(hoje.Year, hoje.Month, 1);

            return new
            {
                MovimentacoesHoje = await _context.MovimentacoesEstoque
                    .CountAsync(m => m.DataMovimentacao >= hoje),

                MovimentacoesMes = await _context.MovimentacoesEstoque
                    .CountAsync(m => m.DataMovimentacao >= inicioMes),

                EntradasHoje = await _context.MovimentacoesEstoque
                    .Where(m => m.TipoMovimentacao == 0 && m.DataMovimentacao >= hoje) // CORRIGIDO: 0
                    .SumAsync(m => (int)m.Quantidade),

                SaidasHoje = await _context.MovimentacoesEstoque
                    .Where(m => m.TipoMovimentacao == 1 && m.DataMovimentacao >= hoje) // CORRIGIDO: 1
                    .SumAsync(m => (int)m.Quantidade)
            };
        }
    }
}
