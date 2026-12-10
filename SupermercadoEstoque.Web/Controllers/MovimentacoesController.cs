using System.Security.Claims;
using SupermercadoEstoque.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Infrastructure.Models.Enums;
using SupermercadoEstoque.Web.Filters;
using SupermercadoEstoque.Web.ViewModels;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller responsável por gerenciar as movimentações de estoque
    /// Implementa operações de Entrada, Saída, Correção e Perda
    /// </summary>
    [Authorize]
    public class MovimentacoesController : Controller
    {
        private readonly SupermercadoEstoqueDbContext _context;

        /// <summary>
        /// Construtor - recebe o contexto via Dependency Injection
        /// </summary>
        public MovimentacoesController(SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        // ================================
        // GET: Movimentacoes - Listagem Principal
        // ================================
        /// <summary>
        /// Exibe a lista de movimentações com filtros opcionais
        /// </summary>
        /// <param name="produtoId">Filtro por produto específico</param>
        /// <param name="tipo">Filtro por tipo de movimentação</param>
        /// <param name="dataInicio">Filtro por data inicial</param>
        /// <param name="dataFim">Filtro por data final</param>
        /// <returns>View com lista de movimentações filtradas</returns>
        [AutorizaPermissao(CodigosPermissao.Movimentacoes.Visualizar)]
        public async Task<IActionResult> Index(
            int? produtoId,
            TipoMovimentacao? tipo,
            DateTime? dataInicio,
            DateTime? dataFim)
        {
            // Query base com Include do Produto relacionado
            var query = _context.MovimentacoesEstoque
                .Include(m => m.Produto)
                .AsQueryable();

            // ================================
            // APLICAR FILTROS
            // ================================

            // Filtro por produto
            if (produtoId.HasValue && produtoId > 0)
            {
                query = query.Where(m => m.ProdutoId == produtoId);
            }

            // Filtro por tipo de movimentação
            if (tipo.HasValue)
            {
                query = query.Where(m => m.TipoMovimentacao == tipo.Value);
            }

            // Filtro por data inicial
            if (dataInicio.HasValue)
            {
                query = query.Where(m => m.DataMovimentacao >= dataInicio.Value.Date);
            }

            // Filtro por data final (inclui o dia inteiro)
            if (dataFim.HasValue)
            {
                var dataFimCompleta = dataFim.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(m => m.DataMovimentacao <= dataFimCompleta);
            }

            // Ordenar por data decrescente (mais recentes primeiro)
            var movimentacoes = await query
                .OrderByDescending(m => m.DataMovimentacao)
                .ToListAsync();

            // ================================
            // PREPARAR DADOS PARA A VIEW
            // ================================

            // Lista de produtos para o filtro dropdown
            ViewBag.Produtos = await _context.Produtos
                .Where(p => p.Ativo)
                .OrderBy(p => p.Nome)
                .Select(p => new { p.Id, p.Nome })
                .ToListAsync();

            // Manter valores dos filtros na View
            ViewBag.ProdutoIdFiltro = produtoId;
            ViewBag.TipoFiltro = tipo;
            ViewBag.DataInicioFiltro = dataInicio?.ToString("yyyy-MM-dd");
            ViewBag.DataFimFiltro = dataFim?.ToString("yyyy-MM-dd");

            return View(movimentacoes);
        }

        // ================================
        // GET: Movimentacoes/Create - Formulário de Nova Movimentação
        // ================================
        /// <summary>
        /// Exibe o formulário para criar uma nova movimentação
        /// </summary>
        /// <param name="produtoId">ID do produto pré-selecionado (opcional)</param>
        /// <returns>View com formulário</returns>

        [HttpGet]
        [AutorizaPermissao(CodigosPermissao.Movimentacoes.Visualizar)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Entrada)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Saida)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Ajustar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> Create(int? produtoId)
        {
            var viewModel = new MovimentacaoEstoqueViewModel();

            // Carregar lista de produtos ativos
            await CarregarDadosFormulario(viewModel);

            // Se foi passado um produto, pré-selecionar
            if (produtoId.HasValue)
            {
                viewModel.ProdutoId = produtoId.Value;
                var produto = await _context.Produtos.FindAsync(produtoId);
                if (produto != null)
                {
                    viewModel.EstoqueAtualProduto = produto.QuantidadeEstoque;
                    viewModel.UnidadeMedida = produto.UnidadeMedida;
                    viewModel.ProdutoNome = produto.Nome;
                }
            }

            return View(viewModel);
        }

        // ================================
        // POST: Movimentacoes/Create - Processar Nova Movimentação
        // ================================
        /// <summary>
        /// Processa a criação de uma nova movimentação e atualiza o estoque
        /// </summary>
        /// <param name="viewModel">Dados do formulário</param>
        /// <returns>Redirect para Index se sucesso, View com erros caso contrário</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AutorizaPermissao(CodigosPermissao.Movimentacoes.Visualizar)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Entrada)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Saida)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Ajustar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> Create(MovimentacaoEstoqueViewModel viewModel)
        {
            // ================================
            // VALIDAÇÃO DO MODELSTATE
            // ================================
            if (!ModelState.IsValid)
            {
                var erros = ModelState
                    .Where(x => x.Value?.Errors?.Count > 0)
                    .Select(x => new { Campo = x.Key, Erros = x.Value!.Errors.Select(e => e.ErrorMessage) })
                    .ToList();

                foreach (var erro in erros)
                {
                    foreach (var msg in erro.Erros)
                    {
                        ModelState.AddModelError("", $"Campo '{erro.Campo}': {msg}");
                    }
                }

                await CarregarDadosFormulario(viewModel);
                return View(viewModel);
            }

            // ================================
            // BUSCAR PRODUTO E VALIDAR
            // ================================
            var produto = await _context.Produtos.FindAsync(viewModel.ProdutoId);

            if (produto == null)
            {
                ModelState.AddModelError("ProdutoId", "Produto não encontrado");
                await CarregarDadosFormulario(viewModel);
                return View(viewModel);
            }

            // ================================
            // VARIÁVEIS DE ESTOQUE
            // ================================
            int estoqueAnterior = produto.QuantidadeEstoque;
            int novoEstoque = estoqueAnterior;
            int quantidadeInt = (int)Math.Round(viewModel.Quantidade);
            var tipoMov = (TipoMovimentacao)viewModel.TipoMovimentacao;

            // ================================
            // CALCULAR NOVO ESTOQUE BASEADO NO TIPO
            // ================================
            switch (tipoMov)
            {
                case TipoMovimentacao.Entrada:
                    novoEstoque = estoqueAnterior + quantidadeInt;
                    break;

                case TipoMovimentacao.Saida:
                    if (quantidadeInt > estoqueAnterior)
                    {
                        ModelState.AddModelError("Quantidade",
                            $"Estoque insuficiente. Disponível: {estoqueAnterior} {produto.UnidadeMedida}");
                        await CarregarDadosFormulario(viewModel);
                        return View(viewModel);
                    }
                    novoEstoque = estoqueAnterior - quantidadeInt;
                    break;

                case TipoMovimentacao.Correcao:
                    // Verificar direção da correção
                    bool isRemover = viewModel.DirecaoCorrecao?.ToLower() == "remover";

                    if (isRemover)
                    {
                        // Correção negativa (remover do estoque)
                        if (quantidadeInt > estoqueAnterior)
                        {
                            ModelState.AddModelError("Quantidade",
                                $"Quantidade de correção maior que o estoque. Disponível: {estoqueAnterior} {produto.UnidadeMedida}");
                            await CarregarDadosFormulario(viewModel);
                            return View(viewModel);
                        }
                        novoEstoque = estoqueAnterior - quantidadeInt;
                    }
                    else
                    {
                        // Correção positiva (adicionar ao estoque)
                        novoEstoque = estoqueAnterior + quantidadeInt;
                    }
                    break;

                case TipoMovimentacao.Perda:
                    if (quantidadeInt > estoqueAnterior)
                    {
                        ModelState.AddModelError("Quantidade",
                            $"Quantidade de perda maior que o estoque. Disponível: {estoqueAnterior} {produto.UnidadeMedida}");
                        await CarregarDadosFormulario(viewModel);
                        return View(viewModel);
                    }
                    novoEstoque = estoqueAnterior - quantidadeInt;
                    break;

                default:
                    ModelState.AddModelError("TipoMovimentacao", "Tipo de movimentação inválido");
                    await CarregarDadosFormulario(viewModel);
                    return View(viewModel);
            }

            // ================================
            // CRIAR REGISTRO DE MOVIMENTAÇÃO
            // ================================
            // O ID vem da identidade autenticada, nunca do formulário. Preservamos
            // o nome histórico já utilizado pelos relatórios e vinculamos o autor real.
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId) ||
                usuarioId <= 0 || !await _context.Usuarios.AnyAsync(u => u.Id == usuarioId &&
                    u.Ativo && u.DataArquivamentoUtc == null && u.Perfil.Ativo))
                return Challenge();

            var movimentacao = new MovimentacaoEstoque
            {
                ProdutoId = viewModel.ProdutoId,
                TipoMovimentacao = (TipoMovimentacao)viewModel.TipoMovimentacao,
                Quantidade = viewModel.Quantidade,
                Motivo = viewModel.Motivo,
                Observacoes = viewModel.Observacoes ?? string.Empty,
                NumeroDocumento = viewModel.NumeroDocumento ?? string.Empty,
                PrecoUnitario = viewModel.PrecoUnitario ?? 0,
                DataMovimentacao = DateTime.Now,
                UsuarioId = usuarioId,
                UsuarioResponsavel = User.Identity?.Name ?? "Sistema",
                EstoqueAnterior = estoqueAnterior,
                EstoqueAtual = novoEstoque
            };

            // ================================
            // ATUALIZAR ESTOQUE DO PRODUTO
            // ================================
            produto.QuantidadeEstoque = novoEstoque;
            produto.DataUltimaAtualizacao = DateTime.Now;

            // ================================
            // SALVAR NO BANCO (TRANSAÇÃO)
            // ================================
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.MovimentacoesEstoque.Add(movimentacao);
                _context.Produtos.Update(produto);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Sucesso"] = $"Movimentação registrada com sucesso! " +
                    $"Estoque de '{produto.Nome}': {estoqueAnterior} → {novoEstoque} {produto.UnidadeMedida}";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                var mensagemErro = ex.Message;
                if (ex.InnerException != null)
                {
                    mensagemErro += " | Detalhe: " + ex.InnerException.Message;
                    if (ex.InnerException.InnerException != null)
                    {
                        mensagemErro += " | " + ex.InnerException.InnerException.Message;
                    }
                }

                ModelState.AddModelError("", $"Erro ao salvar: {mensagemErro}");
                await CarregarDadosFormulario(viewModel);
                return View(viewModel);
            }
        }

        // ================================
        // GET: Movimentacoes/Details/5 - Detalhes da Movimentação
        // ================================
        /// <summary>
        /// Exibe os detalhes de uma movimentação específica
        /// </summary>
        /// <param name="id">ID da movimentação</param>
        /// <returns>View com detalhes ou NotFound</returns>
        [AutorizaPermissao(CodigosPermissao.Movimentacoes.Visualizar)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movimentacao = await _context.MovimentacoesEstoque
                .Include(m => m.Produto)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movimentacao == null)
            {
                return NotFound();
            }

            return View(movimentacao);
        }

        // ================================
        // API: Buscar dados do produto (AJAX)
        // ================================
        /// <summary>
        /// Endpoint AJAX para buscar dados do produto selecionado
        /// Usado para atualizar o formulário dinamicamente
        /// </summary>
        /// <param name="id">ID do produto</param>
        /// <returns>JSON com dados do produto</returns>
        [HttpGet]
        // O JSON contém custo: usa os mesmos requisitos do formulário de movimentação.
        [AutorizaPermissao(CodigosPermissao.Movimentacoes.Visualizar)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Entrada)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Saida)]
        [AutorizaPermissao(CodigosPermissao.Estoque.Ajustar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> GetProdutoInfo(int id)
        {
            var produto = await _context.Produtos
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    p.Id,
                    p.Nome,
                    p.Codigo,
                    p.QuantidadeEstoque,
                    p.UnidadeMedida,
                    p.EstoqueMinimo,
                    p.PrecoVenda,
                    p.PrecoCusto,
                    EstoqueBaixo = p.QuantidadeEstoque <= p.EstoqueMinimo
                })
                .FirstOrDefaultAsync();

            if (produto == null)
            {
                return NotFound();
            }

            return Json(produto);
        }

        // ================================
        // MÉTODO PRIVADO: Carregar dados do formulário
        // ================================
        /// <summary>
        /// Carrega as listas de dropdown para o formulário
        /// </summary>
        /// <param name="viewModel">ViewModel a ser preenchido</param>
        private async Task CarregarDadosFormulario(MovimentacaoEstoqueViewModel viewModel)
        {
            // Lista de produtos ativos ordenados por nome
            var produtos = await _context.Produtos
                .Where(p => p.Ativo)
                .OrderBy(p => p.Nome)
                .Select(p => new
                {
                    p.Id,
                    Display = $"{p.Nome} ({p.Codigo}) - Estoque: {p.QuantidadeEstoque} {p.UnidadeMedida}"
                })
                .ToListAsync();

            viewModel.Produtos = new SelectList(produtos, "Id", "Display", viewModel.ProdutoId);

            // Lista de tipos de movimentação - gerada automaticamente do Enum
            var tipos = new List<object>
            {
                new { Id = (int)TipoMovimentacao.Entrada,  Nome = "📦 Entrada (Compra, Reposição)" },
                new { Id = (int)TipoMovimentacao.Saida,    Nome = "🛒 Saída (Venda)" },
                new { Id = (int)TipoMovimentacao.Correcao, Nome = "📝 Correção de Inventário" },
                new { Id = (int)TipoMovimentacao.Perda,    Nome = "⚠️ Perda (Vencido, Danificado)" }
            };

            viewModel.TiposMovimentacao = new SelectList(tipos, "Id", "Nome", viewModel.TipoMovimentacao);
        }
    }
}
