using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Infrastructure.Models.Enums;
using SupermercadoEstoque.Web.Authorization;
using SupermercadoEstoque.Web.Models.ViewModels;
using SupermercadoEstoque.Web.ViewModels;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller para gestão de usuários - Apenas Administrador
    /// </summary>
    [Authorize(Policy = PoliticasAutorizacao.PodeGerenciarUsuarios)]
    public class UsuariosController : Controller
    {
        private readonly SupermercadoEstoqueDbContext _context;
        private readonly ILogger<UsuariosController> _logger;

        public UsuariosController(
            SupermercadoEstoqueDbContext context,
            ILogger<UsuariosController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Lista todos os usuários
        /// </summary>
        public async Task<IActionResult> Index(string? filtro, Perfil? perfil, bool? ativo)
        {
            var query = _context.Usuarios.AsQueryable();

            // Filtro por texto (nome ou email)
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                filtro = filtro.ToLower();
                query = query.Where(u =>
                    u.Nome.ToLower().Contains(filtro) ||
                    u.Email.ToLower().Contains(filtro));
            }

            // Filtro por perfil
            if (perfil.HasValue)
            {
                query = query.Where(u => u.Perfil == perfil.Value);
            }

            // Filtro por status
            if (ativo.HasValue)
            {
                query = query.Where(u => u.Ativo == ativo.Value);
            }

            var usuarios = await query
                .OrderBy(u => u.Nome)
                .Select(u => new UsuarioListViewModel
                {
                    Id = u.Id,
                    Nome = u.Nome,
                    Email = u.Email,
                    Perfil = u.Perfil,
                    Ativo = u.Ativo,
                    DataCriacao = u.DataCriacao,
                    UltimoAcesso = u.UltimoAcesso,
                    PrimeiroAcesso = u.PrimeiroAcesso
                })
                .ToListAsync();

            // Manter filtros na view
            ViewBag.Filtro = filtro;
            ViewBag.PerfilSelecionado = perfil;
            ViewBag.AtivoSelecionado = ativo;
            ViewBag.Perfis = GetPerfisSelectList(perfil);

            return View(usuarios);
        }

        /// <summary>
        /// Exibe o formulário de criação
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Perfis = GetPerfisSelectList();
            return View(new CriarUsuarioViewModel());
        }

        /// <summary>
        /// Processa a criação do usuário
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CriarUsuarioViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }

            // Verifica se o e-mail já existe
            var emailExiste = await _context.Usuarios
                .AnyAsync(u => u.Email.ToLower() == model.Email.ToLower());

            if (emailExiste)
            {
                ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }

            try
            {
                var usuario = new Usuario
                {
                    Nome = model.Nome.Trim(),
                    Email = model.Email.Trim().ToLower(),
                    SenhaHash = BCrypt.Net.BCrypt.HashPassword(model.Senha),
                    Perfil = model.Perfil,
                    Ativo = model.Ativo,
                    DataCriacao = DateTime.Now,
                    PrimeiroAcesso = true // Sempre força troca de senha no primeiro login
                };

                _context.Usuarios.Add(usuario);
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Usuário {Email} criado pelo administrador {Admin}.",
                    usuario.Email,
                    User.FindFirstValue(ClaimTypes.Email));

                TempData["Sucesso"] = $"Usuário '{usuario.Nome}' criado com sucesso!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar usuário {Email}.", model.Email);
                ModelState.AddModelError(string.Empty, "Ocorreu um erro ao criar o usuário. Tente novamente.");
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }
        }

        /// <summary>
        /// Exibe o formulário de edição
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            var model = new EditarUsuarioViewModel
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil,
                Ativo = usuario.Ativo,
                DataCriacao = usuario.DataCriacao,
                UltimoAcesso = usuario.UltimoAcesso
            };

            ViewBag.Perfis = GetPerfisSelectList(usuario.Perfil);
            return View(model);
        }

        /// <summary>
        /// Processa a edição do usuário
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EditarUsuarioViewModel model)
        {
            if (id != model.Id)
            {
                TempData["Erro"] = "Requisição inválida.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }

            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            // Verifica se está tentando desativar o próprio usuário
            var usuarioLogadoId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (usuario.Id == usuarioLogadoId && !model.Ativo)
            {
                ModelState.AddModelError("Ativo", "Você não pode desativar seu próprio usuário.");
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }

            // Verifica se está tentando rebaixar o próprio perfil
            if (usuario.Id == usuarioLogadoId && model.Perfil != Perfil.Administrador)
            {
                ModelState.AddModelError("Perfil", "Você não pode alterar seu próprio perfil de Administrador.");
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }

            // Verifica se o e-mail já existe em outro usuário
            var emailExiste = await _context.Usuarios
                .AnyAsync(u => u.Email.ToLower() == model.Email.ToLower() && u.Id != id);

            if (emailExiste)
            {
                ModelState.AddModelError("Email", "Este e-mail já está cadastrado para outro usuário.");
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }

            try
            {
                usuario.Nome = model.Nome.Trim();
                usuario.Email = model.Email.Trim().ToLower();
                usuario.Perfil = model.Perfil;
                usuario.Ativo = model.Ativo;
                usuario.DataAtualizacao = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Usuário {Email} editado pelo administrador {Admin}.",
                    usuario.Email,
                    User.FindFirstValue(ClaimTypes.Email));

                TempData["Sucesso"] = $"Usuário '{usuario.Nome}' atualizado com sucesso!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao editar usuário {Id}.", id);
                ModelState.AddModelError(string.Empty, "Ocorreu um erro ao atualizar o usuário. Tente novamente.");
                ViewBag.Perfis = GetPerfisSelectList(model.Perfil);
                return View(model);
            }
        }

        /// <summary>
        /// Exibe detalhes do usuário
        /// </summary>
        public async Task<IActionResult> Details(int id)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (usuario == null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            var model = new UsuarioListViewModel
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil,
                Ativo = usuario.Ativo,
                DataCriacao = usuario.DataCriacao,
                UltimoAcesso = usuario.UltimoAcesso,
                PrimeiroAcesso = usuario.PrimeiroAcesso
            };

            return View(model);
        }

        /// <summary>
        /// Exibe o formulário de redefinição de senha
        /// </summary>
        public async Task<IActionResult> RedefinirSenha(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            var model = new RedefinirSenhaViewModel
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                ForcarTrocaSenha = true
            };

            return View(model);
        }

        /// <summary>
        /// Processa a redefinição de senha
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RedefinirSenha(RedefinirSenhaViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var usuario = await _context.Usuarios.FindAsync(model.Id);

            if (usuario == null)
            {
                TempData["Erro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(model.NovaSenha);
                usuario.PrimeiroAcesso = model.ForcarTrocaSenha;
                usuario.DataAtualizacao = DateTime.Now;

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Senha do usuário {Email} redefinida pelo administrador {Admin}.",
                    usuario.Email,
                    User.FindFirstValue(ClaimTypes.Email));

                TempData["Sucesso"] = $"Senha do usuário '{usuario.Nome}' redefinida com sucesso!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao redefinir senha do usuário {Id}.", model.Id);
                ModelState.AddModelError(string.Empty, "Ocorreu um erro ao redefinir a senha. Tente novamente.");
                return View(model);
            }
        }

        /// <summary>
        /// Alterna o status ativo/inativo do usuário (AJAX)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlternarStatus(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                return Json(new { success = false, message = "Usuário não encontrado." });
            }

            // Verifica se está tentando desativar o próprio usuário
            var usuarioLogadoId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (usuario.Id == usuarioLogadoId)
            {
                return Json(new { success = false, message = "Você não pode desativar seu próprio usuário." });
            }

            try
            {
                usuario.Ativo = !usuario.Ativo;
                usuario.DataAtualizacao = DateTime.Now;

                await _context.SaveChangesAsync();

                var status = usuario.Ativo ? "ativado" : "desativado";

                _logger.LogInformation(
                    "Usuário {Email} {Status} pelo administrador {Admin}.",
                    usuario.Email,
                    status,
                    User.FindFirstValue(ClaimTypes.Email));

                return Json(new
                {
                    success = true,
                    ativo = usuario.Ativo,
                    message = $"Usuário {status} com sucesso!"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao alternar status do usuário {Id}.", id);
                return Json(new { success = false, message = "Erro ao alterar status do usuário." });
            }
        }

        /// <summary>
        /// Retorna a lista de perfis para o dropdown
        /// </summary>
        private SelectList GetPerfisSelectList(Perfil? selecionado = null)
        {
            var perfis = Enum.GetValues<Perfil>()
                .Select(p => new { Value = (int)p, Text = p.ToString() })
                .ToList();

            return new SelectList(perfis, "Value", "Text", selecionado.HasValue ? (int)selecionado.Value : null);
        }
    }
}
