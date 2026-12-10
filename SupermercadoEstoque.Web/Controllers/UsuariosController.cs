using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Authorization;
using SupermercadoEstoque.Web.Filters;
using SupermercadoEstoque.Web.ViewModels;
using R = SupermercadoEstoque.Web.Authorization.RegrasAdministrativas;

namespace SupermercadoEstoque.Web.Controllers;

/// <summary>Gerencia usuários por operação e valida os privilégios do alvo e do destino.</summary>
/// <remarks>Todos os POSTs são serializados pelo filtro administrativo. Não há exclusão física de usuários.</remarks>
[Authorize]
[AutorizaPermissao(R.UsuariosVisualizar)]
[TypeFilter(typeof(TransacaoAdministrativaFilter))]
public class UsuariosController : Controller
{
    private readonly SupermercadoEstoqueDbContext _context;
    private readonly ILogger<UsuariosController> _logger;
    private readonly SegurancaAdministrativa _seguranca;
    private CancellationToken Ct => HttpContext.RequestAborted;

    /// <summary>Inicializa o controller com o contexto canônico e a autorização central.</summary>
    /// <param name="context">Contexto compartilhado com o filtro.</param>
    /// <param name="logger">Registro operacional.</param>
    /// <param name="permissoes">Serviço central da NUC-01.</param>
    public UsuariosController(SupermercadoEstoqueDbContext context,
        ILogger<UsuariosController> logger, IServicoPermissoes permissoes)
    { _context = context; _logger = logger; _seguranca = new(context, permissoes); }

