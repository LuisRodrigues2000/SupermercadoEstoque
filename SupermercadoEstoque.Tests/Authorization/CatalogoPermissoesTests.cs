using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SupermercadoEstoque.Infrastructure.Authorization;
using SupermercadoEstoque.Infrastructure.Data;
using SupermercadoEstoque.Infrastructure.Models;
using SupermercadoEstoque.Web.Controllers;
using SupermercadoEstoque.Web.Filters;

namespace SupermercadoEstoque.Tests.Authorization;

/// <summary>Verifica a consistência estrutural do catálogo sem acessar o banco real.</summary>
public sealed class CatalogoPermissoesTests
{
    /// <summary>Todos os IDs e códigos do seed devem coincidir com o catálogo compartilhado.</summary>
    [Fact]
    public void SeedCoincideComCatalogo()
    {
        using var db = new SupermercadoEstoqueDbContext(new DbContextOptionsBuilder<SupermercadoEstoqueDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Valhalla_Modelo;Integrated Security=True").Options);
        // O modelo de design contém os dados HasData; a conexão não é aberta.
        var modelo = db.GetService<IDesignTimeModel>().Model;
        var seed = modelo.FindEntityType(typeof(Permissao))!.GetSeedData();
        var catalogo = CodigosPermissao.ObterCatalogo();
        Assert.Equal(29, catalogo.Count);
        Assert.Equal(29, seed.Count());
        Assert.Equal(29, catalogo.Values.Distinct(StringComparer.Ordinal).Count());
        foreach (var registro in seed)
            Assert.Equal(catalogo[(int)registro["Id"]!], (string)registro["Codigo"]!);
        var grants = modelo.FindEntityType(typeof(PerfilPermissao))!.GetSeedData().ToArray();
        foreach (var registro in grants)
            Assert.Contains((int)registro["PermissaoId"]!, catalogo.Keys);
        Assert.Equal(catalogo.Keys.OrderBy(i => i), grants.Where(g => (int)g["PerfilId"]! == 1)
            .Select(g => (int)g["PermissaoId"]!).OrderBy(i => i));
        Assert.Equal(18, grants.Count(g => (int)g["PerfilId"]! == 2));
        Assert.Equal(7, grants.Count(g => (int)g["PerfilId"]! == 3));
        Assert.Equal(10, grants.Count(g => (int)g["PerfilId"]! == 4));
    }

    /// <summary>Nenhum filtro dos controllers pode solicitar um código fora do catálogo.</summary>
    [Fact]
    public void ControllersUsamSomenteCodigosOficiais()
    {
        var oficiais = CodigosPermissao.ObterCatalogo().Values.ToHashSet(StringComparer.Ordinal);
        var controllers = typeof(ProdutosController).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(ProdutosController).Namespace && t.Name.EndsWith("Controller"));
        foreach (var tipo in controllers)
        {
            IEnumerable<MemberInfo> membros = new MemberInfo[] { tipo }.Concat(tipo.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            foreach (var membro in membros)
            foreach (var atributo in membro.GetCustomAttributesData())
            {
                if (atributo.AttributeType == typeof(AutorizaPermissaoAttribute))
                {
                    var codigos = (IEnumerable<CustomAttributeTypedArgument>)atributo.ConstructorArguments[0].Value!;
                    Assert.NotEmpty(codigos);
                    foreach (var codigo in codigos)
                        Assert.Contains((string)codigo.Value!, oficiais);
                }
                if (atributo.AttributeType == typeof(AuthorizeAttribute))
                    Assert.DoesNotContain(atributo.NamedArguments, a => a.MemberName == "Roles" || a.MemberName == "Policy");
            }
        }
    }
}
