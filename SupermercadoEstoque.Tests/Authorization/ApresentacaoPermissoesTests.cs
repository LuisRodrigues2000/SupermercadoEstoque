using System;
using System.Linq;
using SupermercadoEstoque.Infrastructure.Authorization;
using SupermercadoEstoque.Web.Authorization;
using Xunit;

namespace SupermercadoEstoque.Tests.Authorization;

/// <summary>Garante cobertura das descrições, sem modificar regras de segurança.</summary>
public sealed class ApresentacaoPermissoesTests
{
    /// <summary>Todo código oficial deve possuir exatamente uma descrição cadastrada.</summary>
    [Fact]
    public void DescricoesCobremCatalogoOficial()
    {
        var oficiais = CodigosPermissao.ObterCatalogo().Values.OrderBy(c => c, StringComparer.Ordinal);
        var descritos = ApresentacaoPermissoes.ObterCodigosDescritos().OrderBy(c => c, StringComparer.Ordinal);
        Assert.Equal(oficiais.ToArray(), descritos.ToArray());
        foreach (var codigo in oficiais)
        {
            var info = ApresentacaoPermissoes.Obter(codigo);
            Assert.False(string.IsNullOrWhiteSpace(info.Descricao));
            Assert.False(string.IsNullOrWhiteSpace(info.Estado));
            Assert.False(string.IsNullOrWhiteSpace(info.Condicoes));
        }
    }

    /// <summary>Um código desconhecido não deve ser apresentado como funcional.</summary>
    [Fact]
    public void CodigoDesconhecidoExigeRevisao()
    {
        Assert.Equal("A verificar", ApresentacaoPermissoes.Obter("NaoExiste.Teste").Estado);
    }
    /// <summary>Os textos exibidos ao cliente não devem revelar identificadores internos do roadmap.</summary>
    [Fact]
    public void TextosNaoExpoemIdentificadoresDeDesenvolvimento()
    {
        foreach (var codigo in ApresentacaoPermissoes.ObterCodigosDescritos())
        {
            var info = ApresentacaoPermissoes.Obter(codigo);
            var texto = info.Descricao + " " + info.Condicoes;
            Assert.DoesNotMatch(@"\b(?:NUC|ESS|BAR|EST|PRO|BUG|REQ|AUTH|SEC|UX)-[0-9]+", texto);
        }
    }
}
