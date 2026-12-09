warning: in the working copy of 'SupermercadoEstoque.Web/Authorization/ServicoPermissoes.cs', LF will be replaced by CRLF the next time Git touches it
warning: in the working copy of 'SupermercadoEstoque.Web/Filters/AutorizaPermissaoAttribute.cs', LF will be replaced by CRLF the next time Git touches it
[1mdiff --git a/SupermercadoEstoque.Tests/UnitTest1.cs b/SupermercadoEstoque.Tests/UnitTest1.cs[m
[1mdeleted file mode 100644[m
[1mindex 34c70b4..0000000[m
[1m--- a/SupermercadoEstoque.Tests/UnitTest1.cs[m
[1m+++ /dev/null[m
[36m@@ -1,11 +0,0 @@[m
[31m-namespace SupermercadoEstoque.Tests[m
[31m-{[m
[31m-    public class UnitTest1[m
[31m-    {[m
[31m-        [Fact][m
[31m-        public void Test1()[m
[31m-        {[m
[31m-[m
[31m-        }[m
[31m-    }[m
[31m-}[m
\ No newline at end of file[m
[1mdiff --git a/SupermercadoEstoque.Web/Authorization/ServicoPermissoes.cs b/SupermercadoEstoque.Web/Authorization/ServicoPermissoes.cs[m
[1mindex e39a470..0c09dd9 100644[m
[1m--- a/SupermercadoEstoque.Web/Authorization/ServicoPermissoes.cs[m
[1m+++ b/SupermercadoEstoque.Web/Authorization/ServicoPermissoes.cs[m
[36m@@ -1,4 +1,3 @@[m
[31m-﻿[m
 using System;[m
 using System.Collections.Generic;[m
 using System.Linq;[m
[36m@@ -10,52 +9,60 @@[m [musing SupermercadoEstoque.Infrastructure.Data;[m
 [m
 namespace SupermercadoEstoque.Web.Authorization[m
 {[m
[31m-    public sealed class ServicoPermissoes[m
[32m+[m[32m    /// <summary>[m
[32m+[m[32m    /// Consulta as permissões efetivas do usuário no banco de dados canônico.[m
[32m+[m[32m    /// </summary>[m
[32m+[m[32m    /// <remarks>[m
[32m+[m[32m    /// O identificador do usuário vem da identidade autenticada. O perfil e os[m
[32m+[m[32m    /// vínculos de permissões são obtidos do banco, não do cookie. Este serviço[m
[32m+[m[32m    /// não substitui a revogação de sessões feita pelo <see cref="ValidadorSessao"/>.[m
[32m+[m[32m    /// </remarks>[m
[32m+[m[32m    public sealed class ServicoPermissoes : IServicoPermissoes[m
     {[m
         private readonly SupermercadoEstoqueDbContext _context;[m
 [m
[31m-        public ServicoPermissoes([m
[31m-            SupermercadoEstoqueDbContext context)[m
[32m+[m[32m        /// <summary>[m
[32m+[m[32m        /// Inicializa o serviço com o contexto de dados da aplicação.[m
[32m+[m[32m        /// </summary>[m
[32m+[m[32m        /// <param name="context">Contexto registrado no escopo da requisição.</param>[m
[32m+[m[32m        /// <exception cref="ArgumentNullException">Contexto não informado.</exception>[m
[32m+[m[32m        public ServicoPermissoes(SupermercadoEstoqueDbContext context)[m
         {[m
[31m-            _context = context;[m
[32m+[m[32m            _context = context ?? throw new ArgumentNullException(nameof(context));[m
         }[m
 [m
[32m+[m[32m        /// <inheritdoc />[m
         public async Task<HashSet<string>> ObterPermissoesAsync([m
             ClaimsPrincipal usuario,[m
             CancellationToken cancellationToken = default)[m
         {[m
[31m-            if (usuario.Identity?.IsAuthenticated != true)[m
[31m-            {[m
[31m-                return new HashSet<string>([m
[31m-                    StringComparer.Ordinal);[m
[31m-            }[m
[32m+[m[32m            if (usuario?.Identity?.IsAuthenticated != true)[m
[32m+[m[32m                return new HashSet<string>(StringComparer.Ordinal);[m
 [m
[31m-            var usuarioIdClaim = usuario.FindFirstValue([m
[31m-                ClaimTypes.NameIdentifier);[m
[32m+[m[32m            var usuarioIdClaim = usuario.FindFirstValue(ClaimTypes.NameIdentifier);[m
 [m
[31m-            if (!int.TryParse(usuarioIdClaim, out int usuarioId))[m
[31m-            {[m
[31m-                return new HashSet<string>([m
[31m-                    StringComparer.Ordinal);[m
[31m-            }[m
[32m+[m[32m            // Uma identidade sem identificador válido não pode receber permissões.[m
[32m+[m[32m            if (!int.TryParse(usuarioIdClaim, out int usuarioId) || usuarioId <= 0)[m
[32m+[m[32m                return new HashSet<string>(StringComparer.Ordinal);[m
 [m
[32m+[m[32m            // O perfil efetivo é determinado pelo vínculo atual do usuário.[m
[32m+[m[32m            // Não há exceção para Administrador nem uso do PerfilId do cookie.[m
             var codigos = await ([m
                 from u in _context.Usuarios.AsNoTracking()[m
                 join pp in _context.PerfilPermissoes.AsNoTracking()[m
                     on u.PerfilId equals pp.PerfilId[m
[31m-                where u.Id == usuarioId[m
[31m-                    && u.Ativo[m
[31m-                    && u.Perfil.Ativo[m
[32m+[m[32m                where u.Id == usuarioId && u.Ativo && u.Perfil.Ativo[m
                 select pp.Permissao.Codigo[m
             )[m
             .Distinct()[m
             .ToListAsync(cancellationToken);[m
 [m
[31m-            return new HashSet<string>([m
[31m-                codigos,[m
[31m-                StringComparer.Ordinal);[m
[32m+[m[32m            // Mantém a comparação exata já utilizada no layout e no filtro.[m
[32m+[m[32m            // Não armazena grants em cache entre requisições nem converte códigos legados.[m
[32m+[m[32m            return new HashSet<string>(codigos, StringComparer.Ordinal);[m
         }[m
 [m
[32m+[m[32m        /// <inheritdoc />[m
         public async Task<bool> TemPermissaoAsync([m
             ClaimsPrincipal usuario,[m
             string codigo,[m
[36m@@ -64,24 +71,27 @@[m [mnamespace SupermercadoEstoque.Web.Authorization[m
             if (string.IsNullOrWhiteSpace(codigo))[m
                 return false;[m
 [m
[31m-            var permissoes = await ObterPermissoesAsync([m
[31m-                usuario,[m
[31m-                cancellationToken);[m
[31m-[m
[32m+[m[32m            var permissoes = await ObterPermissoesAsync(usuario, cancellationToken);[m
             return permissoes.Contains(codigo);[m
         }[m
 [m
[32m+[m[32m        /// <inheritdoc />[m
         public async Task<bool> TemAlgumaPermissaoAsync([m
             ClaimsPrincipal usuario,[m
             IEnumerable<string> codigos,[m
             CancellationToken cancellationToken = default)[m
         {[m
[31m-            var permissoes = await ObterPermissoesAsync([m
[31m-                usuario,[m
[31m-                cancellationToken);[m
[32m+[m[32m            if (codigos is null)[m
[32m+[m[32m                return false;[m
[32m+[m
[32m+[m[32m            var solicitadas = codigos.Where(c => !string.IsNullOrWhiteSpace(c)).ToArray();[m
[32m+[m
[32m+[m[32m            // Uma operação sem códigos válidos não deve ser autorizada por engano.[m
[32m+[m[32m            if (solicitadas.Length == 0)[m
[32m+[m[32m                return false;[m
 [m
[31m-            return codigos.Any([m
[31m-                codigo => permissoes.Contains(codigo));[m
[32m+[m[32m            var permissoes = await ObterPermissoesAsync(usuario, cancellationToken);[m
[32m+[m[32m            return solicitadas.Any(permissoes.Contains);[m
         }[m
     }[m
 }[m
[1mdiff --git a/SupermercadoEstoque.Web/Filters/AutorizaPermissaoAttribute.cs b/SupermercadoEstoque.Web/Filters/AutorizaPermissaoAttribute.cs[m
[1mindex 0932092..8012472 100644[m
[1m--- a/SupermercadoEstoque.Web/Filters/AutorizaPermissaoAttribute.cs[m
[1m+++ b/SupermercadoEstoque.Web/Filters/AutorizaPermissaoAttribute.cs[m
[36m@@ -1,77 +1,71 @@[m
[31m-﻿[m
[32m+[m[32musing System;[m
[32m+[m[32musing System.Linq;[m
[32m+[m[32musing System.Threading.Tasks;[m
 using Microsoft.AspNetCore.Mvc;[m
 using Microsoft.AspNetCore.Mvc.Filters;[m
[31m-using Microsoft.EntityFrameworkCore;[m
[31m-using SupermercadoEstoque.Infrastructure.Data;[m
[32m+[m[32musing Microsoft.Extensions.DependencyInjection;[m
[32m+[m[32musing SupermercadoEstoque.Web.Authorization;[m
 [m
 name