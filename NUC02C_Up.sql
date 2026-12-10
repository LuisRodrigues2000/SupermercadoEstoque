BEGIN TRANSACTION;
GO

IF EXISTS (SELECT 1 FROM dbo.Permissoes WHERE Id IN (30,31,32)
            OR Codigo IN (N'Usuarios.Arquivar',N'Usuarios.Desarquivar',N'Usuarios.Excluir'))
            THROW 51002, N'Catálogo incompatível com a NUC-02C. Revise o banco antes de migrar.', 1;
GO

ALTER TABLE [Usuarios] ADD [DataArquivamentoUtc] datetime2 NULL;
GO

ALTER TABLE [Usuarios] ADD CONSTRAINT [CK_Usuarios_ArquivadoInativo] CHECK ([DataArquivamentoUtc] IS NULL OR [Ativo] = 0);
GO

ALTER TABLE [MovimentacoesEstoque] DROP CONSTRAINT [FK_MovimentacoesEstoque_Usuarios_UsuarioId];
GO

ALTER TABLE [MovimentacoesEstoque] ADD CONSTRAINT [FK_MovimentacoesEstoque_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]);
GO

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Codigo', N'Modulo', N'Nome', N'Ordem') AND [object_id] = OBJECT_ID(N'[Permissoes]'))
    SET IDENTITY_INSERT [Permissoes] ON;
INSERT INTO [Permissoes] ([Id], [Codigo], [Modulo], [Nome], [Ordem])
VALUES (30, N'Usuarios.Arquivar', N'Usuários', N'Arquivar Usuário', 6),
(31, N'Usuarios.Desarquivar', N'Usuários', N'Desarquivar Usuário', 7),
(32, N'Usuarios.Excluir', N'Usuários', N'Excluir Usuário', 8);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Codigo', N'Modulo', N'Nome', N'Ordem') AND [object_id] = OBJECT_ID(N'[Permissoes]'))
    SET IDENTITY_INSERT [Permissoes] OFF;
GO

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PerfilId', N'PermissaoId') AND [object_id] = OBJECT_ID(N'[PerfilPermissoes]'))
    SET IDENTITY_INSERT [PerfilPermissoes] ON;
INSERT INTO [PerfilPermissoes] ([PerfilId], [PermissaoId])
VALUES (1, 30),
(1, 31),
(1, 32);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PerfilId', N'PermissaoId') AND [object_id] = OBJECT_ID(N'[PerfilPermissoes]'))
    SET IDENTITY_INSERT [PerfilPermissoes] OFF;
GO

UPDATE dbo.Perfis SET VersaoSessao = NEWID() WHERE Id = 1;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261209223000_CicloVidaUsuarios', N'8.0.0');
GO

COMMIT;
GO

