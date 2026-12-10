using System;
using System.Collections.Generic;
using SupermercadoEstoque.Infrastructure.Authorization;

namespace SupermercadoEstoque.Web.Authorization;

/// <summary>Texto de ajuda de uma permissão, destinado à equipe do estabelecimento.</summary>
/// <param name="Descricao">Finalidade da permissão na linguagem do operador.</param>
/// <param name="Estado">Situação de implementação ou dependência conhecida.</param>
/// <param name="Condicoes">Condições de uso explicadas sem linguagem de desenvolvimento.</param>
public sealed record DescricaoPermissao(string Descricao, string Estado, string Condicoes);

/// <summary>Metadados de apresentação das permissões oficiais do Valhalla Estoque.</summary>
/// <remarks>
/// Não concede direitos nem altera o seed. As descrições refletem os arquivos entregues
/// na versão atual e devem ser revisadas sempre que a autorização for alterada.
/// </remarks>
public static class ApresentacaoPermissoes
{
    private static readonly IReadOnlyDictionary<string, DescricaoPermissao> Itens =
        new Dictionary<string, DescricaoPermissao>(StringComparer.Ordinal)
        {
            [CodigosPermissao.Dashboard.Visualizar] = new("Veja o resumo de produtos, quantidades e alertas de estoque no painel inicial.", "Disponível", "Não inclui automaticamente o acesso aos relatórios."),
            [CodigosPermissao.Dashboard.IndicadoresFinanceiros] = new("Consulte os indicadores de valor e custo no painel de relatórios.", "Parcial", "Também é necessário ter acesso aos relatórios de estoque, movimentações e finanças, além dos preços de custo."),
            [CodigosPermissao.Produtos.Visualizar] = new("Encontre produtos pelo nome ou código e consulte suas informações na lista.", "Parcial", "Para abrir a ficha completa, nesta versão é necessário também poder ver preços de custo."),
            [CodigosPermissao.Produtos.Criar] = new("Cadastre novos produtos com seus dados, unidade de medida e preços.", "Dependência provisória", "Nesta versão, é necessário também poder ver preços de custo."),
            [CodigosPermissao.Produtos.Editar] = new("Atualize os dados cadastrais e preços dos produtos existentes.", "Dependência provisória", "Nesta versão, é necessário também poder ver preços de custo."),
            [CodigosPermissao.Produtos.Excluir] = new("Remova produtos quando as regras de histórico permitirem.", "Dependência provisória", "Nesta versão, é necessário também poder ver preços de custo."),
            [CodigosPermissao.Produtos.VerPrecoCusto] = new("Veja quanto a empresa paga pelos produtos nas telas autorizadas.", "Parcial", "Conceda apenas a quem precisa conhecer os custos da empresa. As telas continuam exigindo suas próprias permissões."),
            [CodigosPermissao.Estoque.Visualizar] = new("Consulte as quantidades disponíveis no estoque.", "A verificar", "Ainda não libera uma tela própria. As consultas atuais dependem dos acessos a produtos, movimentações ou relatórios."),
            [CodigosPermissao.Estoque.Entrada] = new("Registre mercadorias que chegam ao estabelecimento.", "Dependência provisória", "Nesta versão, também são necessários os acessos a movimentações, registro de saídas, ajustes e preços de custo."),
            [CodigosPermissao.Estoque.Saida] = new("Registre mercadorias retiradas do estoque por venda informada ou consumo.", "Dependência provisória", "Nesta versão, também são necessários os acessos a movimentações, registro de entradas, ajustes e preços de custo."),
            [CodigosPermissao.Estoque.Ajustar] = new("Corrija quantidades quando o estoque físico divergir do registrado.", "Dependência provisória", "Nesta versão, também são necessários os acessos a movimentações, entradas, saídas e preços de custo."),
            [CodigosPermissao.Movimentacoes.Visualizar] = new("Consulte o histórico de entradas, saídas e ajustes realizados.", "Parcial", "Não autoriza novos lançamentos nem correções de lançamentos anteriores."),
            [CodigosPermissao.Movimentacoes.Estornar] = new("Desfaça um lançamento incorreto sem apagar o histórico original.", "Planejada", "O estorno ainda não está disponível."),
            [CodigosPermissao.Relatorios.Estoque] = new("Acompanhe produtos em falta, abaixo do mínimo e outros relatórios de estoque.", "Parcial", "Os relatórios com valores exigem também acesso a finanças e preços de custo."),
            [CodigosPermissao.Relatorios.Movimentacoes] = new("Consulte relatórios sobre entradas, saídas e histórico dos produtos.", "Dependência provisória", "Nesta versão, também é necessário ter acesso a relatórios financeiros e preços de custo."),
            [CodigosPermissao.Relatorios.Financeiro] = new("Consulte relatórios que apresentam valores e custos do estoque.", "Parcial", "Também é necessário poder ver preços de custo e acessar o relatório correspondente."),
            [CodigosPermissao.Relatorios.Exportar] = new("Salve ou compartilhe relatórios autorizados em arquivos.", "Planejada", "A exportação ainda não está disponível."),
            [CodigosPermissao.Usuarios.Visualizar] = new("Veja os funcionários cadastrados, seus perfis e a situação das contas.", "Disponível", "Não permite criar, editar ou desativar contas."),
            [CodigosPermissao.Usuarios.Criar] = new("Crie contas de acesso para novos funcionários.", "Disponível", "Requer também listar usuários e alterar permissões. Só permite atribuir perfis autorizados."),
            [CodigosPermissao.Usuarios.Editar] = new("Atualize o nome e o e-mail dos funcionários que você pode administrar.", "Disponível", "Requer listar usuários. Mudar o perfil ou redefinir a senha exige também alterar permissões; mudar o status exige desativar usuário."),
            [CodigosPermissao.Usuarios.Desativar] = new("Suspenda ou restabeleça o acesso de funcionários que você pode administrar.", "Disponível", "Requer listar usuários. Não apaga a conta nem seu histórico."),
            [CodigosPermissao.Usuarios.AlterarPermissoes] = new("Defina o perfil de acesso de funcionários e participe da administração das permissões.", "Disponível", "Funciona junto com os acessos de criação ou edição de usuários e perfis. Não permite aumentar os próprios privilégios."),
            [CodigosPermissao.Usuarios.Arquivar] = new("Retire funcionários da lista principal e suspenda seu acesso, preservando o histórico.", "Disponível", "Requer listar usuários. Não permite arquivar a própria conta nem contas de administrador."),
            [CodigosPermissao.Usuarios.Desarquivar] = new("Recupere o cadastro de um funcionário arquivado.", "Disponível", "Requer listar usuários. A conta permanece inativa até uma reativação autorizada."),
            [CodigosPermissao.Usuarios.Excluir] = new("Remova definitivamente contas criadas por engano e nunca utilizadas.", "Disponível", "Requer listar usuários. Contas com histórico ou acesso anterior devem ser arquivadas."),
            [CodigosPermissao.Perfis.Visualizar] = new("Consulte os perfis de acesso existentes na empresa.", "Disponível", "Não permite criar, editar ou excluir perfis."),
            [CodigosPermissao.Perfis.Criar] = new("Crie perfis de acesso para diferentes funções da equipe.", "Disponível", "Requer listar perfis e alterar permissões. Só permite conceder acessos autorizados."),
            [CodigosPermissao.Perfis.Editar] = new("Altere os acessos dos perfis que você pode administrar.", "Disponível", "Requer listar perfis e alterar permissões. O perfil de recuperação e os limites de delegação são protegidos."),
            [CodigosPermissao.Perfis.Excluir] = new("Exclua perfis personalizados que não possuem funcionários vinculados.", "Disponível", "Requer listar perfis e alterar permissões. Perfis originais e perfis vinculados não podem ser excluídos."),
            [CodigosPermissao.Configuracoes.Acessar] = new("Acesse as preferências e configurações do estabelecimento.", "Planejada", "A área de configurações ainda não está disponível."),
            [CodigosPermissao.Configuracoes.Backup] = new("Crie cópias de segurança e restaure dados quando necessário.", "Planejada", "As rotinas de backup e restauração ainda não estão disponíveis."),
            [CodigosPermissao.Configuracoes.Logs] = new("Consulte o registro de alterações administrativas e operações relevantes.", "Planejada", "A consulta de auditoria ainda não está disponível."),
        };

    /// <summary>Consulta a descrição de um código oficial, sem decidir autorização.</summary>
    /// <param name="codigo">Código persistido e recebido do modelo da tela.</param>
    /// <returns>Metadados ou indicação de que a apresentação precisa ser revisada.</returns>
    public static DescricaoPermissao Obter(string codigo) =>
        Itens.TryGetValue(codigo, out var item) ? item :
        new("Descrição ainda não cadastrada.", "A verificar", "O acesso correspondente ainda não foi confirmado.");

    /// <summary>Retorna os códigos com descrição cadastrada para verificação de cobertura.</summary>
    /// <returns>Nova coleção dos códigos descritos.</returns>
    public static IEnumerable<string> ObterCodigosDescritos() => new List<string>(Itens.Keys);
}
