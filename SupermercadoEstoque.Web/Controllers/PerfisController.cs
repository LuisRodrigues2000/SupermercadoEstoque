using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.ViewModels.Perfis;

namespace SupermercadoEstoque.Web.Controllers;

[Authorize]
public class PerfisController : Controller
{
    private readonly SupermercadoEstoqueDbContext _context;

    public PerfisController(SupermercadoEstoqueDbContext context)
    {
        _context = context;
    }

    // GET: Perfis
    public async Task<IActionResult> Index()
    {
        var perfis = await _context.Perfis
            .Select(p => new PerfilIndexViewModel
            {
                Id = p.Id,
                Nome = p.Nome,
                Descricao = p.Descricao,
                Ativo = p.Ativo,
                EhSistema = p.EhSistema,
                QuantidadeUsuarios = p.Usuarios.Count,
                QuantidadePermissoes = p.PerfilPermissoes.Count
            })
            .OrderBy(p => p.Nome)
            .ToListAsync();

        return View(perfis);
    }

    // GET: Perfis/Create
    public async Task<IActionResult> Create()
    {
        var viewModel = new PerfilFormViewModel();
        await CarregarPermissoesAsync(viewModel);
        return View(viewModel);
    }

    // POST: Perfis/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PerfilFormViewModel viewModel)
    {
        if (await _context.Perfis.AnyAsync(p => p.Nome == viewModel.Nome))
        {
            ModelState.AddModelError("Nome", "Já existe um perfil com este nome");
        }

        if (!ModelState.IsValid)
        {
            await CarregarPermissoesAsync(viewModel);
            return View(viewModel);
        }

        var perfil = new Perfil
        {
            Nome = viewModel.Nome,
            Descricao = viewModel.Descricao,
            Ativo = viewModel.Ativo,
            EhSistema = false,
            DataCriacao = DateTime.Now
        };

        // Adiciona permissões selecionadas
        foreach (var permissaoId in viewModel.PermissoesSelecionadas)
        {
            perfil.PerfilPermissoes.Add(new PerfilPermissao
            {
                PermissaoId = permissaoId
            });
        }

        _context.Perfis.Add(perfil);
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Perfil criado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    // GET: Perfis/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var perfil = await _context.Perfis
            .Include(p => p.PerfilPermissoes)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (perfil == null)
            return NotFound();

        var viewModel = new PerfilFormViewModel
        {
            Id = perfil.Id,
            Nome = perfil.Nome,
            Descricao = perfil.Descricao,
            Ativo = perfil.Ativo,
            EhSistema = perfil.EhSistema,
            PermissoesSelecionadas = perfil.PerfilPermissoes.Select(pp => pp.PermissaoId).ToList()
        };

        await CarregarPermissoesAsync(viewModel);
        return View(viewModel);
    }

    // POST: Perfis/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PerfilFormViewModel viewModel)
    {
        if (id != viewModel.Id)
            return NotFound();

        if (await _context.Perfis.AnyAsync(p => p.Nome == viewModel.Nome && p.Id != id))
        {
            ModelState.AddModelError("Nome", "Já existe um perfil com este nome");
        }

        if (!ModelState.IsValid)
        {
            await CarregarPermissoesAsync(viewModel);
            return View(viewModel);
        }

        var perfil = await _context.Perfis
            .Include(p => p.PerfilPermissoes)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (perfil == null)
            return NotFound();

        // Atualiza dados básicos

        perfil.Nome = viewModel.Nome;
        perfil.Descricao = viewModel.Descricao;
        perfil.Ativo = viewModel.Ativo;

        // Invalida todas as sessões associadas a este perfil.
        perfil.VersaoSessao = Guid.NewGuid();

        // Atualiza permissões - remove as antigas e adiciona as novas
        perfil.PerfilPermissoes.Clear();
        foreach (var permissaoId in viewModel.PermissoesSelecionadas)
        {
            perfil.PerfilPermissoes.Add(new PerfilPermissao
            {
                PerfilId = perfil.Id,
                PermissaoId = permissaoId
            });
        }

        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Perfil atualizado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    // GET: Perfis/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var perfil = await _context.Perfis
            .Include(p => p.Usuarios)
            .Include(p => p.PerfilPermissoes)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (perfil == null)
            return NotFound();

        var viewModel = new PerfilIndexViewModel
        {
            Id = perfil.Id,
            Nome = perfil.Nome,
            Descricao = perfil.Descricao,
            Ativo = perfil.Ativo,
            EhSistema = perfil.EhSistema,
            QuantidadeUsuarios = perfil.Usuarios.Count,
            QuantidadePermissoes = perfil.PerfilPermissoes.Count
        };

        return View(viewModel);
    }

    // POST: Perfis/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var perfil = await _context.Perfis
            .Include(p => p.Usuarios)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (perfil == null)
            return NotFound();

        if (perfil.EhSistema)
        {
            TempData["Erro"] = "Não é possível excluir um perfil de sistema";
            return RedirectToAction(nameof(Index));
        }

        if (perfil.Usuarios.Any())
        {
            TempData["Erro"] = $"Não é possível excluir o perfil. Existem {perfil.Usuarios.Count} usuário(s) vinculado(s)";
            return RedirectToAction(nameof(Index));
        }

        _context.Perfis.Remove(perfil);
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Perfil excluído com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    // Método auxiliar para carregar permissões agrupadas por módulo
    private async Task CarregarPermissoesAsync(PerfilFormViewModel viewModel)
    {
        var permissoes = await _context.Permissoes
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Ordem)
            .ToListAsync();

        viewModel.Modulos = permissoes
            .GroupBy(p => p.Modulo)
            .Select(g => new ModuloPermissoesViewModel
            {
                NomeModulo = g.Key,
                Permissoes = g.Select(p => new PermissaoCheckboxViewModel
                {
                    Id = p.Id,
                    Codigo = p.Codigo,
                    Nome = p.Nome,
                    Descricao = p.Descricao,
                    Selecionada = viewModel.PermissoesSelecionadas.Contains(p.Id)
                }).ToList()
            })
            .ToList();
    }
}
