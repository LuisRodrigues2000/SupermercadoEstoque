using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Web.Filters;
using SupermercadoEstoque.Web.Authorization;

var builder = WebApplication.CreateBuilder(args);

// ================================
// CONFIGURAÇÃO DO BANCO DE DADOS
// ================================
builder.Services.AddDbContext<SupermercadoEstoqueDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ================================
// CONFIGURAÇÃO DE AUTENTICAÇÃO
// ================================

builder.Services.AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        options.Cookie.Name = "SupermercadoEstoque.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy =
            CookieSecurePolicy.SameAsRequest;

        // Revalida a sessão a cada requisição autenticada.
        options.Events.OnValidatePrincipal =
            ValidadorSessao.ValidarAsync;
    });

builder.Services.AddAuthorization();

// A autorização de operações usa exclusivamente o serviço central de permissões.

// ================================
// CONFIGURAÇÃO DO MVC
// ================================
builder.Services.AddControllersWithViews(options =>
{
    var policy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.Filters.Add(new AuthorizeFilter(policy));
    options.Filters.Add<PrimeiroAcessoFilter>();
});

// Registro do filtro de primeiro acesso como serviço
builder.Services.AddScoped<PrimeiroAcessoFilter>();
builder.Services.AddScoped<ServicoPermissoes>();
// A interface e o tipo concreto compartilham a mesma instância por requisição.
builder.Services.AddScoped<IServicoPermissoes>(services =>
    services.GetRequiredService<ServicoPermissoes>());

var app = builder.Build();


// ================================
// INICIALIZAÇÃO DO BANCO DE DADOS (SEED)
// ================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<SupermercadoEstoqueDbContext>();
        await DbInitializer.InitializeAsync(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Erro ao inicializar o banco de dados.");
        // Não atender requisições com catálogo ou instalação inválidos.
        throw;
    }
}

// ================================
// PIPELINE DE REQUISIÇÕES HTTP
// ================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
