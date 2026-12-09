IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE TABLE [Perfis] (
        [Id] int NOT NULL IDENTITY,
        [Nome] nvarchar(50) NOT NULL,
        [Descricao] nvarchar(255) NULL,
        [Ativo] bit NOT NULL,
        [EhSistema] bit NOT NULL,
        [DataCriacao] datetime2 NOT NULL,
        CONSTRAINT [PK_Perfis] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE TABLE [Permissoes] (
        [Id] int NOT NULL IDENTITY,
        [Codigo] nvarchar(100) NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [Descricao] nvarchar(255) NULL,
        [Modulo] nvarchar(50) NOT NULL,
        [Ordem] int NOT NULL,
        CONSTRAINT [PK_Permissoes] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE TABLE [Produtos] (
        [Id] int NOT NULL IDENTITY,
        [Nome] nvarchar(200) NOT NULL,
        [Codigo] nvarchar(50) NOT NULL,
        [Descricao] nvarchar(1000) NULL,
        [UnidadeMedida] nvarchar(10) NOT NULL,
        [QuantidadeEstoque] int NOT NULL,
        [EstoqueMinimo] int NOT NULL,
        [PrecoVenda] decimal(18,2) NOT NULL,
        [PrecoCusto] decimal(18,2) NOT NULL,
        [Ativo] bit NOT NULL,
        [DataUltimaAtualizacao] datetime2 NULL,
        [Categoria] nvarchar(100) NOT NULL,
        [DataCadastro] datetime2 NULL,
        [ProducaoPropria] bit NOT NULL,
        CONSTRAINT [PK_Produtos] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE TABLE [Usuarios] (
        [Id] int NOT NULL IDENTITY,
        [Nome] nvarchar(150) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [SenhaHash] nvarchar(255) NOT NULL,
        [PerfilId] int NOT NULL,
        [Ativo] bit NOT NULL,
        [PrimeiroAcesso] bit NOT NULL,
        [DataCriacao] datetime2 NOT NULL,
        [DataAtualizacao] datetime2 NULL,
        [UltimoAcesso] datetime2 NULL,
        CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Usuarios_Perfis_PerfilId] FOREIGN KEY ([PerfilId]) REFERENCES [Perfis] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE TABLE [PerfilPermissoes] (
        [PerfilId] int NOT NULL,
        [PermissaoId] int NOT NULL,
        CONSTRAINT [PK_PerfilPermissoes] PRIMARY KEY ([PerfilId], [PermissaoId]),
        CONSTRAINT [FK_PerfilPermissoes_Perfis_PerfilId] FOREIGN KEY ([PerfilId]) REFERENCES [Perfis] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PerfilPermissoes_Permissoes_PermissaoId] FOREIGN KEY ([PermissaoId]) REFERENCES [Permissoes] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE TABLE [MovimentacoesEstoque] (
        [Id] int NOT NULL IDENTITY,
        [ProdutoId] int NOT NULL,
        [TipoMovimentacao] int NOT NULL,
        [Quantidade] decimal(18,3) NOT NULL,
        [Motivo] nvarchar(500) NOT NULL,
        [DataMovimentacao] datetime2 NOT NULL,
        [UsuarioResponsavel] nvarchar(100) NOT NULL,
        [PrecoUnitario] decimal(18,2) NULL,
        [Observacoes] nvarchar(500) NULL,
        [NumeroDocumento] nvarchar(50) NULL,
        [EstoqueAnterior] int NOT NULL,
        [EstoqueAtual] int NOT NULL,
        [UsuarioId] int NULL,
        CONSTRAINT [PK_MovimentacoesEstoque] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MovimentacoesEstoque_Produtos_ProdutoId] FOREIGN KEY ([ProdutoId]) REFERENCES [Produtos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovimentacoesEstoque_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE SET NULL
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Ativo', N'DataCriacao', N'Descricao', N'EhSistema', N'Nome') AND [object_id] = OBJECT_ID(N'[Perfis]'))
        SET IDENTITY_INSERT [Perfis] ON;
    EXEC(N'INSERT INTO [Perfis] ([Id], [Ativo], [DataCriacao], [Descricao], [EhSistema], [Nome])
    VALUES (1, CAST(1 AS bit), ''2025-01-01T00:00:00.0000000'', N''Acesso total ao sistema'', CAST(1 AS bit), N''Administrador''),
    (2, CAST(1 AS bit), ''2025-01-01T00:00:00.0000000'', N''Acesso gerencial'', CAST(1 AS bit), N''Gerente''),
    (3, CAST(1 AS bit), ''2025-01-01T00:00:00.0000000'', N''Acesso operacional'', CAST(1 AS bit), N''Operador''),
    (4, CAST(1 AS bit), ''2025-01-01T00:00:00.0000000'', N''Apenas visualização'', CAST(1 AS bit), N''Consulta'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Ativo', N'DataCriacao', N'Descricao', N'EhSistema', N'Nome') AND [object_id] = OBJECT_ID(N'[Perfis]'))
        SET IDENTITY_INSERT [Perfis] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Codigo', N'Descricao', N'Modulo', N'Nome', N'Ordem') AND [object_id] = OBJECT_ID(N'[Permissoes]'))
        SET IDENTITY_INSERT [Permissoes] ON;
    EXEC(N'INSERT INTO [Permissoes] ([Id], [Codigo], [Descricao], [Modulo], [Nome], [Ordem])
    VALUES (1, N''Dashboard.Visualizar'', NULL, N''Dashboard'', N''Visualizar Dashboard'', 1),
    (2, N''Dashboard.IndicadoresFinanceiros'', NULL, N''Dashboard'', N''Ver Indicadores Financeiros'', 2),
    (3, N''Produtos.Visualizar'', NULL, N''Produtos'', N''Listar Produtos'', 1),
    (4, N''Produtos.Criar'', NULL, N''Produtos'', N''Cadastrar Produto'', 2),
    (5, N''Produtos.Editar'', NULL, N''Produtos'', N''Editar Produto'', 3),
    (6, N''Produtos.Excluir'', NULL, N''Produtos'', N''Excluir Produto'', 4),
    (7, N''Produtos.VerPrecoCusto'', NULL, N''Produtos'', N''Ver Preço de Custo'', 5),
    (8, N''Estoque.Visualizar'', NULL, N''Estoque'', N''Visualizar Estoque'', 1),
    (9, N''Estoque.Entrada'', NULL, N''Estoque'', N''Registrar Entrada'', 2),
    (10, N''Estoque.Saida'', NULL, N''Estoque'', N''Registrar Saída'', 3),
    (11, N''Estoque.Ajustar'', NULL, N''Estoque'', N''Ajustar Estoque'', 4),
    (12, N''Movimentacoes.Visualizar'', NULL, N''Movimentações'', N''Visualizar Movimentações'', 1),
    (13, N''Movimentacoes.Estornar'', NULL, N''Movimentações'', N''Estornar Movimentação'', 2),
    (14, N''Relatorios.Estoque'', NULL, N''Relatórios'', N''Relatório de Estoque'', 1),
    (15, N''Relatorios.Movimentacoes'', NULL, N''Relatórios'', N''Relatório de Movimentações'', 2),
    (16, N''Relatorios.Financeiro'', NULL, N''Relatórios'', N''Relatório Financeiro'', 3),
    (17, N''Relatorios.Exportar'', NULL, N''Relatórios'', N''Exportar Relatórios'', 4),
    (18, N''Usuarios.Visualizar'', NULL, N''Usuários'', N''Listar Usuários'', 1),
    (19, N''Usuarios.Criar'', NULL, N''Usuários'', N''Cadastrar Usuário'', 2),
    (20, N''Usuarios.Editar'', NULL, N''Usuários'', N''Editar Usuário'', 3),
    (21, N''Usuarios.Desativar'', NULL, N''Usuários'', N''Desativar Usuário'', 4),
    (22, N''Usuarios.AlterarPermissoes'', NULL, N''Usuários'', N''Alterar Permissões'', 5),
    (23, N''Perfis.Visualizar'', NULL, N''Perfis'', N''Listar Perfis'', 1),
    (24, N''Perfis.Criar'', NULL, N''Perfis'', N''Criar Perfil'', 2),
    (25, N''Perfis.Editar'', NULL, N''Perfis'', N''Editar Perfil'', 3),
    (26, N''Perfis.Excluir'', NULL, N''Perfis'', N''Excluir Perfil'', 4),
    (27, N''Configuracoes.Acessar'', NULL, N''Configurações'', N''Acessar Configurações'', 1),
    (28, N''Configuracoes.Backup'', NULL, N''Configurações'', N''Backup/Restore'', 2),
    (29, N''Configuracoes.Logs'', NULL, N''Configurações'', N''Logs de Auditoria'', 3)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Codigo', N'Descricao', N'Modulo', N'Nome', N'Ordem') AND [object_id] = OBJECT_ID(N'[Permissoes]'))
        SET IDENTITY_INSERT [Permissoes] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PerfilId', N'PermissaoId') AND [object_id] = OBJECT_ID(N'[PerfilPermissoes]'))
        SET IDENTITY_INSERT [PerfilPermissoes] ON;
    EXEC(N'INSERT INTO [PerfilPermissoes] ([PerfilId], [PermissaoId])
    VALUES (1, 1),
    (1, 2),
    (1, 3),
    (1, 4),
    (1, 5),
    (1, 6),
    (1, 7),
    (1, 8),
    (1, 9),
    (1, 10),
    (1, 11),
    (1, 12),
    (1, 13),
    (1, 14),
    (1, 15),
    (1, 16),
    (1, 17),
    (1, 18),
    (1, 19),
    (1, 20),
    (1, 21),
    (1, 22),
    (1, 23),
    (1, 24),
    (1, 25),
    (1, 26),
    (1, 27),
    (1, 28),
    (1, 29),
    (2, 1),
    (2, 2),
    (2, 3),
    (2, 4),
    (2, 5),
    (2, 7),
    (2, 8),
    (2, 9),
    (2, 10),
    (2, 11),
    (2, 12),
    (2, 13),
    (2, 14);
    INSERT INTO [PerfilPermissoes] ([PerfilId], [PermissaoId])
    VALUES (2, 15),
    (2, 16),
    (2, 17),
    (2, 18),
    (2, 29),
    (3, 1),
    (3, 3),
    (3, 8),
    (3, 9),
    (3, 10),
    (3, 12),
    (3, 14),
    (4, 1),
    (4, 2),
    (4, 3),
    (4, 7),
    (4, 8),
    (4, 12),
    (4, 14),
    (4, 15),
    (4, 16),
    (4, 17)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PerfilId', N'PermissaoId') AND [object_id] = OBJECT_ID(N'[PerfilPermissoes]'))
        SET IDENTITY_INSERT [PerfilPermissoes] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MovimentacoesEstoque_ProdutoId] ON [MovimentacoesEstoque] ([ProdutoId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MovimentacoesEstoque_UsuarioId] ON [MovimentacoesEstoque] ([UsuarioId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PerfilPermissoes_PermissaoId] ON [PerfilPermissoes] ([PermissaoId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Perfis_Nome] ON [Perfis] ([Nome]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Permissoes_Codigo] ON [Permissoes] ([Codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Produtos_Codigo] ON [Produtos] ([Codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Usuarios_Email] ON [Usuarios] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Usuarios_PerfilId] ON [Usuarios] ([PerfilId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260214165616_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260214165616_InitialCreate', N'8.0.0');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    ALTER TABLE [Usuarios] ADD [VersaoSessao] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    ALTER TABLE [Perfis] ADD [VersaoSessao] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    EXEC(N'UPDATE [Perfis] SET [VersaoSessao] = ''00000000-0000-0000-0000-000000000000''
    WHERE [Id] = 1;
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    EXEC(N'UPDATE [Perfis] SET [VersaoSessao] = ''00000000-0000-0000-0000-000000000000''
    WHERE [Id] = 2;
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    EXEC(N'UPDATE [Perfis] SET [VersaoSessao] = ''00000000-0000-0000-0000-000000000000''
    WHERE [Id] = 3;
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    EXEC(N'UPDATE [Perfis] SET [VersaoSessao] = ''00000000-0000-0000-0000-000000000000''
    WHERE [Id] = 4;
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209114046_AdicionarVersaoSessao'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209114046_AdicionarVersaoSessao', N'8.0.0');
END;
GO

COMMIT;
GO

