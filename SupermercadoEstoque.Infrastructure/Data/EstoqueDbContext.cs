using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Models;

namespace SupermercadoEstoque.Infrastructure.Data
{
    public partial class EstoqueDbContext : DbContext
    {
        public EstoqueDbContext()
        {
        }

        public EstoqueDbContext(DbContextOptions<EstoqueDbContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Produto> Produtos { get; set; } = null!;
        public virtual DbSet<MovimentacaoEstoque> MovimentacoesEstoque { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=SupermercadoEstoqueDb;Trusted_Connection=true;MultipleActiveResultSets=true;TrustServerCertificate=true");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Produto>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.HasIndex(e => e.Codigo, "IX_Produtos_Codigo")
                    .IsUnique();

                entity.HasIndex(e => e.Categoria, "IX_Produtos_Categoria");

                entity.HasIndex(e => e.Ativo, "IX_Produtos_Ativo");

                entity.HasIndex(e => e.DataCadastro, "IX_Produtos_DataCadastro");

                entity.Property(e => e.Ativo)
                    .HasDefaultValue(true);

                entity.Property(e => e.Codigo)
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(e => e.Nome)
                    .HasMaxLength(200);

                entity.Property(e => e.Descricao)
                    .HasMaxLength(1000);

                entity.Property(e => e.Categoria)
                    .HasMaxLength(100);

                entity.Property(e => e.UnidadeMedida)
                    .HasMaxLength(10)
                    .IsUnicode(false);

                entity.Property(e => e.PrecoVenda)
                    .HasColumnType("decimal(10, 2)");

                entity.Property(e => e.PrecoCusto)
                    .HasColumnType("decimal(10, 2)");

                entity.Property(e => e.QuantidadeEstoque)
                    .HasDefaultValue(0);

                entity.Property(e => e.EstoqueMinimo)
                    .HasDefaultValue(0);

                entity.Property(e => e.DataCadastro)
                    .HasColumnType("datetime2");

                entity.Property(e => e.DataUltimaAtualizacao)
                    .HasColumnType("datetime2");
            });

            modelBuilder.Entity<MovimentacaoEstoque>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.HasIndex(e => e.ProdutoId, "IX_MovimentacoesEstoque_ProdutoId");

                entity.HasIndex(e => e.TipoMovimentacao, "IX_MovimentacoesEstoque_TipoMovimentacao");

                entity.HasIndex(e => e.DataMovimentacao, "IX_MovimentacoesEstoque_DataMovimentacao");

                entity.HasIndex(e => e.UsuarioResponsavel, "IX_MovimentacoesEstoque_UsuarioResponsavel");

                entity.HasIndex(e => new { e.ProdutoId, e.DataMovimentacao }, "IX_MovimentacoesEstoque_Produto_Data");

                entity.Property(e => e.Quantidade)
                    .HasColumnType("decimal(10, 3)");

                entity.Property(e => e.PrecoUnitario)
                    .HasColumnType("decimal(10, 2)");

                entity.Property(e => e.Motivo)
                    .HasMaxLength(200);

                entity.Property(e => e.Observacoes)
                    .HasMaxLength(500);

                entity.Property(e => e.UsuarioResponsavel)
                    .HasMaxLength(100);

                entity.Property(e => e.NumeroDocumento)
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(e => e.DataMovimentacao)
                    .HasColumnType("datetime2");

                entity.HasOne(d => d.Produto)
                    .WithMany(p => p.MovimentacoesEstoque)
                    .HasForeignKey(d => d.ProdutoId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_MovimentacoesEstoque_Produtos");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
