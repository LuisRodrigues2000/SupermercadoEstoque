using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Authorization;
using SupermercadoEstoque.Web.Filters;
using SupermercadoEstoque.Web.ViewModels.Perfis;
using R = SupermercadoEstoque.Web.Authorization.RegrasAdministrativas;

namespace SupermercadoEstoque.Web.Controllers;

/// <summary>Gerencia perfis e concessões com autorização granular e delegação limitada.</summary>
/// <remarks>O perfil de recuperação não é editável pela interface administrativa.
/// As alterações dos demais perfis revogam sessões e compartilham a trava de usuários.</remarks>
[Authorize]
[AutorizaPermissao(R.PerfisVisualizar)]
[TypeFilter(typeof(TransacaoAdministrativaFilter))]
public class PerfisController : Controller
{
    private readonly SupermercadoEstoqueDbContext _context;
    private readonly SegurancaAdministrativa _seguranca;
    private CancellationToken Ct => HttpContext.RequestAborted;

    /// <summary>Inicializa o controller com os serviços da requisição.</summary>
    /// <param name="context">Contexto canônico compartilhado.</param>
    /// <param name="permissoes">Serviço central da NUC-01.</param>
    public PerfisController(SupermercadoEstoqueDbContext context, IServicoPermissoes permissoes)
    { _context = context; _seguranca = new(context, permissoes); }

