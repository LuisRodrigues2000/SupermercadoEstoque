using System.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Web.Authorization;

namespace SupermercadoEstoque.Web.Filters;

/// <summary>Serializa e protege alterações administrativas dos dois controllers.</summary>
/// <remarks>A trava SQL é compartilhada por instâncias da aplicação no mesmo banco.
/// Todas as futuras escritas administrativas devem utilizar a mesma coordenação.
/// Não protege alterações feitas diretamente por SQL externo.</remarks>
public sealed class TransacaoAdministrativaFilter : IAsyncActionFilter
{
    private readonly SupermercadoEstoqueDbContext _db;
    private readonly SegurancaAdministrativa _seguranca;
    private readonly ILogger<TransacaoAdministrativaFilter> _logger;

    /// <summary>Inicializa o filtro com os serviços da requisição.</summary>
    /// <param name="db">Contexto canônico, compartilhado com o controller.</param>
    /// <param name="permissoes">Serviço central de permissões.</param>
    /// <param name="logger">Registro de falhas operacionais.</param>
    public TransacaoAdministrativaFilter(SupermercadoEstoqueDbContext db,
        IServicoPermissoes permissoes, ILogger<TransacaoAdministrativaFilter> logger)
    { _db = db; _seguranca = new(db, permissoes); _logger = logger; }

    /// <summary>Executa POST administrativo sob trava, revalida acesso e verifica a invariante.</summary>
    /// <param name="context">Contexto MVC da action.</param>
    /// <param name="next">Delegado que executa a action.</param>
    /// <returns>Tarefa que representa a execução protegida.</returns>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!HttpMethods.IsPost(context.HttpContext.Request.Method))
        { await next(); return; }

        var ct = context.HttpContext.RequestAborted;
        // Não aceitar um provedor que não implemente a coordenação prevista.
        if (!_db.Database.IsSqlServer())
        { context.Result = new StatusCodeResult(503); return; }

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            // A trava pertence à transação; COMMIT/ROLLBACK a libera automaticamente.
            // Uma única chave ordena alterações de usuários E perfis, inclusive entre processos.
            await _db.Database.ExecuteSqlRawAsync(@"
DECLARE @resultado int;
EXEC @resultado = sys.sp_getapplock
    @Resource = N'ValhallaEstoque.NUC02.Administracao',
    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
IF @resultado < 0 THROW 51001, N'Alteração administrativa ocupada.', 1;", ct);
        }
        catch (SqlException ex) when (ex.Number == 51001 || ex.Number == 1205 || ex.Number == -2)
        {
            _logger.LogWarning("Trava administrativa indisponível (SQL {Numero}).", ex.Number);
            context.Result = new ObjectResult(new { success = false,
                message = "Outra alteração administrativa está em andamento. Atualize a página e tente novamente." }) { StatusCode = 409 };
            return; // Dispose da transação reverte qualquer trabalho não confirmado.
        }

        if (await _seguranca.ObterAtorAsync(context.HttpContext.User, ct) is null)
        { context.Result = new ChallengeResult(); return; }

        // Reexecuta os mesmos filtros da NUC-01 após a espera pela trava.
        // Antiforgery e autorização MVC continuam rodando antes deste filtro.
        var filtros = context.Filters.OfType<AutorizaPermissaoAttribute>().ToArray();
        if (filtros.Length == 0)
        { context.Result = new ForbidResult(); return; }
        foreach (var filtro in filtros)
        {
            var autorizacao = new AuthorizationFilterContext(context, context.Filters);
            await filtro.OnAuthorizationAsync(autorizacao);
            if (autorizacao.Result is not null)
            { context.Result = autorizacao.Result; return; }
        }

        if (!await _seguranca.ExisteAdministradorAsync(ct))
        {
            context.Result = new ConflictObjectResult(new { success = false,
                message = "A configuração do administrador de recuperação precisa ser regularizada." });
            return;
        }

        var executado = await next();
        if (executado.Canceled || executado.Exception is not null)
            return; // Não confirmar transação se a action falhou ou foi interrompida.

        // SaveChanges dentro da action ainda não confirma a transação externa.
        // A verificação lê o estado já gravado na transação, não entidades em memória.
        if (!await _seguranca.ExisteAdministradorAsync(ct))
        {
            await tx.RollbackAsync(ct);
            _db.ChangeTracker.Clear();
            if (executado.Controller is Controller mvc) mvc.TempData.Remove("Sucesso");
            executado.Result = new ConflictObjectResult(new { success = false,
                message = "Operação cancelada: deve permanecer pelo menos um administrador ativo." });
            return;
        }
        await tx.CommitAsync(ct);
    }
}
