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
