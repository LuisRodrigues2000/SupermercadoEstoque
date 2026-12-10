using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SupermercadoEstoque.Infrastructure.Models.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Authorization;
using SupermercadoEstoque.Web.Controllers;
using SupermercadoEstoque.Web.Filters;
using SupermercadoEstoque.Web.ViewModels.Perfis;
using SupermercadoEstoque.Web.ViewModels;
using R = SupermercadoEstoque.Web.Authorization.RegrasAdministrativas;
using Xunit;

namespace SupermercadoEstoque.Tests.Authorization;

/// <summary>Executa integração somente mediante uma conexão explícita de testes.</summary>
public sealed class SqlServerAdministracaoFactAttribute : FactAttribute
{
    /// <summary>Ignora o teste quando o ambiente SQL isolado não foi configurado.</summary>
    public SqlServerAdministracaoFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VALHALLA_NUC02_TEST_SQL")))
            Skip = "Configure VALHALLA_NUC02_TEST_SQL para executar em um banco descartável.";
    }
}

/// <summary>Testa o filtro real, EF Core e SQL Server, sem tocar no banco operacional.</summary>
/// <remarks>Não é um teste HTTP completo: o pipeline de cookies, model binding e antiforgery
/// deve ser coberto também por testes de aceitação no navegador.</remarks>
public sealed class AdministracaoSqlServerTests
{
    /// <summary>Duas contas tentam desativar uma à outra: somente a primeira grava.</summary>
    [SqlServerAdministracaoFact]
    public async Task AdministradoresConcorrentes_ApenasUmPermaneceAtivo()
    {
        await EmBancoIsolado(async options =>
        {
            int a, b;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var ua = NovoAdmin("a"); var ub = NovoAdmin("b");
                db.Usuarios.AddRange(ua, ub); await db.SaveChangesAsync(); a = ua.Id; b = ub.Id;
            }
            var inicio = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var primeira = AlterarStatusAsync(options, a, b, inicio.Task);
            var segunda = AlterarStatusAsync(options, b, a, inicio.Task);
            inicio.SetResult(true);
            var resultados = await Task.WhenAll(primeira, segunda);
            Assert.Single(resultados.OfType<JsonResult>());
            Assert.Single(resultados.OfType<ChallengeResult>());
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.Equal(1, await conferir.Usuarios.CountAsync(u => u.PerfilId == 1 && u.Ativo));
            Assert.Equal(1, await conferir.Usuarios.CountAsync(u => u.PerfilId == 1 && !u.Ativo));
        });
    }

    /// <summary>Uma escrita que quebraria a invariante é revertida antes do commit.</summary>
    [SqlServerAdministracaoFact]
    public async Task UltimoAdministrador_RollbackSeAcaoInvalidaGravar()
    {
        await EmBancoIsolado(async options =>
        {
            int id;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var u = NovoAdmin("unico"); db.Usuarios.Add(u); await db.SaveChangesAsync(); id = u.Id;
            }
            await using var contexto = new SupermercadoEstoqueDbContext(options);
            var original = await contexto.Usuarios.AsNoTracking().SingleAsync(u => u.Id == id);
            // Simula uma action defeituosa que grava dentro da transação externa.
            var result = await ExecutarFiltroAsync(contexto, Principal(id), new object(), async () =>
            {
                var u = await contexto.Usuarios.SingleAsync(u => u.Id == id);
                u.Ativo = false; u.VersaoSessao = Guid.NewGuid(); await contexto.SaveChangesAsync();
                return new OkResult();
            });
            Assert.IsType<ConflictObjectResult>(result);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            var persistido = await conferir.Usuarios.SingleAsync(u => u.Id == id);
            Assert.True(persistido.Ativo);
            Assert.Equal(original.VersaoSessao, persistido.VersaoSessao);
        });
    }

    /// <summary>Mesmo o administrador não pode editar o perfil de recuperação via POST.</summary>
    [SqlServerAdministracaoFact]
    public async Task EdicaoPerfilRecuperacao_DeveNegarESalvarNada()
    {
        await EmBancoIsolado(async options =>
        {
            int id;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var u = NovoAdmin("admin"); db.Usuarios.Add(u); await db.SaveChangesAsync(); id = u.Id;
            }
            await using var contexto = new SupermercadoEstoqueDbContext(options);
            var controller = new PerfisController(contexto, new ServicoPermissoes(contexto));
            var result = await ExecutarFiltroAsync(contexto, Principal(id), controller,
                () => controller.Edit(1, new PerfilFormViewModel { Id = 1, Nome = "Administrador", Ativo = false }),
                R.PerfisVisualizar, R.PerfisEditar, R.AlterarPermissoes);
            Assert.IsType<ForbidResult>(result);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.True((await conferir.Perfis.SingleAsync(p => p.Id == 1)).Ativo);
            Assert.Equal(await conferir.Permissoes.CountAsync(), await conferir.PerfilPermissoes.CountAsync(pp => pp.PerfilId == 1));
        });
    }

    /// <summary>IDs de permissão inexistentes são rejeitados, inclusive para administrador.</summary>
    [SqlServerAdministracaoFact]
    public async Task CriarPerfilComIdInexistente_DeveNegarESalvarNada()
    {
        await EmBancoIsolado(async options =>
        {
            int id;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var u = NovoAdmin("admin"); db.Usuarios.Add(u); await db.SaveChangesAsync(); id = u.Id;
            }
            await using var contexto = new SupermercadoEstoqueDbContext(options);
            var controller = new PerfisController(contexto, new ServicoPermissoes(contexto));
            var result = await ExecutarFiltroAsync(contexto, Principal(id), controller,
                () => controller.Create(new PerfilFormViewModel { Nome = "Perfil inválido", PermissoesSelecionadas = new() { int.MaxValue } }),
                R.PerfisVisualizar, R.PerfisCriar, R.AlterarPermissoes);
            Assert.IsType<ForbidResult>(result);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.False(await conferir.Perfis.AnyAsync(p => p.Nome == "Perfil inválido"));
        });
    }

    /// <summary>Um delegado não pode propagar uma permissão administrativa que possui.</summary>
    [SqlServerAdministracaoFact]
    public async Task DelegadoNaoPodeCriarOutroAdministradorPorConcessoes()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararDelegacaoAsync(options);
            await using var db = new SupermercadoEstoqueDbContext(options);
            var controller = new PerfisController(db, new ServicoPermissoes(db));
            // A consulta de usuários passou a ser delegável na R2. O ataque deve tentar
            // propagar uma concessão sensível que o próprio delegado realmente possui.
            var permissaoSensivelId = await db.Permissoes
                .Where(p => p.Codigo == R.AlterarPermissoes).Select(p => p.Id).SingleAsync();
            Assert.True(await db.PerfilPermissoes.AnyAsync(pp =>
                pp.PerfilId == dados.PerfilAtor && pp.PermissaoId == permissaoSensivelId));
            var result = await ExecutarFiltroAsync(db, Principal(dados.Ator, dados.PerfilAtor), controller,
                () => controller.Create(new PerfilFormViewModel { Nome = "Escalada teste", Ativo = true,
                    PermissoesSelecionadas = new() { permissaoSensivelId } }),
                R.PerfisVisualizar, R.PerfisCriar, R.AlterarPermissoes);
            Assert.IsType<ForbidResult>(result);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.False(await conferir.Perfis.AnyAsync(p => p.Nome == "Escalada teste"));
        });
    }

    /// <summary>Um delegado não consegue atribuir o perfil de recuperação a uma conta operacional.</summary>
    [SqlServerAdministracaoFact]
    public async Task DelegadoNaoPodePromoverUsuarioAoPerfilAdministrador()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararDelegacaoAsync(options);
            await using var db = new SupermercadoEstoqueDbContext(options);
            var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
            var result = await ExecutarFiltroAsync(db, Principal(dados.Ator, dados.PerfilAtor), controller,
                () => controller.Edit(dados.Alvo, new EditarUsuarioViewModel { Id = dados.Alvo,
                    Nome = "Alvo teste", Email = "alvo@example.invalid", PerfilId = 1, Ativo = true }),
                R.UsuariosVisualizar, R.UsuariosEditar);
            Assert.IsType<ForbidResult>(result);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.Equal(dados.PerfilAlvo, (await conferir.Usuarios.SingleAsync(u => u.Id == dados.Alvo)).PerfilId);
        });
    }

    /// <summary>O gerente original não recebe acesso administrativo somente pelo nome.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteSemDelegacaoNaoEditaPerfilPadrao()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, false);
            await using var db = new SupermercadoEstoqueDbContext(options);
            var controller = new PerfisController(db, new ServicoPermissoes(db));
            var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                () => controller.Edit(3, new PerfilFormViewModel { Id = 3, Nome = "Operador", Ativo = false }),
                R.PerfisVisualizar, R.PerfisEditar, R.AlterarPermissoes);
            Assert.IsType<ForbidResult>(resultado);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.True((await conferir.Perfis.SingleAsync(p => p.Id == 3)).Ativo);
        });
    }

    /// <summary>Gerente autorizado edita Operador, preserva vínculos e revoga o cookie anterior.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteEditaOperadorERevogaSessaoAnterior()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                // Retira a autorização de entrada (ID 9); mantém os demais grants originais.
                var ids = await db.PerfilPermissoes.Where(p => p.PerfilId == 3 && p.PermissaoId != 9)
                    .Select(p => p.PermissaoId).ToListAsync();
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(3, new PerfilFormViewModel { Id = 3, Nome = "Operador", Ativo = true,
                        PermissoesSelecionadas = ids }), R.PerfisVisualizar, R.PerfisEditar, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.False(await conferir.PerfilPermissoes.AnyAsync(p => p.PerfilId == 3 && p.PermissaoId == 9));
            var perfil = await conferir.Perfis.SingleAsync(p => p.Id == 3);
            Assert.NotEqual(Guid.Empty, perfil.VersaoSessao);
            Assert.True(perfil.EhSistema);
            Assert.Equal(3, (await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador)).PerfilId);
            var seguranca = new SegurancaAdministrativa(conferir, new ServicoPermissoes(conferir));
            // O principal anterior carrega a versão original do perfil, não a recém-gerada.
            Assert.Null(await seguranca.ObterAtorAsync(Principal(dados.Operador, 3), default));
            Assert.True(await seguranca.ExisteAdministradorAsync(default));
        });
    }

    /// <summary>Gerente autorizado pode transferir uma conta operacional para Consulta, mas não para Gerente ou Administrador.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteAtribuiConsultaMasNaoPerfisPrivilegiados()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            foreach (var destino in new[] { 4, 2, 1 })
            {
                await using var db = new SupermercadoEstoqueDbContext(options);
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(dados.Operador, new EditarUsuarioViewModel { Id = dados.Operador,
                        Nome = "Operador teste", Email = "operador@example.invalid", PerfilId = destino, Ativo = true }),
                    R.UsuariosVisualizar, R.UsuariosEditar);
                if (destino == 4) Assert.IsType<RedirectToActionResult>(resultado);
                else Assert.IsType<ForbidResult>(resultado);
                await using var conferir = new SupermercadoEstoqueDbContext(options);
                var usuario = await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador);
                Assert.Equal(4, usuario.PerfilId);
                Assert.NotEqual(Guid.Empty, usuario.VersaoSessao);
            }
        });
    }

    /// <summary>Inativar perfil operacional vinculado mantém a conta, bloqueia seu acesso e permite reativação.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteInativaEReativaPerfilVinculadoSemExcluirUsuarios()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            foreach (var ativo in new[] { false, true })
            {
                await using var db = new SupermercadoEstoqueDbContext(options);
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                var ids = await db.PerfilPermissoes.Where(p => p.PerfilId == 3).Select(p => p.PermissaoId).ToListAsync();
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(3, new PerfilFormViewModel { Id = 3, Nome = "Operador", Ativo = ativo,
                        PermissoesSelecionadas = ids }), R.PerfisVisualizar, R.PerfisEditar, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
                await using var conferir = new SupermercadoEstoqueDbContext(options);
                var perfil = await conferir.Perfis.SingleAsync(p => p.Id == 3);
                Assert.Equal(ativo, perfil.Ativo);
                var usuario = await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador);
                Assert.True(usuario.Ativo);
                Assert.Equal(3, usuario.PerfilId);
                var seguranca = new SegurancaAdministrativa(conferir, new ServicoPermissoes(conferir));
                Assert.Null(await seguranca.ObterAtorAsync(Principal(usuario.Id, 3), default));
            }
        });
    }

    /// <summary>Gerente não consegue inserir uma concessão administrativa em Operador via POST manipulado.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteNaoConcedeAdministracaoAoOperador()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await using var db = new SupermercadoEstoqueDbContext(options);
            var ids = await db.PerfilPermissoes.Where(p => p.PerfilId == 3).Select(p => p.PermissaoId).ToListAsync();
            ids.Add(22); // Usuarios.AlterarPermissoes: o gerente possui, mas não pode repassar.
            var controller = new PerfisController(db, new ServicoPermissoes(db));
            var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                () => controller.Edit(3, new PerfilFormViewModel { Id = 3, Nome = "Operador", Ativo = true,
                    PermissoesSelecionadas = ids }), R.PerfisVisualizar, R.PerfisEditar, R.AlterarPermissoes);
            Assert.IsType<ForbidResult>(resultado);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.False(await conferir.PerfilPermissoes.AnyAsync(p => p.PerfilId == 3 && p.PermissaoId == 22));
            Assert.Equal(Guid.Empty, (await conferir.Perfis.SingleAsync(p => p.Id == 3)).VersaoSessao);
        });
    }

    /// <summary>Um perfil personalizado inativo e vinculado não pode ser atribuído nem excluído.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteNaoAtribuiPerfilInativoNemExcluiPerfilVinculado()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            int perfilId;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var perfil = new Perfil { Nome = "Auxiliar inativo", EhSistema = false, Ativo = false };
                perfil.PerfilPermissoes.Add(new PerfilPermissao { PermissaoId = 3 });
                db.Perfis.Add(perfil);
                await db.SaveChangesAsync();
                perfilId = perfil.Id;
                var vinculado = NovoAdmin("vinculado"); vinculado.PerfilId = perfilId;
                db.Usuarios.Add(vinculado);
                await db.SaveChangesAsync();
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(dados.Operador, new EditarUsuarioViewModel { Id = dados.Operador,
                        Nome = "Operador teste", Email = "operador@example.invalid", PerfilId = perfilId, Ativo = true }),
                    R.UsuariosVisualizar, R.UsuariosEditar);
                Assert.IsType<ViewResult>(resultado);
                Assert.False(controller.ModelState.IsValid);
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.DeleteConfirmed(perfilId), R.PerfisVisualizar, R.PerfisExcluir, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
                Assert.NotNull(controller.TempData["Erro"]);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.True(await conferir.Perfis.AnyAsync(p => p.Id == perfilId && !p.Ativo));
            Assert.Equal(1, await conferir.Usuarios.CountAsync(u => u.PerfilId == perfilId));
            Assert.Equal(3, (await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador)).PerfilId);
        });
    }

    /// <summary>O gerente pode administrar conta e perfil com consultas concedidas pelo proprietário.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteGerenciaPerfilCriadoPeloAdministradorComConsultas()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            int perfilId, usuarioId;
            Guid versaoPerfilOriginal;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var adminId = await db.Usuarios.Where(u => u.PerfilId == 1).Select(u => u.Id).SingleAsync();
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(adminId), controller,
                    () => controller.Create(new PerfilFormViewModel { Nome = "Auxiliar consulta", Ativo = true,
                        PermissoesSelecionadas = new() { 3, 18, 23 } }),
                    R.PerfisVisualizar, R.PerfisCriar, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
                var perfilCriado = await db.Perfis.SingleAsync(p => p.Nome == "Auxiliar consulta");
                perfilId = perfilCriado.Id; versaoPerfilOriginal = perfilCriado.VersaoSessao;
                var conta = NovoAdmin("auxiliar"); conta.PerfilId = perfilId;
                db.Usuarios.Add(conta); await db.SaveChangesAsync(); usuarioId = conta.Id;
                // Confirma que a sessão simulada era válida antes das alterações.
                var segurancaInicial = new SegurancaAdministrativa(db, new ServicoPermissoes(db));
                Assert.NotNull(await segurancaInicial.ObterAtorAsync(
                    Principal(usuarioId, perfilId, versaoPerfil: versaoPerfilOriginal), default));
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(usuarioId, new EditarUsuarioViewModel { Id = usuarioId,
                        Nome = "Auxiliar atualizado", Email = "auxiliar@example.invalid", PerfilId = perfilId, Ativo = true }),
                    R.UsuariosVisualizar, R.UsuariosEditar);
                Assert.IsType<RedirectToActionResult>(resultado);
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(perfilId, new PerfilFormViewModel { Id = perfilId, Nome = "Auxiliar consulta", Ativo = true,
                        PermissoesSelecionadas = new() { 3, 18 } }), R.PerfisVisualizar, R.PerfisEditar, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            var contaFinal = await conferir.Usuarios.SingleAsync(u => u.Id == usuarioId);
            Assert.Equal("Auxiliar atualizado", contaFinal.Nome);
            Assert.Equal(perfilId, contaFinal.PerfilId);
            Assert.NotEqual(Guid.Empty, contaFinal.VersaoSessao);
            Assert.NotEqual(versaoPerfilOriginal, (await conferir.Perfis.SingleAsync(p => p.Id == perfilId)).VersaoSessao);
            Assert.Equal(new[] { 3, 18 }, await conferir.PerfilPermissoes.Where(p => p.PerfilId == perfilId)
                .OrderBy(p => p.PermissaoId).Select(p => p.PermissaoId).ToArrayAsync());
            var seguranca = new SegurancaAdministrativa(conferir, new ServicoPermissoes(conferir));
            Assert.Null(await seguranca.ObterAtorAsync(
                Principal(usuarioId, perfilId, versaoPerfil: versaoPerfilOriginal), default));
            Assert.True(await seguranca.ExisteAdministradorAsync(default));
        });
    }

    /// <summary>Um gerente pode criar e excluir um perfil de consulta personalizado sem vínculos.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteCriaEExcluiPerfilComConsultasSemVinculos()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            int perfilId;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Create(new PerfilFormViewModel { Nome = "Consulta temporária", Ativo = true,
                        PermissoesSelecionadas = new() { 18, 23 } }), R.PerfisVisualizar, R.PerfisCriar, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
                perfilId = await db.Perfis.Where(p => p.Nome == "Consulta temporária").Select(p => p.Id).SingleAsync();
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new PerfisController(db, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.DeleteConfirmed(perfilId), R.PerfisVisualizar, R.PerfisExcluir, R.AlterarPermissoes);
                Assert.IsType<RedirectToActionResult>(resultado);
                Assert.NotNull(controller.TempData["Sucesso"]);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.False(await conferir.Perfis.AnyAsync(p => p.Id == perfilId));
            Assert.False(await conferir.PerfilPermissoes.AnyAsync(p => p.PerfilId == perfilId));
        });
    }

    /// <summary>Manter o perfil inativo permite corrigir cadastro e desativar, mas não reativar a conta.</summary>
    [SqlServerAdministracaoFact]
    public async Task PerfilInativoPermiteEdicaoCadastralMasNaoReativacao()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var perfil = await db.Perfis.SingleAsync(p => p.Id == 3);
                perfil.Ativo = false; await db.SaveChangesAsync();
            }
            // O primeiro POST mantém o vínculo, corrige o cadastro e desativa a conta.
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(dados.Operador, new EditarUsuarioViewModel { Id = dados.Operador,
                        Nome = "Operador suspenso", Email = "operador@example.invalid", PerfilId = 3, Ativo = false }),
                    R.UsuariosVisualizar, R.UsuariosEditar);
                Assert.IsType<RedirectToActionResult>(resultado);
            }
            Guid versao;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var conta = await db.Usuarios.AsNoTracking().SingleAsync(u => u.Id == dados.Operador);
                Assert.False(conta.Ativo); Assert.Equal("Operador suspenso", conta.Nome);
                Assert.Equal(3, conta.PerfilId); versao = conta.VersaoSessao;
                Assert.NotEqual(Guid.Empty, versao);
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(dados.Operador, new EditarUsuarioViewModel { Id = dados.Operador,
                        Nome = conta.Nome, Email = conta.Email, PerfilId = 3, Ativo = true }),
                    R.UsuariosVisualizar, R.UsuariosEditar);
                Assert.IsType<ViewResult>(resultado);
                Assert.False(controller.ModelState.IsValid);
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.AlternarStatus(dados.Operador), R.UsuariosVisualizar, R.UsuariosDesativar);
                Assert.IsType<ForbidResult>(resultado);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            var persistido = await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador);
            Assert.False(persistido.Ativo); Assert.Equal(versao, persistido.VersaoSessao);
            Assert.Equal(3, persistido.PerfilId);
        });
    }

    /// <summary>Um gerente não pode tomar controle de conta personalizada com poder de edição administrativa.</summary>
    [SqlServerAdministracaoFact]
    public async Task GerenteNaoEditaNemRedefineSenhaDeContaComPoderSensivel()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            int alvoId, perfilId;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var perfil = new Perfil { Nome = "Gestão sensível", Ativo = true, EhSistema = false };
                perfil.PerfilPermissoes.Add(new PerfilPermissao { PermissaoId = 18 });
                perfil.PerfilPermissoes.Add(new PerfilPermissao { PermissaoId = 20 });
                db.Perfis.Add(perfil); await db.SaveChangesAsync(); perfilId = perfil.Id;
                var conta = NovoAdmin("gestor"); conta.PerfilId = perfilId;
                db.Usuarios.Add(conta); await db.SaveChangesAsync(); alvoId = conta.Id;
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.Edit(alvoId, new EditarUsuarioViewModel { Id = alvoId, Nome = "Alterado",
                        Email = "gestor@example.invalid", PerfilId = 3, Ativo = true }), R.UsuariosVisualizar, R.UsuariosEditar);
                Assert.IsType<ForbidResult>(resultado);
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), controller,
                    () => controller.RedefinirSenha(alvoId, new RedefinirSenhaViewModel { Id = alvoId,
                        NovaSenha = "Senha-apenas-teste-123!" }), R.UsuariosVisualizar, R.UsuariosEditar, R.AlterarPermissoes);
                Assert.IsType<ForbidResult>(resultado);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            var contaFinal = await conferir.Usuarios.SingleAsync(u => u.Id == alvoId);
            Assert.Equal(perfilId, contaFinal.PerfilId); Assert.Equal("gestor", contaFinal.Nome);
            Assert.Equal("nao-utilizado-em-teste", contaFinal.SenhaHash);
            Assert.Equal(Guid.Empty, contaFinal.VersaoSessao);
        });
    }

    // Configura somente o banco descartável: simula uma concessão explícita pelo proprietário.
    /// <summary>Gerente só executa o ciclo de vida quando recebe cada direito correspondente.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_ArquivarDesarquivarEReativarSeparadamente()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                var resultado = await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Arquivar(dados.Operador), R.UsuariosVisualizar, R.UsuariosArquivar);
                Assert.IsType<ForbidResult>(resultado);
            }
            await ConcederCicloAsync(options, 30);
            var inicial = Principal(dados.Operador, 3);
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                Assert.NotNull(await new SegurancaAdministrativa(db, new ServicoPermissoes(db)).ObterAtorAsync(inicial, default));
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                Assert.IsType<RedirectToActionResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Arquivar(dados.Operador), R.UsuariosVisualizar, R.UsuariosArquivar));
            }
            Guid versaoArquivada;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var u = await db.Usuarios.AsNoTracking().SingleAsync(x => x.Id == dados.Operador);
                Assert.False(u.Ativo); Assert.NotNull(u.DataArquivamentoUtc);
                Assert.NotEqual(Guid.Empty, u.VersaoSessao); versaoArquivada = u.VersaoSessao;
                Assert.Null(await new SegurancaAdministrativa(db, new ServicoPermissoes(db)).ObterAtorAsync(inicial, default));
                Assert.Empty(await new ServicoPermissoes(db).ObterPermissoesAsync(inicial));
                Assert.Equal(0, await CicloVidaUsuarios.RegistrarAcessoAsync(db, u.Id, u.PerfilId,
                    u.VersaoSessao, Guid.Empty, DateTime.Now));
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Desarquivar(u.Id), R.UsuariosVisualizar, R.UsuariosDesarquivar));
                Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.AlternarStatus(u.Id), R.UsuariosVisualizar, R.UsuariosDesativar));
            }
            await ConcederCicloAsync(options, 31);
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                Assert.IsType<RedirectToActionResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Desarquivar(dados.Operador), R.UsuariosVisualizar, R.UsuariosDesarquivar));
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var u = await db.Usuarios.AsNoTracking().SingleAsync(x => x.Id == dados.Operador);
                Assert.False(u.Ativo); Assert.Null(u.DataArquivamentoUtc); Assert.NotEqual(versaoArquivada, u.VersaoSessao);
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                Assert.IsType<JsonResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.AlternarStatus(u.Id), R.UsuariosVisualizar, R.UsuariosDesativar));
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.True((await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador)).Ativo);
            Assert.Null(await new SegurancaAdministrativa(conferir, new ServicoPermissoes(conferir)).ObterAtorAsync(inicial, default));
        });
    }

    /// <summary>Contas arquivadas não podem ser editadas, reativadas ou ter senha redefinida por POST direto.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_ArquivadoBloqueiaEdicaoSenhaEAtivacao()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await using var db = new SupermercadoEstoqueDbContext(options);
            var u = await db.Usuarios.SingleAsync(x => x.Id == dados.Operador);
            u.Ativo = false; u.DataArquivamentoUtc = DateTime.UtcNow; u.VersaoSessao = Guid.NewGuid();
            await db.SaveChangesAsync();
            var versao = u.VersaoSessao; var nome = u.Nome; var hash = u.SenhaHash;
            var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
            var ator = Principal(dados.Gerente, 2);
            Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, ator, c,
                () => c.Edit(u.Id, new EditarUsuarioViewModel { Id = u.Id, Nome = "Nome adulterado", Email = u.Email, PerfilId = 3, Ativo = true }),
                R.UsuariosVisualizar, R.UsuariosEditar));
            Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, ator, c,
                () => c.RedefinirSenha(u.Id, new RedefinirSenhaViewModel { Id = u.Id }), R.UsuariosVisualizar, R.UsuariosEditar, R.AlterarPermissoes));
            Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, ator, c,
                () => c.AlternarStatus(u.Id), R.UsuariosVisualizar, R.UsuariosDesativar));
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            var final = await conferir.Usuarios.SingleAsync(x => x.Id == u.Id);
            Assert.False(final.Ativo); Assert.NotNull(final.DataArquivamentoUtc);
            Assert.Equal(nome, final.Nome); Assert.Equal(hash, final.SenhaHash); Assert.Equal(versao, final.VersaoSessao);
        });
    }

    /// <summary>Somente uma conta nunca utilizada e sem dependências pode ser excluída pelo gerente autorizado.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_ExclusaoCondicionalRespeitaHistoricoELogin()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await ConcederCicloAsync(options, 30, 32);
            int livre, acessou, vinculada, legado;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var a = ContaNova("livre"); var b = ContaNova("acessou"); b.UltimoAcesso = DateTime.Now;
                var c = ContaNova("vinculada"); var d = ContaNova("legado");
                var produto = new Produto { Nome = "Produto teste", Codigo = "CICLO", Categoria = "Teste", UnidadeMedida = "UN", PrecoVenda = 2, PrecoCusto = 1 };
                db.AddRange(a,b,c,d,produto); await db.SaveChangesAsync();
                livre = a.Id; acessou = b.Id; vinculada = c.Id; legado = d.Id;
                db.MovimentacoesEstoque.AddRange(MovimentoTeste(produto.Id, vinculada, "Nome anterior"),
                    MovimentoTeste(produto.Id, null, "  LEGADO  "));
                await db.SaveChangesAsync();
            }
            foreach (var id in new[] { acessou, vinculada, legado, dados.Operador })
            {
                await using var db = new SupermercadoEstoqueDbContext(options);
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                Assert.IsType<ConflictObjectResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Excluir(id), R.UsuariosVisualizar, R.UsuariosExcluir));
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                Assert.IsType<RedirectToActionResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Excluir(livre), R.UsuariosVisualizar, R.UsuariosExcluir));
                Assert.IsType<RedirectToActionResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Arquivar(vinculada), R.UsuariosVisualizar, R.UsuariosArquivar));
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.False(await conferir.Usuarios.AnyAsync(u => u.Id == livre));
            Assert.Equal(4, await conferir.Usuarios.CountAsync(u => new[] { acessou, vinculada, legado, dados.Operador }.Contains(u.Id)));
            Assert.NotNull((await conferir.Usuarios.SingleAsync(u => u.Id == vinculada)).DataArquivamentoUtc);
            Assert.True(await conferir.MovimentacoesEstoque.AnyAsync(m => m.UsuarioId == vinculada && m.UsuarioResponsavel == "Nome anterior"));
            Assert.Equal(2, await conferir.MovimentacoesEstoque.CountAsync());
        });
    }

    /// <summary>A chave estrangeira real impede a perda da autoria mesmo fora da aplicação.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_BancoNaoAnulaAutorEImpoeArquivadoInativo()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var produto = new Produto { Nome = "Teste", Codigo = "FK", Categoria = "Teste", UnidadeMedida = "UN" };
                db.Produtos.Add(produto); await db.SaveChangesAsync();
                db.MovimentacoesEstoque.Add(MovimentoTeste(produto.Id, dados.Operador, "Operador")); await db.SaveChangesAsync();
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var ex = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM dbo.Usuarios WHERE Id = {dados.Operador}"));
                Assert.Equal(547, ex.Number);
            }
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var ex = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE dbo.Usuarios SET DataArquivamentoUtc = SYSUTCDATETIME(), Ativo = 1 WHERE Id = {dados.Operador}"));
                Assert.Equal(547, ex.Number);
            }
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            Assert.True(await conferir.MovimentacoesEstoque.AnyAsync(m => m.UsuarioId == dados.Operador));
            Assert.Null((await conferir.Usuarios.SingleAsync(u => u.Id == dados.Operador)).DataArquivamentoUtc);
        });
    }

    /// <summary>Login e exclusão concorrentes não podem ambos obter sucesso para uma conta inédita.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_LoginConcorrenteComExclusao()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await ConcederCicloAsync(options, 32);
            int id;
            await using (var db = new SupermercadoEstoqueDbContext(options))
            {
                var u = ContaNova("concorrente"); db.Usuarios.Add(u); await db.SaveChangesAsync(); id = u.Id;
            }
            var inicio = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<int> Login()
            {
                await inicio.Task;
                await using var db = new SupermercadoEstoqueDbContext(options);
                return await CicloVidaUsuarios.RegistrarAcessoAsync(db, id, 3, Guid.Empty, Guid.Empty, DateTime.Now);
            }
            async Task<IActionResult?> Excluir()
            {
                await inicio.Task;
                await using var db = new SupermercadoEstoqueDbContext(options);
                var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
                return await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Excluir(id), R.UsuariosVisualizar, R.UsuariosExcluir);
            }
            var login = Login(); var excluir = Excluir(); inicio.SetResult(true);
            await Task.WhenAll(login, excluir);
            await using var conferir = new SupermercadoEstoqueDbContext(options);
            var final = await conferir.Usuarios.SingleOrDefaultAsync(u => u.Id == id);
            if (await login == 1)
            { Assert.IsType<ConflictObjectResult>(await excluir); Assert.NotNull(final); Assert.NotNull(final!.UltimoAcesso); }
            else
            { Assert.Equal(0, await login); Assert.IsType<RedirectToActionResult>(await excluir); Assert.Null(final); }
        });
    }

    /// <summary>Os novos direitos não autorizam alcançar contas de recuperação ou contas de nível superior.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_ProtegeAdministradorEPropriaConta()
    {
        await EmBancoIsolado(async options =>
        {
            var dados = await PrepararGerenteAsync(options, true);
            await ConcederCicloAsync(options, 30, 31, 32);
            await using var db = new SupermercadoEstoqueDbContext(options);
            var admin = await db.Usuarios.SingleAsync(u => u.PerfilId == 1);
            var c = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
            foreach (var alvo in new[] { admin.Id, dados.Gerente })
            {
                Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Arquivar(alvo), R.UsuariosVisualizar, R.UsuariosArquivar));
                Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, Principal(dados.Gerente, 2), c,
                    () => c.Excluir(alvo), R.UsuariosVisualizar, R.UsuariosExcluir));
            }
            Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, Principal(admin.Id), c,
                () => c.Excluir(admin.Id), R.UsuariosVisualizar, R.UsuariosExcluir));
            Assert.IsType<ForbidResult>(await ExecutarFiltroAsync(db, Principal(admin.Id), c,
                () => c.Arquivar(admin.Id), R.UsuariosVisualizar, R.UsuariosArquivar));
            Assert.True(await new SegurancaAdministrativa(db, new ServicoPermissoes(db)).ExisteAdministradorAsync(default));
        });
    }

    /// <summary>Aplica migrations reais sobre a versão anterior e preserva contas, histórico e grants.</summary>
    [SqlServerAdministracaoFact]
    public async Task CicloVida_MigrationPreservaDadosEConcedeSomenteAoAdministrador()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("VALHALLA_NUC02_TEST_SQL"));
        if (!string.Equals(cs.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Informe uma conexão de teste apontando explicitamente para master.");
        cs.InitialCatalog = "Valhalla_NUC02C_Migracao_" + Guid.NewGuid().ToString("N"); cs.Pooling = false;
        var options = new DbContextOptionsBuilder<SupermercadoEstoqueDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new SupermercadoEstoqueDbContext(options);
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261209114046_AdicionarVersaoSessao");
            // O modelo novo ainda não pode ler Usuarios neste momento. Insere com o esquema antigo.
            await db.Database.ExecuteSqlRawAsync(@"INSERT INTO dbo.Usuarios
                (Nome,Email,SenhaHash,PerfilId,Ativo,PrimeiroAcesso,DataCriacao,VersaoSessao)
                VALUES (N'Legado',N'legado@example.invalid',N'hash-teste',3,0,0,SYSDATETIME(),'00000000-0000-0000-0000-000000000000');
                INSERT INTO dbo.PerfilPermissoes (PerfilId,PermissaoId) VALUES (2,20);
                INSERT INTO dbo.Produtos (Nome,Codigo,Categoria,UnidadeMedida,PrecoVenda,PrecoCusto,QuantidadeEstoque,EstoqueMinimo,Ativo,ProducaoPropria)
                VALUES (N'Produto legado',N'LEGADO',N'Teste',N'UN',2,1,1,0,1,0);
                INSERT INTO dbo.MovimentacoesEstoque (ProdutoId,UsuarioId,UsuarioResponsavel,TipoMovimentacao,Quantidade,Motivo,DataMovimentacao,EstoqueAnterior,EstoqueAtual)
                SELECT p.Id,u.Id,N'Legado',0,1,N'Teste',SYSDATETIME(),0,1 FROM dbo.Produtos p CROSS JOIN dbo.Usuarios u;");
            await migrator.MigrateAsync();
            Assert.Equal(32, await db.Permissoes.CountAsync());
            Assert.Equal(32, await db.PerfilPermissoes.CountAsync(g => g.PerfilId == 1));
            Assert.Equal(19, await db.PerfilPermissoes.CountAsync(g => g.PerfilId == 2));
            Assert.False(await db.PerfilPermissoes.AnyAsync(g => g.PerfilId != 1 && g.PermissaoId >= 30));
            Assert.NotEqual(Guid.Empty, (await db.Perfis.AsNoTracking().SingleAsync(p => p.Id == 1)).VersaoSessao);
            var conta = await db.Usuarios.AsNoTracking().SingleAsync();
            Assert.Equal("Legado", conta.Nome); Assert.False(conta.Ativo); Assert.Null(conta.DataArquivamentoUtc);
            Assert.True(await db.MovimentacoesEstoque.AnyAsync(m => m.UsuarioId == conta.Id && m.UsuarioResponsavel == "Legado"));
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            // Down sem contas arquivadas é permitido e remove apenas os novos direitos.
            await migrator.MigrateAsync("20261209114046_AdicionarVersaoSessao");
            Assert.Equal(29, await db.Permissoes.CountAsync());
            Assert.Equal(19, await db.PerfilPermissoes.CountAsync(g => g.PerfilId == 2));
            await migrator.MigrateAsync();
            Assert.Equal(32, await db.Permissoes.CountAsync());
            Assert.Equal("Legado", (await db.Usuarios.AsNoTracking().SingleAsync()).Nome);
            Assert.True(await db.MovimentacoesEstoque.AnyAsync(m => m.UsuarioId == conta.Id));
            // A FK da migration, não apenas a de EnsureCreated, protege a autoria.
            var fk = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM dbo.Usuarios WHERE Id = {conta.Id}"));
            Assert.Equal(547, fk.Number);
            await db.Usuarios.Where(u => u.Id == conta.Id).ExecuteUpdateAsync(set => set
                .SetProperty(u => u.DataArquivamentoUtc, (DateTime?)DateTime.UtcNow));
            var bloqueio = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync("20261209114046_AdicionarVersaoSessao"));
            Assert.Equal(51003, bloqueio.Number);
            Assert.Equal(32, await db.Permissoes.CountAsync());
            Assert.NotNull((await db.Usuarios.AsNoTracking().SingleAsync()).DataArquivamentoUtc);
            Assert.True(await db.MovimentacoesEstoque.AnyAsync(m => m.UsuarioId == conta.Id));
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    /// <summary>Concede ao gerente somente os IDs pedidos, em banco descartável.</summary>
    /// <param name="options">Opções do contexto isolado.</param>
    /// <param name="ids">Direitos de ciclo de vida a conceder.</param>
    /// <returns>Tarefa de preparação do cenário.</returns>
    private static async Task ConcederCicloAsync(DbContextOptions<SupermercadoEstoqueDbContext> options, params int[] ids)
    {
        await using var db = new SupermercadoEstoqueDbContext(options);
        foreach (var id in ids) db.PerfilPermissoes.Add(new PerfilPermissao { PerfilId = 2, PermissaoId = id });
        await db.SaveChangesAsync();
    }

    /// <summary>Cria conta de teste operacional que nunca realizou login.</summary>
    /// <param name="nome">Identificador único do cenário.</param>
    /// <returns>Conta inédita com perfil Operador.</returns>
    private static Usuario ContaNova(string nome) => new()
    { Nome = nome, Email = nome + "@example.invalid", PerfilId = 3, SenhaHash = "hash-teste", PrimeiroAcesso = true, Ativo = true, VersaoSessao = Guid.Empty };

    /// <summary>Cria movimentação de teste com autoria vinculada ou legada.</summary>
    /// <param name="produtoId">Produto persistido.</param>
    /// <param name="usuarioId">Autor persistido, ou nulo em registro legado.</param>
    /// <param name="nome">Nome histórico do responsável.</param>
    /// <returns>Movimentação válida para o cenário.</returns>
    private static MovimentacaoEstoque MovimentoTeste(int produtoId, int? usuarioId, string nome) => new()
    { ProdutoId = produtoId, UsuarioId = usuarioId, UsuarioResponsavel = nome, TipoMovimentacao = TipoMovimentacao.Entrada,
        Quantidade = 1, Motivo = "Teste de integridade", DataMovimentacao = DateTime.Now, EstoqueAnterior = 0, EstoqueAtual = 1 };

    private static async Task<(int Gerente, int Operador)> PrepararGerenteAsync(
        DbContextOptions<SupermercadoEstoqueDbContext> options, bool autorizar)
    {
        await using var db = new SupermercadoEstoqueDbContext(options);
        if (autorizar)
        {
            // O seed contém Usuarios.Visualizar (18). Os oito demais são opcionais.
            foreach (var id in Enumerable.Range(19, 8))
                db.PerfilPermissoes.Add(new PerfilPermissao { PerfilId = 2, PermissaoId = id });
        }
        var admin = NovoAdmin("admin");
        var gerente = NovoAdmin("gerente"); gerente.PerfilId = 2;
        var operador = NovoAdmin("operador"); operador.PerfilId = 3;
        db.Usuarios.AddRange(admin, gerente, operador);
        await db.SaveChangesAsync();
        return (gerente.Id, operador.Id);
    }

    private static async Task<(int Ator, int PerfilAtor, int Alvo, int PerfilAlvo)> PrepararDelegacaoAsync(
        DbContextOptions<SupermercadoEstoqueDbContext> options)
    {
        await using var db = new SupermercadoEstoqueDbContext(options);
        var perfilAtor = new Perfil { Nome = "Supervisor teste", Ativo = true, EhSistema = false };
        foreach (var id in new[] { 3, 18, 19, 20, 21, 22, 23, 24, 25, 26 })
            perfilAtor.PerfilPermissoes.Add(new PerfilPermissao { PermissaoId = id });
        var perfilAlvo = new Perfil { Nome = "Operacional teste", Ativo = true, EhSistema = false };
        perfilAlvo.PerfilPermissoes.Add(new PerfilPermissao { PermissaoId = 3 });
        db.Perfis.AddRange(perfilAtor, perfilAlvo); await db.SaveChangesAsync();
        var admin = NovoAdmin("admin");
        var ator = NovoAdmin("supervisor"); ator.PerfilId = perfilAtor.Id;
        var alvo = NovoAdmin("alvo"); alvo.PerfilId = perfilAlvo.Id;
        db.Usuarios.AddRange(admin, ator, alvo); await db.SaveChangesAsync();
        return (ator.Id, perfilAtor.Id, alvo.Id, perfilAlvo.Id);
    }

    private static Usuario NovoAdmin(string nome) => new()
    {
        Nome = nome, Email = nome + "@example.invalid", PerfilId = 1,
        // Hash não utilizado nestes testes: a identidade autenticada é simulada.
        SenhaHash = "nao-utilizado-em-teste", Ativo = true, PrimeiroAcesso = false,
        VersaoSessao = Guid.Empty
    };

    /// <summary>Cria um principal simulado com as versões efetivas da sessão de teste.</summary>
    /// <param name="id">Identificador da conta.</param>
    /// <param name="perfilId">Identificador do perfil.</param>
    /// <param name="versaoUsuario">Versão da conta; vazia para os fixtures originais.</param>
    /// <param name="versaoPerfil">Versão do perfil; vazia para os fixtures originais.</param>
    /// <returns>Identidade autenticada simulada, sem emitir cookie real.</returns>
    private static ClaimsPrincipal Principal(int id, int perfilId = 1,
        Guid? versaoUsuario = null, Guid? versaoPerfil = null) => new(new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim("PerfilId", perfilId.ToString()),
        new Claim(ValidadorSessao.ClaimVersaoUsuario, (versaoUsuario ?? Guid.Empty).ToString("D")),
        new Claim(ValidadorSessao.ClaimVersaoPerfil, (versaoPerfil ?? Guid.Empty).ToString("D"))
    }, "Teste"));

    private static async Task<IActionResult?> AlterarStatusAsync(DbContextOptions<SupermercadoEstoqueDbContext> options,
        int ator, int alvo, Task inicio)
    {
        await inicio;
        await using var db = new SupermercadoEstoqueDbContext(options);
        var controller = new UsuariosController(db, NullLogger<UsuariosController>.Instance, new ServicoPermissoes(db));
        return await ExecutarFiltroAsync(db, Principal(ator), controller, () => controller.AlternarStatus(alvo));
    }

    /// <summary>Executa a action diretamente sob o filtro transacional real, com os serviços MVC necessários.</summary>
    /// <param name="db">Contexto do banco SQL descartável do cenário.</param>
    /// <param name="principal">Identidade simulada, revalidada pelo filtro.</param>
    /// <param name="controller">Controller ou objeto utilizado no cenário de rollback.</param>
    /// <param name="executar">Action ou operação assíncrona a ser executada.</param>
    /// <param name="codigos">Permissões exigidas pelo cenário; vazio usa as de alteração de status.</param>
    /// <returns>Resultado do filtro ou da action, sem executar a resposta HTTP.</returns>
    /// <remarks>Não substitui o pipeline HTTP completo. O filtro, as regras, o EF Core e a
    /// transação SQL permanecem reais. O serviço de URLs permite construir RedirectToActionResult
    /// sem iniciar um servidor ou simular o resultado das actions.</remarks>
    private static async Task<IActionResult?> ExecutarFiltroAsync(SupermercadoEstoqueDbContext db,
        ClaimsPrincipal principal, object controller, Func<Task<IActionResult>> executar, params string[] codigos)
    {
        var servico = new ServicoPermissoes(db);
        // RedirectToAction acessa ControllerBase.Url, que resolve IUrlHelperFactory.
        // Usamos a implementação MVC real; não interceptamos exceções nem forjamos redirecionamentos.
        using var provider = new ServiceCollection()
            .AddSingleton<IServicoPermissoes>(servico)
            .AddSingleton<IUrlHelperFactory, UrlHelperFactory>()
            .BuildServiceProvider();
        var http = new DefaultHttpContext { User = principal, RequestServices = provider };
        http.Request.Method = "POST"; http.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var action = new ActionContext(http, new RouteData(), new ControllerActionDescriptor());
        if (controller is Controller mvc)
        {
            mvc.ControllerContext = new ControllerContext(action);
            // As actions de sucesso usam TempData. Neste teste direto não há middleware de sessão.
            mvc.TempData = new TempDataDictionary(http, new TempDataEmMemoria());
        }
        if (codigos.Length == 0) codigos = new[] { R.UsuariosVisualizar, R.UsuariosDesativar };
        IList<IFilterMetadata> filtros = codigos.Select(c => (IFilterMetadata)new AutorizaPermissaoAttribute(c)).ToList();
        var antes = new ActionExecutingContext(action, filtros, new Dictionary<string, object?>(), controller);
        ActionExecutedContext? depois = null;
        var filtro = new TransacaoAdministrativaFilter(db, servico, NullLogger<TransacaoAdministrativaFilter>.Instance);
        await filtro.OnActionExecutionAsync(antes, async () =>
        {
            depois = new ActionExecutedContext(action, filtros, controller) { Result = await executar() };
            return depois;
        });
        return antes.Result ?? depois?.Result;
    }

    // Provedor local para as mensagens de resultado das actions; não simula autenticação.
    private sealed class TempDataEmMemoria : ITempDataProvider
    {
        /// <summary>Retorna os dados iniciais de uma requisição de teste.</summary>
        /// <param name="context">Contexto HTTP simulado.</param>
        /// <returns>Dicionário vazio para a requisição.</returns>
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        /// <summary>Dispensa persistência entre requisições neste teste direto.</summary>
        /// <param name="context">Contexto HTTP simulado.</param>
        /// <param name="values">Mensagens temporárias da action.</param>
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static async Task EmBancoIsolado(Func<DbContextOptions<SupermercadoEstoqueDbContext>, Task> teste)
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("VALHALLA_NUC02_TEST_SQL"));
        if (!string.Equals(cs.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Informe uma conexão de teste apontando explicitamente para master.");
        // O nome é gerado internamente; nenhum banco informado pelo usuário será excluído.
        cs.InitialCatalog = "Valhalla_NUC02_Test_" + Guid.NewGuid().ToString("N");
        cs.Pooling = false;
        var options = new DbContextOptionsBuilder<SupermercadoEstoqueDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new SupermercadoEstoqueDbContext(options);
        try
        {
            await db.Database.EnsureCreatedAsync();
            await teste(options);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