    /// <summary>Lista perfis e seus vínculos, sem expor credenciais.</summary>
    /// <returns>Listagem e ações permitidas.</returns>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var estados = await _seguranca.ObterPerfisAsync(Ct);
        var perfis = await _context.Perfis.AsNoTracking().OrderBy(p => p.Nome).Select(p => new PerfilIndexViewModel
        {
            Id = p.Id, Nome = p.Nome, Descricao = p.Descricao, Ativo = p.Ativo, EhSistema = p.EhSistema,
            QuantidadeUsuarios = p.Usuarios.Count, QuantidadePermissoes = p.PerfilPermissoes.Count
        }).ToListAsync(Ct);
        ViewBag.PodeCriar = ator.Tem(R.PerfisCriar) && ator.Tem(R.AlterarPermissoes);
        ViewBag.Editaveis = perfis.Where(p => ator.Tem(R.PerfisEditar) && ator.Tem(R.AlterarPermissoes) &&
            estados.TryGetValue(p.Id, out var alvo) && R.PodeEditarPerfil(ator, alvo)).Select(p => p.Id).ToHashSet();
        ViewBag.Excluiveis = perfis.Where(p => ator.Tem(R.PerfisExcluir) && ator.Tem(R.AlterarPermissoes) &&
            !p.EhSistema && p.QuantidadeUsuarios == 0 && estados.TryGetValue(p.Id, out var alvo) &&
            R.PodeEditarPerfil(ator, alvo)).Select(p => p.Id).ToHashSet();
        return View(perfis);
    }

    /// <summary>Exibe as concessões que o operador pode atribuir a um perfil novo.</summary>
    /// <returns>Formulário filtrado.</returns>
    [HttpGet]
    [AutorizaPermissao(R.PerfisCriar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Create()
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var model = new PerfilFormViewModel();
        await CarregarPermissoesAsync(model, ator);
        return View(model);
    }

    /// <summary>Cria um perfil personalizado, validando nome e todos os IDs de permissão.</summary>
    /// <param name="viewModel">Dados propostos.</param>
    /// <returns>Redirecionamento, formulário inválido ou negativa de acesso.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.PerfisCriar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Create(PerfilFormViewModel viewModel)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        viewModel.Nome = (viewModel.Nome ?? "").Trim();
        viewModel.EhSistema = false;
        ModelState.Remove(nameof(viewModel.EhSistema));
        if (R.NomeReservado(viewModel.Nome)) ModelState.AddModelError("Nome", "Este nome é reservado pelo sistema.");
        await ValidarNomeAsync(viewModel.Nome, null);
        var ids = await ValidarConcessoesAsync(viewModel, ator);
        if (ids is null) return Forbid();
        if (!ModelState.IsValid)
        { await CarregarPermissoesAsync(viewModel, ator); return View(viewModel); }
        var perfil = new Perfil { Nome = viewModel.Nome, Descricao = viewModel.Descricao?.Trim(),
            Ativo = viewModel.Ativo, EhSistema = false, VersaoSessao = Guid.NewGuid(), DataCriacao = DateTime.Now };
        foreach (var id in ids) perfil.PerfilPermissoes.Add(new PerfilPermissao { PermissaoId = id });
        _context.Perfis.Add(perfil);
        await _context.SaveChangesAsync(Ct);
        TempData["Sucesso"] = "Perfil criado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Exibe um perfil editável, preservando o perfil de recuperação.</summary>
    /// <param name="id">ID do perfil.</param>
    /// <returns>Formulário, 404 ou negativa.</returns>
    [HttpGet]
    [AutorizaPermissao(R.PerfisEditar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Edit(int id)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var perfil = await _context.Perfis.AsNoTracking().Include(p => p.PerfilPermissoes).SingleOrDefaultAsync(p => p.Id == id, Ct);
        if (perfil is null) return NotFound();
        var estados = await _seguranca.ObterPerfisAsync(Ct);
        if (!estados.TryGetValue(id, out var alvo) || !R.PodeEditarPerfil(ator, alvo)) return Forbid();
        var model = new PerfilFormViewModel { Id = id, Nome = perfil.Nome, Descricao = perfil.Descricao,
            Ativo = perfil.Ativo, EhSistema = perfil.EhSistema,
            PermissoesSelecionadas = perfil.PerfilPermissoes.Select(pp => pp.PermissaoId).ToList() };
        await CarregarPermissoesAsync(model, ator);
        return View(model);
    }

    /// <summary>Atualiza um perfil e seus vínculos, sem aceitar privilégios do cliente.</summary>
    /// <param name="id">ID da rota.</param>
    /// <param name="viewModel">Dados propostos.</param>
    /// <returns>Redirecionamento, formulário inválido ou negativa.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.PerfisEditar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Edit([FromRoute] int id, PerfilFormViewModel viewModel)
    {
        if (id <= 0 || id != viewModel.Id) return BadRequest();
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var perfil = await _context.Perfis.Include(p => p.PerfilPermissoes).SingleOrDefaultAsync(p => p.Id == id, Ct);
        if (perfil is null) return NotFound();
        var estados = await _seguranca.ObterPerfisAsync(Ct);
        if (!estados.TryGetValue(id, out var alvo) || !R.PodeEditarPerfil(ator, alvo)) return Forbid();
        viewModel.Nome = (viewModel.Nome ?? "").Trim();
        viewModel.EhSistema = perfil.EhSistema;
        ModelState.Remove(nameof(viewModel.EhSistema));
        // Preserva os nomes dos perfis padrão e suas identidades reservadas no seed.
        if (perfil.EhSistema && !string.Equals(perfil.Nome, viewModel.Nome, StringComparison.Ordinal)) return Forbid();
        if (!perfil.EhSistema && R.NomeReservado(viewModel.Nome)) ModelState.AddModelError("Nome", "Este nome é reservado pelo sistema.");
        await ValidarNomeAsync(viewModel.Nome, id);
        var ids = await ValidarConcessoesAsync(viewModel, ator);
        if (ids is null) return Forbid();
        if (!ModelState.IsValid)
        { await CarregarPermissoesAsync(viewModel, ator); return View(viewModel); }

        perfil.Nome = viewModel.Nome; perfil.Descricao = viewModel.Descricao?.Trim(); perfil.Ativo = viewModel.Ativo;
        // Atualiza apenas o delta de vínculos: evita remover e reinserir a mesma chave composta.
        var anteriores = perfil.PerfilPermissoes.Select(pp => pp.PermissaoId).ToHashSet();
        foreach (var pp in perfil.PerfilPermissoes.Where(pp => !ids.Contains(pp.PermissaoId)).ToList())
            _context.PerfilPermissoes.Remove(pp);
        foreach (var novo in ids.Where(n => !anteriores.Contains(n)))
            perfil.PerfilPermissoes.Add(new PerfilPermissao { PerfilId = id, PermissaoId = novo });
        perfil.VersaoSessao = Guid.NewGuid();
        await _context.SaveChangesAsync(Ct);
        TempData["Sucesso"] = "Perfil atualizado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Exibe confirmação de exclusão de um perfil personalizado e sem vínculos.</summary>
    /// <param name="id">ID do perfil.</param>
    /// <returns>Confirmação, 404 ou negativa.</returns>
    [HttpGet]
    [AutorizaPermissao(R.PerfisExcluir)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Delete(int id)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var perfil = await _context.Perfis.AsNoTracking().Include(p => p.Usuarios).Include(p => p.PerfilPermissoes)
            .SingleOrDefaultAsync(p => p.Id == id, Ct);
        if (perfil is null) return NotFound();
        var estados = await _seguranca.ObterPerfisAsync(Ct);
        if (perfil.EhSistema || !estados.TryGetValue(id, out var alvo) || !R.PodeEditarPerfil(ator, alvo)) return Forbid();
        if (perfil.Usuarios.Any())
        { TempData["Erro"] = "O perfil possui usuários vinculados e não pode ser excluído."; return RedirectToAction(nameof(Index)); }
        return View(new PerfilIndexViewModel { Id = id, Nome = perfil.Nome, Descricao = perfil.Descricao,
            Ativo = perfil.Ativo, EhSistema = perfil.EhSistema, QuantidadeUsuarios = perfil.Usuarios.Count,
            QuantidadePermissoes = perfil.PerfilPermissoes.Count });
    }

    /// <summary>Exclui perfil personalizado após verificar novamente suas dependências.</summary>
    /// <param name="id">ID na rota.</param>
    /// <returns>Redirecionamento, 404 ou negativa.</returns>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.PerfisExcluir)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        if (id <= 0) return BadRequest();
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var perfil = await _context.Perfis.Include(p => p.Usuarios).SingleOrDefaultAsync(p => p.Id == id, Ct);
        if (perfil is null) return NotFound();
        var estados = await _seguranca.ObterPerfisAsync(Ct);
        if (perfil.EhSistema || !estados.TryGetValue(id, out var alvo) || !R.PodeEditarPerfil(ator, alvo)) return Forbid();
        if (perfil.Usuarios.Any())
        { TempData["Erro"] = "O perfil possui usuários vinculados e não pode ser excluído."; return RedirectToAction(nameof(Index)); }
        _context.Perfis.Remove(perfil);
        await _context.SaveChangesAsync(Ct);
        TempData["Sucesso"] = "Perfil excluído com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidarNomeAsync(string nome, int? id)
    {
        if (string.IsNullOrWhiteSpace(nome)) ModelState.AddModelError("Nome", "Informe o nome do perfil.");
        var normalizado = nome.ToLowerInvariant();
        if (await _context.Perfis.AnyAsync(p => (!id.HasValue || p.Id != id.Value) && p.Nome.Trim().ToLower() == normalizado, Ct))
            ModelState.AddModelError("Nome", "Já existe um perfil com este nome.");
    }

    // IDs e códigos são consultados no servidor; campos Modulos/EhSistema do POST nunca concedem direitos.
    private async Task<HashSet<int>?> ValidarConcessoesAsync(PerfilFormViewModel model, AtorAdministrativo ator)
    {
        var ids = (model.PermissoesSelecionadas ?? new List<int>()).ToHashSet();
        if (ids.Contains(0) || ids.Any(i => i < 0)) return null;
        var codigos = await _context.Permissoes.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => p.Codigo).ToListAsync(Ct);
        if (codigos.Count != ids.Count || !R.PodeConceder(ator, codigos)) return null;
        return ids;
    }

    private async Task CarregarPermissoesAsync(PerfilFormViewModel model, AtorAdministrativo ator)
    {
        var permissoes = await _context.Permissoes.AsNoTracking().OrderBy(p => p.Modulo).ThenBy(p => p.Ordem).ToListAsync(Ct);
        var selecionadas = (model.PermissoesSelecionadas ?? new List<int>()).ToHashSet();
        model.Modulos = permissoes.Where(p => R.PodeConceder(ator, new[] { p.Codigo })).GroupBy(p => p.Modulo)
            .Select(g => new ModuloPermissoesViewModel { NomeModulo = g.Key,
                Permissoes = g.Select(p => new PermissaoCheckboxViewModel { Id = p.Id, Codigo = p.Codigo,
                    Nome = p.Nome, Descricao = p.Descricao, Selecionada = selecionadas.Contains(p.Id) }).ToList() }).ToList();
    }
}
