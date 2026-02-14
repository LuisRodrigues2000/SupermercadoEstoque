using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Models;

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
            // Garante que o banco existe e aplica migrations pendentes
            await context.Database.MigrateAsync();

            // Verifica se já existe algum usuário
            if (await context.Usuarios.AnyAsync())
            {
                return; // Banco já foi populado
            }

            // Busca o perfil Administrador (criado pelo Seed)
            var perfilAdmin = await context.Perfis
                .FirstOrDefaultAsync(p => p.Nome == "Administrador");

            if (perfilAdmin == null)
            {
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                Console.WriteLine(" ERRO: Perfil 'Administrador' não encontrado!");
                Console.WriteLine(" Execute as migrations para criar os perfis padrão.");
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                return;
            }

            // Cria o usuário administrador padrão
            var admin = new Usuario
            {
                Nome = "Administrador",
                Email = "admin@supermercado.com",
                SenhaHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                PerfilId = perfilAdmin.Id, // Usa o ID do perfil
                Ativo = true,
                DataCriacao = DateTime.Now,
                PrimeiroAcesso = true // Forçará troca de senha no primeiro login
            };

            context.Usuarios.Add(admin);
            await context.SaveChangesAsync();

            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine(" USUÁRIO ADMINISTRADOR CRIADO COM SUCESSO!");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine($" Email: admin@supermercado.com");
            Console.WriteLine($" Senha: Admin@123");
            Console.WriteLine($" Perfil: {perfilAdmin.Nome}");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine(" ATENÇÃO: Altere a senha após o primeiro acesso!");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
        }
    }
}
