using System.Text;
using System.Data;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Authorization;
using SupermercadoEstoque.Infrastructure.Models;

namespace SupermercadoEstoque.Infrastructure.Data;

/// <summary>Valida o catálogo e inicializa uma instalação vazia sem credencial universal.</summary>
public static class DbInitializer
{
    /// <summary>Aplica as migrations existentes e cria o primeiro administrador, se necessário.</summary>
    /// <param name="context">Contexto canônico da instalação.</param>
    /// <returns>Tarefa de inicialização.</returns>
    /// <exception cref="InvalidOperationException">Catálogo inválido, perfil de recuperação inválido ou senha inicial ausente/inadequada.</exception>
    /// <remarks>O bootstrap destina-se à instalação controlada; não redefine contas existentes.
    /// A gestão definitiva de migrations e implantação será tratada na NUC-10.</remarks>
    public static async Task InitializeAsync(SupermercadoEstoqueDbContext context)
    {
        await context.Database.MigrateAsync();
        var catalogo = CodigosPermissao.ObterCatalogo();
        var existentes = await context.Permissoes.AsNoTracking()
            .Select(p => new { p.Id, p.Codigo }).ToListAsync();
        // Não apaga nem converte grants de bancos antigos sem revisão explícita.
        if (existentes.Count != catalogo.Count || existentes.Any(p =>
            !catalogo.TryGetValue(p.Id, out var codigo) ||
            !string.Equals(codigo, p.Codigo, StringComparison.Ordinal)))
            throw new InvalidOperationException("Catálogo de permissões divergente. Utilize uma instalação limpa de desenvolvimento ou revise os vínculos antes de iniciar.");

        await using var transacao = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await context.Usuarios.AnyAsync())
        {
            await transacao.CommitAsync();
            return;
        }

        var perfil = await context.Perfis.AsNoTracking()
            .Include(p => p.PerfilPermissoes)
            .SingleOrDefaultAsync(p => p.Id == 1);
        if (perfil is null || !perfil.Ativo || !perfil.EhSistema ||
            perfil.Nome != "Administrador" ||
            !perfil.PerfilPermissoes.Select(p => p.PermissaoId).ToHashSet().SetEquals(catalogo.Keys))
            throw new InvalidOperationException("Perfil inicial de recuperação inválido.");

        var senha = Environment.GetEnvironmentVariable("VALHALLA_BOOTSTRAP_ADMIN_PASSWORD");
        // BCrypt tem limite de bytes; evitar truncamento silencioso da credencial.
        if (string.IsNullOrWhiteSpace(senha) || senha.Length < 16 || Encoding.UTF8.GetByteCount(senha) > 72)
            throw new InvalidOperationException("Defina VALHALLA_BOOTSTRAP_ADMIN_PASSWORD com senha inicial forte de pelo menos 16 caracteres e até 72 bytes UTF-8.");

        context.Usuarios.Add(new Usuario
        {
            Nome = "Administrador", Email = "admin@supermercado.com",
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(senha), PerfilId = perfil.Id,
            Ativo = true, DataCriacao = DateTime.Now, PrimeiroAcesso = true,
            VersaoSessao = Guid.NewGuid()
        });
        await context.SaveChangesAsync();
        await transacao.CommitAsync();
        // Nunca registrar a senha, o hash ou a variável de ambiente em logs.
        Console.WriteLine("Administrador inicial criado. Altere a senha no primeiro acesso.");
    }
}
