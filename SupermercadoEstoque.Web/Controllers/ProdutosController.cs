using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller responsável por gerenciar todas as operações CRUD dos produtos
    /// Implementa padrões MVC com Entity Framework Core
    /// </summary>
    public class ProdutosController : Controller
    {
        // Injeção de dependência do contexto do banco de dados
        private readonly SupermercadoEstoqueDbContext _context;

        /// <summary>
        /// Construtor do controller - recebe o contexto via Dependency Injection
        /// </summary>
        /// <param name="context">Contexto do Entity Framework para acessar o banco</param>
        public ProdutosController(SupermercadoEstoqueDbContext context)
        {
            _context = context;
        }

        // ================================
        // GET: Produtos - Listagem Principal
        // ================================
        /// <summary>
        /// Action responsável por exibir a lista de produtos
        /// Aplica filtros de pesquisa, categoria e status de estoque
        /// </summary>
        /// <param name="search">Termo de pesquisa (nome ou código)</param>
        /// <param name="categoria">Filtro por categoria</param>
        /// <param name="status">Filtro por status do estoque (normal, baixo, zerado)</param>
        /// <returns>View com lista de produtos filtrados</returns>
        public async Task<IActionResult> Index(string? search, string? categoria, string? status)
        {
            // Query base: apenas produtos ativos
            var query = _context.Produtos
                .Where(p => p.Ativo)
                .AsQueryable();

            // ================================
            // APLICAR FILTROS
            // ================================

            // Filtro por pesquisa (nome ou código)
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Nome.ToLower().Contains(search) ||
                    p.Codigo.ToLower().Contains(search));
            }

            // Filtro por categoria
            if (!string.IsNullOrWhiteSpace(categoria))
            {
                query = query.Where(p => p.Categoria == categoria);
            }

            // Filtro por status do estoque
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = status.ToLower() switch
                {
                    "normal" => query.Where(p => p.QuantidadeEstoque > p.EstoqueMinimo),
                    "baixo" => query.Where(p => p.QuantidadeEstoque > 0 && p.QuantidadeEstoque <= p.EstoqueMinimo),
                    "zerado" => query.Where(p => p.QuantidadeEstoque <= 0),
                    _ => query
                };
            }

            // Ordenar por nome
            var produtos = await query
                .OrderBy(p => p.Nome)
                .ToListAsync();

            // ================================
            // PASSAR VALORES PARA A VIEW
            // ================================
            ViewBag.CurrentFilter = search;
            ViewBag.CurrentCategoria = categoria;
            ViewBag.CurrentStatus = status;

            return View(produtos);
        }


        // ================================
        // GET: Produtos/Details/5 - Visualização Detalhada
        // ================================
        /// <summary>
        /// Action para exibir detalhes completos de um produto específico
        /// Inclui histórico de movimentações de estoque
        /// </summary>
        /// <param name="id">ID do produto a ser visualizado</param>
        /// <returns>View com detalhes do produto ou NotFound se não existir</returns>
        public async Task<IActionResult> Details(int? id)
        {
            // Validação: verificar se ID foi fornecido
            if (id == null)
            {
                return NotFound(); // Retorna 404 se ID não foi informado
            }

            // Buscar produto no banco incluindo movimentações relacionadas
            var produto = await _context.Produtos
                .Include(p => p.MovimentacoesEstoque)   // JOIN com movimentações
                .FirstOrDefaultAsync(m => m.Id == id);  // Busca por ID específico

            // Validação: verificar se produto existe
            if (produto == null)
            {
                return NotFound(); // Retorna 404 se produto não encontrado
            }

            // Retorna view com o produto encontrado
            return View(produto);
        }

        // ================================
        // GET: Produtos/Create - Formulário de Criação
        // ================================
        /// <summary>
        /// Action que exibe o formulário para criar um novo produto
        /// Pré-preenche campos com valores padrão sensatos
        /// </summary>
        /// <returns>View com formulário de criação</returns>
        public IActionResult Create()
        {
            // Criar novo objeto Produto com valores padrão
            var produto = new Produto
            {
                DataCadastro = DateTime.Now,            // Data atual
                DataUltimaAtualizacao = DateTime.Now,   // Data atual
                Ativo = true,                           // Produto ativo por padrão
                QuantidadeEstoque = 0,                  // Estoque inicial zero
                EstoqueMinimo = 0                       // Estoque mínimo inicial
            };

            // Retorna view com objeto produto para binding
            return View(produto);
        }

        // ================================
        // POST: Produtos/Create - Processar Criação
        // ================================
        /// <summary>
        /// Action que processa o formulário de criação de produto
        /// Aplica validações e salva no banco de dados
        /// </summary>
        /// <param name="produto">Objeto produto preenchido pelo formulário</param>
        /// <returns>Redirect para Index se sucesso, ou View com erros</returns>
        [HttpPost]                                      // Aceita apenas requisições POST
        [ValidateAntiForgeryToken]                      // Proteção contra ataques CSRF
        public async Task<IActionResult> Create([Bind("Codigo,Nome,Descricao,Categoria,PrecoVenda,PrecoCusto,QuantidadeEstoque,EstoqueMinimo,UnidadeMedida")] Produto produto)
        {
            // Verificar se dados enviados passaram nas validações
            if (ModelState.IsValid)
            {
                // Configurar campos automáticos (não editáveis pelo usuário)
                produto.DataCadastro = DateTime.Now;
                produto.DataUltimaAtualizacao = DateTime.Now;
                produto.Ativo = true;

                // Adicionar produto ao contexto e salvar no banco
                _context.Add(produto);
                await _context.SaveChangesAsync();

                // Sucesso: redirecionar para a listagem
                return RedirectToAction(nameof(Index));
            }

            // Se houver erros de validação, retorna o formulário com os erros
            return View(produto);
        }

        // ================================
        // GET: Produtos/Edit/5 - Formulário de Edição
        // ================================
        /// <summary>
        /// Action que exibe formulário para editar produto existente
        /// </summary>
        /// <param name="id">ID do produto a ser editado</param>
        /// <returns>View com formulário preenchido ou NotFound</returns>
        public async Task<IActionResult> Edit(int? id)
        {
            // Validação: verificar se ID foi fornecido
            if (id == null)
            {
                return NotFound();
            }

            // Buscar produto por ID
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null)
            {
                return NotFound(); // Produto não encontrado
            }

            // Retorna view com produto para edição
            return View(produto);
        }

        // ================================
        // POST: Produtos/Edit/5 - Processar Edição
        // ================================
        /// <summary>
        /// Action que processa a edição de um produto
        /// Inclui tratamento de concorrência para updates simultâneos
        /// </summary>
        /// <param name="id">ID do produto sendo editado</param>
        /// <param name="produto">Dados atualizados do produto</param>
        /// <returns>Redirect para Index se sucesso, View com erros caso contrário</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Codigo,Nome,Descricao,Categoria,PrecoVenda,PrecoCusto,QuantidadeEstoque,EstoqueMinimo,UnidadeMedida,Ativo,DataCadastro")] Produto produto)
        {
            // Validação: verificar se ID da URL bate com ID do objeto
            if (id != produto.Id)
            {
                return NotFound();
            }

            // Verificar se dados passaram nas validações
            if (ModelState.IsValid)
            {
                try
                {
                    // Atualizar timestamp de modificação
                    produto.DataUltimaAtualizacao = DateTime.Now;

                    // Marcar entidade como modificada e salvar
                    _context.Update(produto);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Tratamento para updates concorrentes (dois usuários editando simultaneamente)
                    if (!ProdutoExists(produto.Id))
                    {
                        return NotFound(); // Produto foi deletado por outro usuário
                    }
                    else
                    {
                        throw; // Re-lançar exceção para tratamento em nível superior
                    }
                }

                // Sucesso: retornar para listagem
                return RedirectToAction(nameof(Index));
            }

            // Se houver erros, retorna formulário com erros
            return View(produto);
        }

        // ================================
        // GET: Produtos/Delete/5 - Confirmação de Exclusão
        // ================================
        /// <summary>
        /// Action que exibe tela de confirmação para exclusão de produto
        /// </summary>
        /// <param name="id">ID do produto a ser excluído</param>
        /// <returns>View de confirmação ou NotFound</returns>
        public async Task<IActionResult> Delete(int? id)
        {
            // Validação de ID
            if (id == null)
            {
                return NotFound();
            }

            // Buscar produto para exibir na confirmação
            var produto = await _context.Produtos
                .FirstOrDefaultAsync(m => m.Id == id);
            if (produto == null)
            {
                return NotFound();
            }

            // Retorna view de confirmação
            return View(produto);
        }

        // ================================
        // POST: Produtos/Delete/5 - Processar Exclusão
        // ================================
        /// <summary>
        /// Action que processa a exclusão do produto
        /// Implementa "soft delete" - marca como inativo ao invés de deletar fisicamente
        /// </summary>
        /// <param name="id">ID do produto a ser excluído</param>
        /// <returns>Redirect para Index</returns>
        [HttpPost, ActionName("Delete")]               // Nome da action diferente do método
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Buscar produto a ser "excluído"
            var produto = await _context.Produtos.FindAsync(id);
            if (produto != null)
            {
                // SOFT DELETE: marcar como inativo ao invés de deletar fisicamente
                // Isso preserva histórico e integridade referencial
                produto.Ativo = false;
                produto.DataUltimaAtualizacao = DateTime.Now;
                _context.Update(produto); // Update ao invés de Remove
            }

            // Salvar alterações no banco
            await _context.SaveChangesAsync();

            // Retornar para listagem
            return RedirectToAction(nameof(Index));
        }

        // ================================
        // Método Auxiliar - Verificação de Existência
        // ================================
        /// <summary>
        /// Método privado para verificar se um produto existe no banco
        /// Usado para validações de concorrência
        /// </summary>
        /// <param name="id">ID do produto a verificar</param>
        /// <returns>True se existe, False caso contrário</returns>
        private bool ProdutoExists(int id)
        {
            return _context.Produtos.Any(e => e.Id == id);
        }
    }
}
