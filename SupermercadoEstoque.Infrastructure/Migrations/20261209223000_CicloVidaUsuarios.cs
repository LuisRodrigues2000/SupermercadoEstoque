using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SupermercadoEstoque.Infrastructure.Migrations;

/// <summary>Adiciona arquivamento, direitos específicos e proteção da autoria das movimentações.</summary>
public partial class CicloVidaUsuarios : Migration
{
    /// <summary>Aplica a mudança preservando contas, histórico e concessões existentes.</summary>
    /// <param name="migrationBuilder">Construtor EF das operações de migração.</param>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // IDs 30 a 32 só podem ser utilizados no catálogo canônico limpo da NUC-03.
        migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM dbo.Permissoes WHERE Id IN (30,31,32)
            OR Codigo IN (N'Usuarios.Arquivar',N'Usuarios.Desarquivar',N'Usuarios.Excluir'))
            THROW 51002, N'Catálogo incompatível com a NUC-02C. Revise o banco antes de migrar.', 1;");
        migrationBuilder.AddColumn<DateTime>(name: "DataArquivamentoUtc", table: "Usuarios",
            type: "datetime2", nullable: true);
        migrationBuilder.AddCheckConstraint(name: "CK_Usuarios_ArquivadoInativo", table: "Usuarios",
            sql: "[DataArquivamentoUtc] IS NULL OR [Ativo] = 0");
        migrationBuilder.DropForeignKey(name: "FK_MovimentacoesEstoque_Usuarios_UsuarioId", table: "MovimentacoesEstoque");
        migrationBuilder.AddForeignKey(name: "FK_MovimentacoesEstoque_Usuarios_UsuarioId", table: "MovimentacoesEstoque",
            column: "UsuarioId", principalTable: "Usuarios", principalColumn: "Id", onDelete: ReferentialAction.NoAction);
        migrationBuilder.InsertData(table: "Permissoes", columns: new[] { "Id", "Codigo", "Modulo", "Nome", "Ordem" },
            values: new object[,] {
                { 30, "Usuarios.Arquivar", "Usuários", "Arquivar Usuário", 6 },
                { 31, "Usuarios.Desarquivar", "Usuários", "Desarquivar Usuário", 7 },
                { 32, "Usuarios.Excluir", "Usuários", "Excluir Usuário", 8 }
            });
        // Somente o perfil de recuperação recebe os novos direitos automaticamente.
        migrationBuilder.InsertData(table: "PerfilPermissoes", columns: new[] { "PerfilId", "PermissaoId" },
            values: new object[,] { { 1, 30 }, { 1, 31 }, { 1, 32 } });
        // O novo catálogo altera os grants de recuperação; invalida os cookies anteriores.
        migrationBuilder.Sql("UPDATE dbo.Perfis SET VersaoSessao = NEWID() WHERE Id = 1;");
    }

    /// <summary>Reverte o esquema somente se não houver contas arquivadas.</summary>
    /// <param name="migrationBuilder">Construtor EF das operações de reversão.</param>
    /// <remarks>Não restaura contas excluídas. Uma reversão após uso requer backup e revisão de dados.</remarks>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE DataArquivamentoUtc IS NOT NULL)
            THROW 51003, N'Existem contas arquivadas; restaure uma cópia de segurança ou planeje a reversão.', 1;");
        // Também remove concessões novas que o proprietário tenha delegado após a migração.
        migrationBuilder.Sql(@"UPDATE dbo.Perfis SET VersaoSessao = NEWID() WHERE Id IN
            (SELECT PerfilId FROM dbo.PerfilPermissoes WHERE PermissaoId IN (30,31,32));
            DELETE FROM dbo.PerfilPermissoes WHERE PermissaoId IN (30,31,32);");
        foreach (var id in new[] { 30, 31, 32 })
            migrationBuilder.DeleteData(table: "Permissoes", keyColumn: "Id", keyValue: id);
        migrationBuilder.DropForeignKey(name: "FK_MovimentacoesEstoque_Usuarios_UsuarioId", table: "MovimentacoesEstoque");
        migrationBuilder.AddForeignKey(name: "FK_MovimentacoesEstoque_Usuarios_UsuarioId", table: "MovimentacoesEstoque",
            column: "UsuarioId", principalTable: "Usuarios", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
        migrationBuilder.DropCheckConstraint(name: "CK_Usuarios_ArquivadoInativo", table: "Usuarios");
        migrationBuilder.DropColumn(name: "DataArquivamentoUtc", table: "Usuarios");
    }
}
