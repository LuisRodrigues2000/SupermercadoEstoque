using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Infrastructure.Models.Enums;

namespace SupermercadoEstoque.Infrastructure.Data
{
    /// <summary>
    /// Classe responsável por inicializar dados padrão no banco de dados
    /// </summary>
    public static class DbInitializer
    {
        /// <summary>
        /// Inicializa o banco de dados com dados padrão
        /// </summary>
        public static async Task InitializeAsync(SupermercadoEstoqueDbContext context)
        {
            // Garante que o banco existe
            await context.Database.EnsureCreatedAsync();

            // Verifica se já existe algum usuário
            if (await context.Usuarios.AnyAsync())
            {
                return; // Banco já foi populado
            }

            // Cria o usuário administrador padrão
            var admin = new Usuario
            {
                Nome = "Administrador",
                Email = "admin@supermercado.com",
                SenhaHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Perfil = Perfil.Administrador,
                Ativo = true,
                DataCriacao = DateTime.Now,
                PrimeiroAcesso = true // Forçará troca de senha no primeiro login
            };

            context.Usuarios.Add(admin);
            await context.SaveChangesAsync();

            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine("  USUÁRIO ADMINISTRADOR CRIADO COM SUCESSO!");
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine($"  Email: admin@supermercado.com");
            Console.WriteLine($"  Senha: Admin@123");
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine("  ATENÇÃO: Altere a senha após o primeiro acesso!");
            Console.WriteLine("══════════════════════════════════════════════════════════");
        }
    }
}
