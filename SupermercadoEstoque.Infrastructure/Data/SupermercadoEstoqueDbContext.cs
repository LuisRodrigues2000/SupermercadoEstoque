using SupermercadoEstoque.Infrastructure.Authorization;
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
        public DbSet<Perfil> Perfis { get; set; } = null!;
        public DbSet<Permissao> Permissoes { get; set; } = null!;
        public DbSet<PerfilPermissao> PerfilPermissoes { get; set; } = null!;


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

                entity.Property(p => p.PrecoVenda).HasPrecision(18, 2);
                entity.Property(p => p.PrecoCusto).HasPrecision(18, 2);

                entity.ToTable("Produtos");
            });

            // ================================
            // CONFIGURAÇÃO MOVIMENTAÇÃO ESTOQUE
            // ================================
            modelBuilder.Entity<MovimentacaoEstoque>(entity =>
            {
                entity.HasKey(m => m.Id);

                entity.HasOne(m => m.Produto)
                      .WithMany(p => p.MovimentacoesEstoque)
                      .HasForeignKey(m => m.ProdutoId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.Usuario)
                      .WithMany(u => u.MovimentacoesEstoque)
                      .HasForeignKey(m => m.UsuarioId)
                      // Não anular autoria nem mesmo quando o dependente estiver rastreado.
                      .OnDelete(DeleteBehavior.ClientNoAction)
                      .IsRequired(false);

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
                entity.HasIndex(u => u.Email).IsUnique();

                // Relacionamento com Perfil
                entity.HasOne(u => u.Perfil)
                      .WithMany(p => p.Usuarios)
                      .HasForeignKey(u => u.PerfilId)
                      .OnDelete(DeleteBehavior.Restrict);

                // A regra também vale para escritas que não passam pelo controller.
                entity.ToTable("Usuarios", tabela => tabela.HasCheckConstraint(
                    "CK_Usuarios_ArquivadoInativo", "[DataArquivamentoUtc] IS NULL OR [Ativo] = 0"));
            });

            // ================================
            // CONFIGURAÇÃO PERFIL
            // ================================
            modelBuilder.Entity<Perfil>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.Nome).IsUnique();

                entity.ToTable("Perfis");
            });

            // ================================
            // CONFIGURAÇÃO PERMISSÃO
            // ================================
            modelBuilder.Entity<Permissao>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.Codigo).IsUnique();

                entity.ToTable("Permissoes");
            });

            // ================================
            // CONFIGURAÇÃO PERFIL-PERMISSÃO (N:N)
            // ================================
            modelBuilder.Entity<PerfilPermissao>(entity =>
            {
                entity.HasKey(pp => new { pp.PerfilId, pp.PermissaoId });

                entity.HasOne(pp => pp.Perfil)
                      .WithMany(p => p.PerfilPermissoes)
                      .HasForeignKey(pp => pp.PerfilId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(pp => pp.Permissao)
                      .WithMany(p => p.PerfilPermissoes)
                      .HasForeignKey(pp => pp.PermissaoId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.ToTable("PerfilPermissoes");
            });

            // ================================
            // SEED DE PERMISSÕES
            // ================================
            modelBuilder.Entity<Permissao>().HasData(
                // Dashboard
                new Permissao { Id = 1, Codigo = CodigosPermissao.Dashboard.Visualizar, Nome = "Visualizar Dashboard", Modulo = "Dashboard", Ordem = 1 },
                new Permissao { Id = 2, Codigo = CodigosPermissao.Dashboard.IndicadoresFinanceiros, Nome = "Ver Indicadores Financeiros", Modulo = "Dashboard", Ordem = 2 },

                // Produtos
                new Permissao { Id = 3, Codigo = CodigosPermissao.Produtos.Visualizar, Nome = "Listar Produtos", Modulo = "Produtos", Ordem = 1 },
                new Permissao { Id = 4, Codigo = CodigosPermissao.Produtos.Criar, Nome = "Cadastrar Produto", Modulo = "Produtos", Ordem = 2 },
                new Permissao { Id = 5, Codigo = CodigosPermissao.Produtos.Editar, Nome = "Editar Produto", Modulo = "Produtos", Ordem = 3 },
                new Permissao { Id = 6, Codigo = CodigosPermissao.Produtos.Excluir, Nome = "Excluir Produto", Modulo = "Produtos", Ordem = 4 },
                new Permissao { Id = 7, Codigo = CodigosPermissao.Produtos.VerPrecoCusto, Nome = "Ver Preço de Custo", Modulo = "Produtos", Ordem = 5 },

                // Estoque
                new Permissao { Id = 8, Codigo = CodigosPermissao.Estoque.Visualizar, Nome = "Visualizar Estoque", Modulo = "Estoque", Ordem = 1 },
                new Permissao { Id = 9, Codigo = CodigosPermissao.Estoque.Entrada, Nome = "Registrar Entrada", Modulo = "Estoque", Ordem = 2 },
                new Permissao { Id = 10, Codigo = CodigosPermissao.Estoque.Saida, Nome = "Registrar Saída", Modulo = "Estoque", Ordem = 3 },
                new Permissao { Id = 11, Codigo = CodigosPermissao.Estoque.Ajustar, Nome = "Ajustar Estoque", Modulo = "Estoque", Ordem = 4 },

                // Movimentações
                new Permissao { Id = 12, Codigo = CodigosPermissao.Movimentacoes.Visualizar, Nome = "Visualizar Movimentações", Modulo = "Movimentações", Ordem = 1 },
                new Permissao { Id = 13, Codigo = CodigosPermissao.Movimentacoes.Estornar, Nome = "Estornar Movimentação", Modulo = "Movimentações", Ordem = 2 },

                // Relatórios
                new Permissao { Id = 14, Codigo = CodigosPermissao.Relatorios.Estoque, Nome = "Relatório de Estoque", Modulo = "Relatórios", Ordem = 1 },
                new Permissao { Id = 15, Codigo = CodigosPermissao.Relatorios.Movimentacoes, Nome = "Relatório de Movimentações", Modulo = "Relatórios", Ordem = 2 },
                new Permissao { Id = 16, Codigo = CodigosPermissao.Relatorios.Financeiro, Nome = "Relatório Financeiro", Modulo = "Relatórios", Ordem = 3 },
                new Permissao { Id = 17, Codigo = CodigosPermissao.Relatorios.Exportar, Nome = "Exportar Relatórios", Modulo = "Relatórios", Ordem = 4 },

                // Usuários
                new Permissao { Id = 18, Codigo = CodigosPermissao.Usuarios.Visualizar, Nome = "Listar Usuários", Modulo = "Usuários", Ordem = 1 },
                new Permissao { Id = 19, Codigo = CodigosPermissao.Usuarios.Criar, Nome = "Cadastrar Usuário", Modulo = "Usuários", Ordem = 2 },
                new Permissao { Id = 20, Codigo = CodigosPermissao.Usuarios.Editar, Nome = "Editar Usuário", Modulo = "Usuários", Ordem = 3 },
                new Permissao { Id = 21, Codigo = CodigosPermissao.Usuarios.Desativar, Nome = "Desativar Usuário", Modulo = "Usuários", Ordem = 4 },
                new Permissao { Id = 22, Codigo = CodigosPermissao.Usuarios.AlterarPermissoes, Nome = "Alterar Permissões", Modulo = "Usuários", Ordem = 5 },

                new Permissao { Id = 30, Codigo = CodigosPermissao.Usuarios.Arquivar, Nome = "Arquivar Usuário", Modulo = "Usuários", Ordem = 6 },
                new Permissao { Id = 31, Codigo = CodigosPermissao.Usuarios.Desarquivar, Nome = "Desarquivar Usuário", Modulo = "Usuários", Ordem = 7 },
                new Permissao { Id = 32, Codigo = CodigosPermissao.Usuarios.Excluir, Nome = "Excluir Usuário", Modulo = "Usuários", Ordem = 8 },

                // Perfis
                new Permissao { Id = 23, Codigo = CodigosPermissao.Perfis.Visualizar, Nome = "Listar Perfis", Modulo = "Perfis", Ordem = 1 },
                new Permissao { Id = 24, Codigo = CodigosPermissao.Perfis.Criar, Nome = "Criar Perfil", Modulo = "Perfis", Ordem = 2 },
                new Permissao { Id = 25, Codigo = CodigosPermissao.Perfis.Editar, Nome = "Editar Perfil", Modulo = "Perfis", Ordem = 3 },
                new Permissao { Id = 26, Codigo = CodigosPermissao.Perfis.Excluir, Nome = "Excluir Perfil", Modulo = "Perfis", Ordem = 4 },

                // Configurações
                new Permissao { Id = 27, Codigo = CodigosPermissao.Configuracoes.Acessar, Nome = "Acessar Configurações", Modulo = "Configurações", Ordem = 1 },
                new Permissao { Id = 28, Codigo = CodigosPermissao.Configuracoes.Backup, Nome = "Backup/Restore", Modulo = "Configurações", Ordem = 2 },
                new Permissao { Id = 29, Codigo = CodigosPermissao.Configuracoes.Logs, Nome = "Logs de Auditoria", Modulo = "Configurações", Ordem = 3 }
            );

            // ================================
            // SEED DE PERFIS
            // ================================
            modelBuilder.Entity<Perfil>().HasData(
                new Perfil { Id = 1, Nome = "Administrador", Descricao = "Acesso total ao sistema", EhSistema = true, Ativo = true, DataCriacao = new DateTime(2025, 1, 1) },
                new Perfil { Id = 2, Nome = "Gerente", Descricao = "Acesso gerencial", EhSistema = true, Ativo = true, DataCriacao = new DateTime(2025, 1, 1) },
                new Perfil { Id = 3, Nome = "Operador", Descricao = "Acesso operacional", EhSistema = true, Ativo = true, DataCriacao = new DateTime(2025, 1, 1) },
                new Perfil { Id = 4, Nome = "Consulta", Descricao = "Apenas visualização", EhSistema = true, Ativo = true, DataCriacao = new DateTime(2025, 1, 1) }
            );

            // ================================
            // SEED DE PERMISSÕES DOS PERFIS
            // ================================

            // Administrador - Todas as permissões (1 a 32)
            modelBuilder.Entity<PerfilPermissao>().HasData(
                new PerfilPermissao { PerfilId = 1, PermissaoId = 1 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 2 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 3 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 4 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 5 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 6 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 7 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 8 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 9 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 10 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 11 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 12 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 13 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 14 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 15 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 16 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 17 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 18 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 19 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 20 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 21 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 22 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 23 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 24 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 25 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 26 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 27 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 28 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 29 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 30 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 31 },
                new PerfilPermissao { PerfilId = 1, PermissaoId = 32 },

                // Gerente
                new PerfilPermissao { PerfilId = 2, PermissaoId = 1 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 2 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 3 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 4 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 5 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 7 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 8 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 9 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 10 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 11 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 12 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 13 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 14 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 15 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 16 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 17 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 18 },
                new PerfilPermissao { PerfilId = 2, PermissaoId = 29 },

                // Operador
                new PerfilPermissao { PerfilId = 3, PermissaoId = 1 },
                new PerfilPermissao { PerfilId = 3, PermissaoId = 3 },
                new PerfilPermissao { PerfilId = 3, PermissaoId = 8 },
                new PerfilPermissao { PerfilId = 3, PermissaoId = 9 },
                new PerfilPermissao { PerfilId = 3, PermissaoId = 10 },
                new PerfilPermissao { PerfilId = 3, PermissaoId = 12 },
                new PerfilPermissao { PerfilId = 3, PermissaoId = 14 },

                // Consulta
                new PerfilPermissao { PerfilId = 4, PermissaoId = 1 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 2 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 3 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 7 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 8 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 12 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 14 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 15 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 16 },
                new PerfilPermissao { PerfilId = 4, PermissaoId = 17 }
            );
        }
    }
}
