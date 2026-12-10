using SupermercadoEstoque.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Filters;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller responsável por gerenciar todas as operações CRUD dos produtos
    /// Implementa padrões MVC com Entity Framework Core
    /// </summary>
    // NUC-03: telas que ainda expõem custos exigem concessões adicionais.
    // A NUC-04 separará a apresentação e as projeções financeiras.
    [Authorize]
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
        [AutorizaPermissao(CodigosPermissao.Produtos.Visualizar)]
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
        [AutorizaPermissao(CodigosPermissao.Produtos.Visualizar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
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
        [AutorizaPermissao(CodigosPermissao.Produtos.Criar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public IActionResult Create()
        {
            // Criar novo objeto Produto com valores padrão
            var produto = new Produto
            {
                DataCadastro = DateTime.Now,            // Data atual
                DataUltimaAtualizacao = DateTime.Now,   // Data atual
                Ativo = true,                           // Produto ativo por padrão
                //QuantidadeEstoque = 0,                // Estoque inicial zero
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
        /// <returns>Redirect para Index se sucesso, ou View com erros</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AutorizaPermissao(CodigosPermissao.Produtos.Criar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> Create(
            string Codigo,
            string Nome,
            string? Descricao,
            string Categoria,
            string PrecoVenda,
            string PrecoCusto,
            int QuantidadeEstoque,
            int EstoqueMinimo,
            string UnidadeMedida,
            bool ProducaoPropria)
        {
            // ================================
            // CRIAR OBJETO PRODUTO
            // ================================
            var produto = new Produto
            {
                Codigo = Codigo,
                Nome = Nome,
                Descricao = Descricao,
                Categoria = Categoria,
                PrecoVenda = ConverterMoedaBrasileira(PrecoVenda),
                PrecoCusto = ConverterMoedaBrasileira(PrecoCusto),
                QuantidadeEstoque = QuantidadeEstoque,
                EstoqueMinimo = EstoqueMinimo,
                UnidadeMedida = UnidadeMedida,
                ProducaoPropria = ProducaoPropria,
                DataCadastro = DateTime.Now,
                DataUltimaAtualizacao = DateTime.Now,
                Ativo = true
            };

            // ================================
            // VALIDAR CÓDIGO DUPLICADO
            // ================================
            var codigoExistente = await _context.Produtos
                .AnyAsync(p => p.Codigo == produto.Codigo);

            if (codigoExistente)
            {
                ModelState.AddModelError("Codigo", "Este código de barras já está cadastrado para outro produto.");
            }

            // ================================
            // VALIDAÇÕES MANUAIS
            // ================================
            if (string.IsNullOrWhiteSpace(Nome))
                ModelState.AddModelError("Nome", "O nome é obrigatório.");

            if (string.IsNullOrWhiteSpace(Codigo))
                ModelState.AddModelError("Codigo", "O código é obrigatório.");

            if (string.IsNullOrWhiteSpace(Categoria))
                ModelState.AddModelError("Categoria", "A categoria é obrigatória.");

            if (string.IsNullOrWhiteSpace(UnidadeMedida))
                ModelState.AddModelError("UnidadeMedida", "A unidade de medida é obrigatória.");

            if (produto.PrecoVenda <= 0)
                ModelState.AddModelError("PrecoVenda", "O preço de venda deve ser maior que zero.");

            if (produto.PrecoCusto < 0)
                ModelState.AddModelError("PrecoCusto", "O preço de custo não pode ser negativo.");

            // Verificar se dados enviados passaram nas validações
            if (ModelState.IsValid)
            {
                // Adicionar produto ao contexto e salvar no banco
                _context.Add(produto);
                await _context.SaveChangesAsync();

                // Mensagem de sucesso
                TempData["Sucesso"] = $"Produto '{produto.Nome}' cadastrado com sucesso!";

                // Sucesso: redirecionar para a listagem
                return RedirectToAction(nameof(Index));
            }

            // Se houver erros de validação, retorna o formulário com os erros
            return View(produto);
        }

        // ================================
        // MÉTODO AUXILIAR: Converter Moeda Brasileira
        // ================================
        /// <summary>
        /// Converte string no formato brasileiro (1.234,56) para decimal
        /// </summary>
        /// <param name="valor">Valor no formato brasileiro</param>
        /// <returns>Valor decimal</returns>
        private decimal ConverterMoedaBrasileira(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return 0;

            // Remove pontos de milhar e troca vírgula por ponto
            valor = valor.Replace(".", "").Replace(",", ".");

            if (decimal.TryParse(valor, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal resultado))
            {
                return resultado;
            }

            return 0;
        }



        // ================================
        // GET: Produtos/VerificarCodigoDisponivel - AJAX
        // ================================
        /// <summary>
        /// Verifica se o código de barras já existe (validação em tempo real)
        /// </summary>
        /// <param name="codigo">Código a verificar</param>
        /// <param name="produtoId">ID do produto atual (para edição)</param>
        /// <returns>JSON indicando se está disponível</returns>
        [HttpGet]
        [AutorizaPermissao(CodigosPermissao.Produtos.Visualizar, CodigosPermissao.Produtos.Criar, CodigosPermissao.Produtos.Editar)]
        public async Task<IActionResult> VerificarCodigoDisponivel(string codigo, int? produtoId)
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return Json(new { disponivel = true });
            }

            var query = _context.Produtos.Where(p => p.Codigo == codigo);

            // Se for edição, excluir o próprio produto da verificação
            if (produtoId.HasValue && produtoId > 0)
            {
                query = query.Where(p => p.Id != produtoId);
            }

            var existe = await query.AnyAsync();

            return Json(new
            {
                disponivel = !existe,
                mensagem = existe ? "Este código de barras já está cadastrado." : null
            });
        }


        // ================================
        // GET: Produtos/Edit/5 - Formulário de Edição
        // ================================
        /// <summary>
        /// Action que exibe formulário para editar produto existente
        /// </summary>
        /// <param name="id">ID do produto a ser editado</param>
        /// <returns>View com formulário preenchido ou NotFound</returns>
        [AutorizaPermissao(CodigosPermissao.Produtos.Editar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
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
        [AutorizaPermissao(CodigosPermissao.Produtos.Editar)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Codigo,Nome,Descricao,Categoria,PrecoVenda,PrecoCusto,QuantidadeEstoque,EstoqueMinimo,UnidadeMedida,Ativo,DataCadastro")] Produto produto)
        {
            // Validação: verificar se ID da URL bate com ID do objeto
            if (id != produto.Id)
            {
                return NotFound();
            }

            // ================================
            // VALIDAR CÓDIGO DUPLICADO (excluindo o próprio produto)
            // ================================
            var codigoExistente = await _context.Produtos
                .AnyAsync(p => p.Codigo == produto.Codigo && p.Id != produto.Id);

            if (codigoExistente)
            {
                ModelState.AddModelError("Codigo", "Este código de barras já está cadastrado para outro produto.");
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
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }

                //Mensagem de produtos atualizado com sucesso
                TempData["Sucesso"] = $"Produto '{produto.Nome}' atualizado com sucesso!";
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
        [AutorizaPermissao(CodigosPermissao.Produtos.Excluir)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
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
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [AutorizaPermissao(CodigosPermissao.Produtos.Excluir)]
        [AutorizaPermissao(CodigosPermissao.Produtos.VerPrecoCusto)]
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
        // GET: Produtos/GerarCodigoInterno - AJAX
        // ================================
        /// <summary>
        /// Gera um código interno único para produtos de produção própria
        /// Formato: 2XXXXX (prefixo 2 + 5 dígitos sequenciais)
        /// </summary>
        /// <returns>JSON com o próximo código disponível</returns>
        [HttpGet]
        [AutorizaPermissao(CodigosPermissao.Produtos.Criar, CodigosPermissao.Produtos.Editar)]
        public async Task<IActionResult> GerarCodigoInterno()
        {
            // Prefixo padrão para produtos internos (padrão de mercado)
            const string prefixo = "2";

            // Buscar todos os códigos internos existentes (começam com "2" e têm 6 dígitos)
            var codigosInternos = await _context.Produtos
                .Where(p => p.Codigo.StartsWith(prefixo) && p.Codigo.Length == 6)
                .Select(p => p.Codigo)
                .ToListAsync();

            // Extrair os números sequenciais e encontrar o maior
            int maiorSequencial = 0;

            foreach (var codigo in codigosInternos)
            {
                // Tenta extrair a parte numérica após o prefixo
                if (int.TryParse(codigo.Substring(1), out int sequencial))
                {
                    if (sequencial > maiorSequencial)
                    {
                        maiorSequencial = sequencial;
                    }
                }
            }

            // Próximo código disponível
            int proximoSequencial = maiorSequencial + 1;

            // Validar limite (máximo 99999 produtos internos com 5 dígitos)
            if (proximoSequencial > 99999)
            {
                return Json(new
                {
                    sucesso = false,
                    mensagem = "Limite de códigos internos atingido (99.999 produtos)."
                });
            }

            // Formatar código: 2 + 5 dígitos com zeros à esquerda
            string novoCodigo = $"{prefixo}{proximoSequencial:D5}";

            return Json(new
            {
                sucesso = true,
                codigo = novoCodigo,
                mensagem = $"Código interno gerado: {novoCodigo}"
            });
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
