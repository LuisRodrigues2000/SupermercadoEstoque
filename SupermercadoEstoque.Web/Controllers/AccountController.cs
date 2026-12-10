using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Models.ViewModels;
using SupermercadoEstoque.Web.ViewModels;
using SupermercadoEstoque.Web.Authorization;

namespace SupermercadoEstoque.Web.Controllers
{
    /// <summary>
    /// Controller responsável pela autenticação e gerenciamento de sessão
    /// </summary>
    public class AccountController : Controller
    {
        private readonly SupermercadoEstoqueDbContext _context;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            SupermercadoEstoqueDbContext context,
            ILogger<AccountController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ================================
        // LOGIN
        // ================================

        /// <summary>
        /// Exibe a tela de login
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            // Se já está logado, redireciona para home
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            var model = new LoginViewModel
            {
                ReturnUrl = returnUrl
            };

            return View(model);
        }

        /// <summary>
        /// Processa o login do usuário
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Busca o usuário pelo email, incluindo o Perfil
                var usuario = await _context.Usuarios
                    .Include(u => u.Perfil)
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == model.Email.ToLower());

                // Verifica se o usuário existe
                if (usuario == null)
                {
                    _logger.LogWarning("Tentativa de login com email não cadastrado: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
                    return View(model);
                }

                // Verifica se o usuário está ativo
                if (!usuario.Ativo || usuario.DataArquivamentoUtc != null)
                {
                    _logger.LogWarning("Tentativa de login com usuário inativo: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "Usuário inativo. Entre em contato com o administrador.");
                    return View(model);
                }

                // Verifica se o perfil está ativo
                if (!usuario.Perfil.Ativo)
                {
                    _logger.LogWarning("Tentativa de login com perfil inativo: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "Seu perfil de acesso está inativo. Entre em contato com o administrador.");
                    return View(model);
                }

                // Verifica a senha
                if (!VerificarSenha(model.Senha, usuario.SenhaHash))
                {
                    _logger.LogWarning("Tentativa de login com senha incorreta: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
                    return View(model);
                }


                // Cria as claims do usuário
                var claims = new List<Claim>
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        usuario.Id.ToString()),

                    new Claim(
                        ClaimTypes.Name,
                        usuario.Nome),

                    new Claim(
                        ClaimTypes.Email,
                        usuario.Email),

                    new Claim(
                        ClaimTypes.Role,
                        usuario.Perfil.Nome),

                    new Claim(
                        "Perfil",
                        usuario.Perfil.Nome),

                    new Claim(
                        "PerfilId",
                        usuario.PerfilId.ToString()),

                    new Claim(
                        ValidadorSessao.ClaimVersaoUsuario,
                        usuario.VersaoSessao.ToString("D")),

                    new Claim(
                        ValidadorSessao.ClaimVersaoPerfil,
                        usuario.Perfil.VersaoSessao.ToString("D"))
                };

                // Cria a identidade autenticada
                var claimsIdentity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme);

                // Cria o principal autenticado
                var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                // Configurações do cookie
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = model.LembrarMe,

                    ExpiresUtc = model.LembrarMe
                        ? DateTimeOffset.UtcNow.AddDays(30)
                        : DateTimeOffset.UtcNow.AddHours(8),

                    AllowRefresh = true
                };

                // Registra o acesso antes de emitir o cookie. A condição é atômica no banco:
                // uma exclusão, arquivamento ou revogação concorrente invalida esta tentativa.
                var registrados = await CicloVidaUsuarios.RegistrarAcessoAsync(_context, usuario.Id,
                    usuario.PerfilId, usuario.VersaoSessao, usuario.Perfil.VersaoSessao,
                    DateTime.Now, HttpContext.RequestAborted);
                if (registrados != 1)
                {
                    ModelState.AddModelError(string.Empty, "O acesso foi alterado. Tente entrar novamente.");
                    return View(model);
                }

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    claimsPrincipal,
                    authProperties);

                _logger.LogInformation("Usuário {Email} logou com sucesso.", usuario.Email);

                // Redireciona para a URL de retorno ou para a Home
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar login para {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "Ocorreu um erro ao processar o login. Tente novamente.");
                return View(model);
            }
        }

        // ================================
        // LOGOUT
        // ================================

        /// <summary>
        /// Realiza o logout do usuário
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userName = User.Identity?.Name;

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            _logger.LogInformation("Usuário {UserName} realizou logout.", userName);

            return RedirectToAction("Login");
        }

        // ================================
        // ACESSO NEGADO
        // ================================

        /// <summary>
        /// Exibe a página de acesso negado
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied(string? returnUrl = null)
        {
            Response.StatusCode =
                Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden;

            ViewBag.ReturnUrl =
                Url.IsLocalUrl(returnUrl) ? returnUrl : null;

            return View();
        }

        // ================================
        // ESQUECI MINHA SENHA (Placeholder para implementação futura)
        // ================================

        /// <summary>
        /// Exibe a tela de recuperação de senha
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult EsqueciSenha()
        {
            return View();
        }

        /// <summary>
        /// Processa a solicitação de recuperação de senha
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult EsqueciSenha(string email)
        {
            // TODO: Implementar lógica de recuperação de senha
            TempData["Mensagem"] = "Se o e-mail informado estiver cadastrado, você receberá as instruções para redefinir sua senha.";
            return RedirectToAction("Login");
        }

        // ================================
        // MÉTODOS AUXILIARES
        // ================================

        /// <summary>
        /// Verifica se a senha informada corresponde ao hash armazenado
        /// </summary>
        private bool VerificarSenha(string senha, string senhaHash)
        {
            try
            {
                return BCrypt.Net.BCrypt.Verify(senha, senhaHash);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Gera o hash de uma senha usando BCrypt
        /// </summary>
        public static string GerarHashSenha(string senha)
        {
            return BCrypt.Net.BCrypt.HashPassword(senha, BCrypt.Net.BCrypt.GenerateSalt(11));
        }

        /// <summary>
        /// Exibe a tela de alteração de senha
        /// </summary>
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> AlterarSenha()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login");
            }

            var usuario = await _context.Usuarios.FindAsync(int.Parse(userId));

            if (usuario == null || !usuario.Ativo || usuario.DataArquivamentoUtc != null)
            {
                return RedirectToAction("Login");
            }

            var model = new AlterarSenhaViewModel
            {
                PrimeiroAcesso = usuario.PrimeiroAcesso
            };

            return View(model);
        }

        /// <summary>
        /// Processa a alteração de senha
        /// </summary>
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlterarSenha(AlterarSenhaViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login");
                }

                var usuario = await _context.Usuarios.FindAsync(int.Parse(userId));

                if (usuario == null || !usuario.Ativo || usuario.DataArquivamentoUtc != null)
                {
                    return RedirectToAction("Login");
                }

                // Verifica a senha atual
                if (!BCrypt.Net.BCrypt.Verify(model.SenhaAtual, usuario.SenhaHash))
                {
                    ModelState.AddModelError("SenhaAtual", "Senha atual incorreta.");
                    model.PrimeiroAcesso = usuario.PrimeiroAcesso;
                    return View(model);
                }

                // Verifica se a nova senha é diferente da atual
                if (BCrypt.Net.BCrypt.Verify(model.NovaSenha, usuario.SenhaHash))
                {
                    ModelState.AddModelError("NovaSenha", "A nova senha deve ser diferente da senha atual.");
                    model.PrimeiroAcesso = usuario.PrimeiroAcesso;
                    return View(model);
                }


                // Atualiza a senha
                usuario.SenhaHash =
                    BCrypt.Net.BCrypt.HashPassword(model.NovaSenha);

                usuario.PrimeiroAcesso = false;
                usuario.DataAtualizacao = DateTime.Now;

                // Invalida todas as sessões anteriores
                usuario.VersaoSessao = Guid.NewGuid();

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Usuário {Email} alterou a senha com sucesso.",
                    usuario.Email);

                // Encerra também a sessão atual
                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                TempData["Sucesso"] =
                    "Senha alterada com sucesso! Entre novamente.";

                return RedirectToAction(nameof(Login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao alterar senha.");
                ModelState.AddModelError(string.Empty, "Ocorreu um erro ao alterar a senha. Tente novamente.");
                return View(model);
            }
        }
    }
}