    /// <summary>Lista usuários com filtros de nome, e-mail, perfil e estado.</summary>
    /// <param name="filtro">Texto de busca opcional.</param>
    /// <param name="perfilId">Perfil opcional.</param>
    /// <param name="ativo">Estado opcional.</param>
    /// <returns>Listagem autorizada.</returns>
    [HttpGet]
    public async Task<IActionResult> Index(string? filtro, int? perfilId, bool? ativo)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var perfis = await _seguranca.ObterPerfisAsync(Ct);
        var query = _context.Usuarios.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var texto = filtro.Trim().ToLowerInvariant();
            query = query.Where(u => u.Nome.ToLower().Contains(texto) || u.Email.ToLower().Contains(texto));
        }
        if (perfilId.HasValue) query = query.Where(u => u.PerfilId == perfilId.Value);
        if (ativo.HasValue) query = query.Where(u => u.Ativo == ativo.Value);
        var usuarios = await query.OrderBy(u => u.Nome).Select(u => new UsuarioListViewModel
        {
            Id = u.Id, Nome = u.Nome, Email = u.Email, PerfilId = u.PerfilId,
            PerfilNome = u.Perfil.Nome, Ativo = u.Ativo, DataCriacao = u.DataCriacao,
            UltimoAcesso = u.UltimoAcesso, PrimeiroAcesso = u.PrimeiroAcesso
        }).ToListAsync(Ct);
        ViewBag.Filtro = filtro;
        ViewBag.PerfilIdSelecionado = perfilId;
        ViewBag.AtivoSelecionado = ativo;
        ViewBag.Perfis = new SelectList(perfis.Values.OrderBy(p => p.Nome), "Id", "Nome", perfilId);
        ViewBag.PodeCriar = ator.Tem(R.UsuariosCriar) && ator.Tem(R.AlterarPermissoes);
        ViewBag.Editaveis = usuarios.Where(u => ator.Tem(R.UsuariosEditar) &&
            perfis.TryGetValue(u.PerfilId, out var p) && R.PodeGerenciar(ator, p)).Select(u => u.Id).ToHashSet();
        ViewBag.Redefiniveis = usuarios.Where(u => u.Id != ator.UsuarioId && PodeRedefinir(ator) &&
            perfis.TryGetValue(u.PerfilId, out var p) && R.PodeGerenciar(ator, p)).Select(u => u.Id).ToHashSet();
        return View(usuarios);
    }

    /// <summary>Exibe o formulário de criação, limitado aos perfis atribuíveis.</summary>
    /// <returns>Formulário ou negativa de acesso.</returns>
    [HttpGet]
    [AutorizaPermissao(R.UsuariosCriar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Create()
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        PrepararFormulario(ator, await _seguranca.ObterPerfisAsync(Ct), null, null);
        return View(new CriarUsuarioViewModel());
    }

    /// <summary>Cria conta com perfil ativo e concessões dentro do limite do operador.</summary>
    /// <param name="model">Dados validados do formulário.</param>
    /// <returns>Redirecionamento, formulário inválido ou negativa.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.UsuariosCriar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> Create(CriarUsuarioViewModel model)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var perfis = await _seguranca.ObterPerfisAsync(Ct);
        if (!model.Ativo && !ator.Tem(R.UsuariosDesativar)) return Forbid();
        if (!perfis.TryGetValue(model.PerfilId, out var destino) || !destino.Ativo)
            ModelState.AddModelError("PerfilId", "Selecione um perfil ativo e válido.");
        else if (!R.PodeAtribuir(ator, destino)) return Forbid();
        var nome = (model.Nome ?? "").Trim();
        var email = (model.Email ?? "").Trim().ToLowerInvariant();
        if (nome.Length < 3) ModelState.AddModelError("Nome", "Informe um nome válido.");
        if (Encoding.UTF8.GetByteCount(model.Senha ?? "") > 72)
            ModelState.AddModelError("Senha", "A senha deve ter no máximo 72 bytes (limite do BCrypt).");
        if (await _context.Usuarios.AnyAsync(u => u.Email.Trim().ToLower() == email, Ct))
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        if (!ModelState.IsValid)
        { PrepararFormulario(ator, perfis, model.PerfilId, null); return View(model); }

        // Nunca receber hash, ID, versão ou privilégios diretamente do cliente.
        var usuario = new Usuario { Nome = nome, Email = email,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(model.Senha), PerfilId = model.PerfilId,
            Ativo = model.Ativo, PrimeiroAcesso = true, VersaoSessao = Guid.NewGuid(), DataCriacao = DateTime.Now };
        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync(Ct);
        _logger.LogInformation("Criação de usuário {UsuarioId} solicitada por {AtorId}.", usuario.Id, ator.UsuarioId);
        TempData["Sucesso"] = $"Usuário '{usuario.Nome}' criado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Exibe o formulário de edição de um usuário gerenciável.</summary>
    /// <param name="id">ID na rota.</param>
    /// <returns>Formulário, 404 ou negativa.</returns>
    [HttpGet]
    [AutorizaPermissao(R.UsuariosEditar)]
    public async Task<IActionResult> Edit(int id)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var u = await _context.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, Ct);
        if (u is null) return NotFound();
        var perfis = await _seguranca.ObterPerfisAsync(Ct);
        if (!PodeGerenciar(ator, u, perfis)) return Forbid();
        PrepararFormulario(ator, perfis, u.PerfilId, u);
        return View(new EditarUsuarioViewModel { Id = u.Id, Nome = u.Nome, Email = u.Email,
            PerfilId = u.PerfilId, Ativo = u.Ativo, DataCriacao = u.DataCriacao, UltimoAcesso = u.UltimoAcesso });
    }

    /// <summary>Atualiza dados cadastrais e verifica separadamente mudança de perfil e estado.</summary>
    /// <param name="id">ID da rota, independente do corpo recebido.</param>
    /// <param name="model">Dados propostos.</param>
    /// <returns>Redirecionamento, formulário inválido ou negativa.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.UsuariosEditar)]
    public async Task<IActionResult> Edit([FromRoute] int id, EditarUsuarioViewModel model)
    {
        if (id <= 0 || id != model.Id) return BadRequest();
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var u = await _context.Usuarios.SingleOrDefaultAsync(u => u.Id == id, Ct);
        if (u is null) return NotFound();
        var perfis = await _seguranca.ObterPerfisAsync(Ct);
        if (!PodeGerenciar(ator, u, perfis)) return Forbid();
        if (!R.MudancaPropriaPermitida(ator, id, u.PerfilId, model.PerfilId, model.Ativo)) return Forbid();
        var mudouPerfil = u.PerfilId != model.PerfilId;
        var reativando = !u.Ativo && model.Ativo;
        if (mudouPerfil && !ator.Tem(R.AlterarPermissoes)) return Forbid();
        if (u.Ativo != model.Ativo && !ator.Tem(R.UsuariosDesativar)) return Forbid();

        // Manter um vínculo existente não equivale a atribuir um novo perfil.
        // Uma conta suspensa pelo perfil pode ter seus dados corrigidos ou ser desativada.
        // Novas atribuições e reativações individuais continuam exigindo perfil ativo e delegável.
        if (mudouPerfil || reativando)
        {
            if (!perfis.TryGetValue(model.PerfilId, out var destino) || !destino.Ativo)
                ModelState.AddModelError("PerfilId", "Selecione um perfil ativo para alterar o perfil ou reativar a conta.");
            else if (!R.PodeAtribuir(ator, destino)) return Forbid();
        }
        var nome = (model.Nome ?? "").Trim();
        var email = (model.Email ?? "").Trim().ToLowerInvariant();
        if (nome.Length < 3) ModelState.AddModelError("Nome", "Informe um nome válido.");
        if (await _context.Usuarios.AnyAsync(x => x.Id != id && x.Email.Trim().ToLower() == email, Ct))
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado para outro usuário.");
        if (!ModelState.IsValid)
        {
            // Dados de exibição não são aceitos do formulário.
            model.DataCriacao = u.DataCriacao; model.UltimoAcesso = u.UltimoAcesso;
            PrepararFormulario(ator, perfis, model.PerfilId, u); return View(model);
        }
        u.Nome = nome; u.Email = email; u.PerfilId = model.PerfilId; u.Ativo = model.Ativo;
        u.DataAtualizacao = DateTime.Now; u.VersaoSessao = Guid.NewGuid();
        await _context.SaveChangesAsync(Ct);
        _logger.LogInformation("Edição de usuário {UsuarioId} solicitada por {AtorId}.", id, ator.UsuarioId);
        TempData["Sucesso"] = $"Usuário '{u.Nome}' atualizado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Exibe os dados de uma conta sem expor hash ou credenciais.</summary>
    /// <param name="id">ID do usuário.</param>
    /// <returns>Detalhes ou 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var u = await _context.Usuarios.AsNoTracking().Include(u => u.Perfil).SingleOrDefaultAsync(u => u.Id == id, Ct);
        if (u is null) return NotFound();
        var perfis = await _seguranca.ObterPerfisAsync(Ct);
        var gerenciavel = PodeGerenciar(ator, u, perfis);
        ViewBag.PodeEditar = gerenciavel && ator.Tem(R.UsuariosEditar);
        ViewBag.PodeRedefinir = gerenciavel && id != ator.UsuarioId && PodeRedefinir(ator);
        ViewBag.PodeAlternar = PodeAlternarStatus(ator, u, perfis);
        return View(new UsuarioListViewModel { Id = u.Id, Nome = u.Nome, Email = u.Email,
            PerfilId = u.PerfilId, PerfilNome = u.Perfil.Nome, Ativo = u.Ativo,
            DataCriacao = u.DataCriacao, UltimoAcesso = u.UltimoAcesso, PrimeiroAcesso = u.PrimeiroAcesso });
    }

    /// <summary>Exibe a redefinição administrativa de senha de outra conta gerenciável.</summary>
    /// <param name="id">ID do usuário.</param>
    /// <returns>Formulário, 404 ou negativa.</returns>
    [HttpGet]
    [AutorizaPermissao(R.UsuariosEditar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> RedefinirSenha(int id)
    {
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var u = await _context.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, Ct);
        if (u is null) return NotFound();
        if (id == ator.UsuarioId || !PodeGerenciar(ator, u, await _seguranca.ObterPerfisAsync(Ct))) return Forbid();
        return View(new RedefinirSenhaViewModel { Id = id, Nome = u.Nome, Email = u.Email, ForcarTrocaSenha = true });
    }

    /// <summary>Redefine senha autorizada e revoga as sessões do alvo.</summary>
    /// <param name="id">ID da rota.</param>
    /// <param name="model">Dados da nova senha.</param>
    /// <returns>Redirecionamento, formulário inválido ou negativa.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.UsuariosEditar)]
    [AutorizaPermissao(R.AlterarPermissoes)]
    public async Task<IActionResult> RedefinirSenha([FromRoute] int id, RedefinirSenhaViewModel model)
    {
        if (id <= 0 || id != model.Id) return BadRequest();
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var u = await _context.Usuarios.SingleOrDefaultAsync(u => u.Id == id, Ct);
        if (u is null) return NotFound();
        if (id == ator.UsuarioId || !PodeGerenciar(ator, u, await _seguranca.ObterPerfisAsync(Ct))) return Forbid();
        model.Nome = u.Nome; model.Email = u.Email; model.ForcarTrocaSenha = true;
        ModelState.Remove(nameof(model.Nome)); ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.ForcarTrocaSenha));
        if (Encoding.UTF8.GetByteCount(model.NovaSenha ?? "") > 72)
            ModelState.AddModelError("NovaSenha", "A senha deve ter no máximo 72 bytes (limite do BCrypt).");
        if (!ModelState.IsValid) return View(model);
        u.SenhaHash = BCrypt.Net.BCrypt.HashPassword(model.NovaSenha);
        // A redefinição administrativa sempre exige que o titular escolha sua própria senha.
        u.PrimeiroAcesso = true; u.DataAtualizacao = DateTime.Now; u.VersaoSessao = Guid.NewGuid();
        await _context.SaveChangesAsync(Ct);
        _logger.LogInformation("Redefinição de senha de {UsuarioId} solicitada por {AtorId}.", id, ator.UsuarioId);
        TempData["Sucesso"] = $"Senha do usuário '{u.Nome}' redefinida com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Altera o status de outra conta, mantendo a revogação de sessão.</summary>
    /// <param name="id">ID do alvo na rota ou corpo do formulário AJAX.</param>
    /// <returns>JSON para AJAX ou redirecionamento para formulário normal.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [AutorizaPermissao(R.UsuariosDesativar)]
    public async Task<IActionResult> AlternarStatus(int id)
    {
        if (id <= 0) return BadRequest();
        // O endpoint anterior aceitava id no formulário AJAX. Rejeita conflito com a rota.
        if (RouteData.Values.TryGetValue("id", out var valor) && valor is not null &&
            (!int.TryParse(valor.ToString(), out var rotaId) || rotaId != id)) return BadRequest();
        var ator = await _seguranca.ObterAtorAsync(User, Ct);
        if (ator is null) return Challenge();
        var u = await _context.Usuarios.SingleOrDefaultAsync(u => u.Id == id, Ct);
        if (u is null) return NotFound();
        var perfis = await _seguranca.ObterPerfisAsync(Ct);
        if (!PodeAlternarStatus(ator, u, perfis)) return Forbid();
        u.Ativo = !u.Ativo; u.DataAtualizacao = DateTime.Now; u.VersaoSessao = Guid.NewGuid();
        await _context.SaveChangesAsync(Ct);
        _logger.LogInformation("Alteração de status de {UsuarioId} solicitada por {AtorId}.", id, ator.UsuarioId);
        var mensagem = $"Usuário {(u.Ativo ? "ativado" : "desativado")} com sucesso!";
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { success = true, ativo = u.Ativo, message = mensagem });
        TempData["Sucesso"] = mensagem;
        return RedirectToAction(nameof(Index));
    }

    // A interface nunca decide privilégios: essas mesmas regras são repetidas no POST.
    private static bool PodeRedefinir(AtorAdministrativo ator) => ator.Tem(R.UsuariosEditar) && ator.Tem(R.AlterarPermissoes);
    private static bool PodeGerenciar(AtorAdministrativo ator, Usuario u, Dictionary<int, PerfilAdministrativo> perfis) =>
        perfis.TryGetValue(u.PerfilId, out var perfil) && R.PodeGerenciar(ator, perfil);

    /// <summary>Aplica a mesma regra de alteração de status na interface e no endpoint POST.</summary>
    /// <param name="ator">Operador autenticado e revalidado.</param>
    /// <param name="u">Conta persistida que receberá a alteração.</param>
    /// <param name="perfis">Perfis consultados no servidor.</param>
    /// <returns>Verdadeiro se a suspensão ou reativação é autorizada.</returns>
    /// <remarks>Suspender uma conta vinculada a perfil inativo é permitido; reativá-la exige perfil ativo.</remarks>
    private static bool PodeAlternarStatus(AtorAdministrativo ator, Usuario u,
        Dictionary<int, PerfilAdministrativo> perfis) =>
        u.Id != ator.UsuarioId && ator.Tem(R.UsuariosDesativar) &&
        PodeGerenciar(ator, u, perfis) &&
        (u.Ativo || (perfis.TryGetValue(u.PerfilId, out var destino) && R.PodeAtribuir(ator, destino)));

    private void PrepararFormulario(AtorAdministrativo ator, Dictionary<int, PerfilAdministrativo> perfis,
        int? selecionado, Usuario? atual)
    {
        var podePerfil = ator.Tem(R.AlterarPermissoes) && (atual is null || atual.Id != ator.UsuarioId);
        var podeStatus = ator.Tem(R.UsuariosDesativar) && (atual is null || atual.Id != ator.UsuarioId);
        var opcoes = perfis.Values.Where(p => (podePerfil && R.PodeAtribuir(ator, p)) ||
            (atual is not null && p.Id == atual.PerfilId)).OrderBy(p => p.Nome);
        ViewBag.Perfis = new SelectList(opcoes, "Id", "Nome", selecionado);
        ViewBag.PodePerfil = podePerfil; ViewBag.PodeStatus = podeStatus;
        ViewBag.PodeRedefinir = atual is not null && atual.Id != ator.UsuarioId && PodeRedefinir(ator);
    }
}
