using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Infrastructure.Models.Enums;
using SupermercadoEstoque.Web.ViewModels;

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
                // Busca o usuário pelo email
                var usuario = await _context.Usuarios
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == model.Email.ToLower());

                // Verifica se o usuário existe
                if (usuario == null)
                {
                    _logger.LogWarning("Tentativa de login com email não cadastrado: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
                    return View(model);
                }

                // Verifica se o usuário está ativo
                if (!usuario.Ativo)
                {
                    _logger.LogWarning("Tentativa de login com usuário inativo: {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "Usuário inativo. Entre em contato com o administrador.");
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
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nome),
            new Claim(ClaimTypes.Email, usuario.Email),
            new Claim(ClaimTypes.Role, usuario.Perfil.ToString()),
            new Claim("Perfil", usuario.Perfil.ToString()),
            new Claim("PerfilId", ((int)usuario.Perfil).ToString())
        };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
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

                // Realiza o login
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    claimsPrincipal,
                    authProperties);

                // Atualiza último acesso
                usuario.UltimoAcesso = DateTime.Now;
                await _context.SaveChangesAsync();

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
            ViewBag.ReturnUrl = returnUrl;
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
            // Usando BCrypt para verificação de senha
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
    }
}
