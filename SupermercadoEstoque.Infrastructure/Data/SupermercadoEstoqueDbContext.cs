using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Models;

namespace SupermercadoEstoque.Infrastructure.Data
{
    public class SupermercadoEstoqueDbContext : DbContext
    {
        public SupermercadoEstoqueDbContext(DbContextOptions<SupermercadoEstoqueDbContext> options)
            : base(options)
        {
        }

        // ================================
        // DBSETS
        // ================================
        public DbSet<Produto> Produtos { get; set; } = null!;
        public DbSet<MovimentacaoEstoque> MovimentacoesEstoque { get; set; } = null!;
        public DbSet<Usuario> Usuarios { get; set; } = null!;


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ================================
            // CONFIGURAÇÃO PRODUTO
            // ================================
            modelBuilder.Entity<Produto>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.Codigo).IsUnique();

                // Configurar precisão decimal
                entity.Property(p => p.PrecoVenda).HasPrecision(18, 2);
                entity.Property(p => p.PrecoCusto).HasPrecision(18, 2);
                //entity.Property(p => p.PrecoUnitario).HasPrecision(18, 2);

                entity.ToTable("Produtos");
            });

            // ================================
            // CONFIGURAÇÃO MOVIMENTAÇÃO ESTOQUE
            // ================================
            modelBuilder.Entity<MovimentacaoEstoque>(entity =>
            {
                entity.HasKey(m => m.Id);

                // Relacionamento com Produto
                entity.HasOne(m => m.Produto)
                      .WithMany(p => p.MovimentacoesEstoque)
                      .HasForeignKey(m => m.ProdutoId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Relacionamento com Usuario
                entity.HasOne(m => m.Usuario)
                      .WithMany(u => u.MovimentacoesEstoque)
                      .HasForeignKey(m => m.UsuarioId)
                      .OnDelete(DeleteBehavior.SetNull)
                      .IsRequired(false);

                // Configurar precisão decimal
                entity.Property(m => m.Quantidade).HasPrecision(18, 3);
                entity.Property(m => m.PrecoUnitario).HasPrecision(18, 2);

                entity.ToTable("MovimentacoesEstoque");
            });

            // ================================
            // CONFIGURAÇÃO USUARIO
            // ================================
            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.HasKey(u => u.Id);

                // Email deve ser único
                entity.HasIndex(u => u.Email).IsUnique();

                // Converter Enum Perfil para inteiro no banco
                entity.Property(u => u.Perfil)
                      .HasConversion<int>();

                entity.ToTable("Usuarios");
            });
        }
    }
}
