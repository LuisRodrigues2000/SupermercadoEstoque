using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SupermercadoEstoque.Infrastructure.Migrations
{
    /// <summary>
    /// Migration para popular o banco com dados iniciais de produtos e movimentações
    /// </summary>
    public partial class SeedDadosIniciais : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ================================
            // INSERIR PRODUTOS
            // ================================
            migrationBuilder.InsertData(
                table: "Produtos",
                columns: new[] { "Id", "Codigo", "Nome", "Descricao", "Categoria", "PrecoVenda", "PrecoCusto", "QuantidadeEstoque", "EstoqueMinimo", "UnidadeMedida", "Ativo", "DataCadastro", "DataUltimaAtualizacao" },
                values: new object[,]
                {
                    { 1, "7896036095393", "Arroz Tio João Tipo 1 - 5kg", "Arroz branco tipo 1, grãos longos e selecionados", "Alimentício", 28.90m, 22.50m, 45, 20, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 15, 14, 30, 0) },
                    { 2, "7896036092324", "Feijão Carioca Camil - 1kg", "Feijão carioca tipo 1, grãos selecionados", "Alimentício", 8.99m, 6.80m, 65, 15, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 1, 8, 0, 0) },
                    { 3, "7891000100196", "Macarrão Espaguete Barilla - 500g", "Massa de sêmola de trigo durum premium", "Alimentício", 12.99m, 9.50m, 80, 25, "UN", true, new DateTime(2024, 1, 2, 9, 0, 0), new DateTime(2024, 1, 2, 9, 0, 0) },
                    { 4, "7896036092188", "Açúcar Cristal União - 1kg", "Açúcar cristal refinado especial", "Alimentício", 5.49m, 3.80m, 121, 30, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2026, 1, 28, 18, 51, 44) },
                    { 5, "7896273206050", "Óleo de Soja Liza - 900ml", "Óleo de soja refinado para cozinhar", "Alimentício", 7.49m, 5.10m, 3, 20, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 24, 11, 45, 0) },
                    { 6, "7891164000516", "Leite UHT Integral Parmalat - 1L", "Leite UHT integral, rica fonte de cálcio", "Laticínios", 4.89m, 3.75m, 180, 60, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 20, 16, 45, 0) },
                    { 7, "7891025000106", "Iogurte Natural Danone - 170g", "Iogurte natural integral cremoso", "Laticínios", 3.99m, 2.80m, 45, 20, "UN", true, new DateTime(2024, 1, 3, 7, 30, 0), new DateTime(2024, 1, 19, 11, 20, 0) },
                    { 8, "7891025118657", "Queijo Mussarela Tirolez - 400g", "Queijo mussarela fatiado tradicional", "Laticínios", 18.99m, 14.50m, 25, 10, "UN", true, new DateTime(2024, 1, 2, 15, 0, 0), new DateTime(2024, 1, 2, 15, 0, 0) },
                    { 9, "7894900011517", "Refrigerante Coca-Cola - 2L", "Refrigerante de cola original", "Bebidas", 8.99m, 5.60m, 90, 30, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 22, 13, 10, 0) },
                    { 10, "7894900700039", "Suco Natural One Laranja - 1L", "Suco de laranja 100% natural sem conservantes", "Bebidas", 7.99m, 5.20m, 35, 15, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 4, 10, 30, 0) },
                    { 11, "7896098900130", "Detergente Ypê Neutro - 500ml", "Detergente líquido neutro para louças", "Limpeza", 2.99m, 1.85m, 8, 30, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 2, 9, 15, 0) },
                    { 12, "7891150020016", "Sabão em Pó OMO - 1kg", "Sabão em pó com poder concentrado", "Limpeza", 15.99m, 11.80m, 42, 15, "UN", true, new DateTime(2024, 1, 2, 14, 0, 0), new DateTime(2024, 1, 17, 8, 30, 0) },
                    { 13, "7891150071759", "Amaciante Comfort - 2L", "Amaciante concentrado perfume intense", "Limpeza", 12.99m, 9.40m, 10, 12, "UN", true, new DateTime(2024, 1, 3, 11, 15, 0), new DateTime(2026, 1, 29, 0, 51, 8) },
                    { 14, "7500435801199", "Shampoo Pantene - 400ml", "Shampoo hidratação profunda pró-vitaminas", "Higiene", 15.99m, 12.40m, 35, 8, "UN", true, new DateTime(2024, 1, 1, 8, 0, 0), new DateTime(2024, 1, 1, 8, 0, 0) },
                    { 15, "7891024130100", "Pasta Dental Colgate Total 12 - 90g", "Creme dental com proteção 12 horas", "Higiene", 8.99m, 6.20m, 55, 20, "UN", true, new DateTime(2024, 1, 2, 9, 45, 0), new DateTime(2024, 1, 21, 14, 20, 0) },
                    { 16, "7891010244057", "Desodorante Rexona - 150ml", "Desodorante antitranspirante aerosol", "Higiene", 11.99m, 8.60m, 22, 15, "UN", true, new DateTime(2024, 1, 3, 16, 30, 0), new DateTime(2026, 1, 28, 21, 48, 26) },
                    { 17, "7891095004925", "Papel Higiênico Scott - 8 rolos", "Papel higiênico folha dupla macio", "Higiene", 14.36m, 10.60m, 0, 10, "UN", true, new DateTime(2024, 1, 2, 10, 0, 0), new DateTime(2026, 1, 28, 20, 7, 46) },
                    { 18, "7891000247501", "Pão de Açúcar Integral - 500g", "Pão de forma integral com fibras", "Padaria", 6.99m, 4.50m, 18, 8, "UN", true, new DateTime(2024, 1, 5, 6, 30, 0), new DateTime(2024, 1, 23, 7, 15, 0) },
                    { 19, "7891515123456", "Presunto Sadia - 200g", "Presunto cozido fatiado tradicional", "Frios", 9.99m, 7.30m, 12, 6, "UN", true, new DateTime(2024, 1, 4, 8, 0, 0), new DateTime(2024, 1, 18, 15, 30, 0) },
                    { 20, "07890000010", "Caixa de fósforo Fiat Lux - 32un", "Caixa de fósforo da Fiat Lux", "Utilidades", 2.00m, 1.25m, 37, 50, "UN", true, new DateTime(2026, 1, 25, 21, 30, 24), new DateTime(2026, 1, 28, 21, 0, 42) }
                });

            // ================================
            // INSERIR MOVIMENTAÇÕES DE ESTOQUE
            // ================================
            migrationBuilder.InsertData(
                table: "MovimentacoesEstoque",
                columns: new[] { "Id", "ProdutoId", "TipoMovimentacao", "Quantidade", "PrecoUnitario", "EstoqueAnterior", "EstoqueAtual", "Motivo", "Observacoes", "UsuarioResponsavel", "DataMovimentacao", "NumeroDocumento" },
                values: new object[,]
                {
                    // Entradas iniciais (TipoMovimentacao = 0)
                    { 1, 1, 0, 50.000m, 22.50m, 0, 50, "Compra inicial - fornecedor", "Estoque de inauguração", "Sistema", new DateTime(2024, 1, 1, 8, 30, 0), "NF-001" },
                    { 2, 2, 0, 80.000m, 6.80m, 0, 80, "Compra inicial - fornecedor", "Estoque de inauguração", "Sistema", new DateTime(2024, 1, 1, 8, 30, 0), "NF-001" },
                    { 3, 6, 0, 200.000m, 3.75m, 0, 200, "Compra inicial - fornecedor", "Estoque de inauguração", "Sistema", new DateTime(2024, 1, 1, 8, 30, 0), "NF-003" },
                    { 4, 9, 0, 120.000m, 5.60m, 0, 120, "Compra inicial - fornecedor", "Estoque de inauguração", "Sistema", new DateTime(2024, 1, 1, 8, 30, 0), "NF-004" },
                    
                    // Saídas (TipoMovimentacao = 1)
                    { 5, 1, 1, 5.000m, 28.90m, 50, 45, "Venda balcão", "Cliente pagou em dinheiro", "Maria Silva", new DateTime(2024, 1, 15, 14, 30, 0), "PDV-001" },
                    { 6, 6, 1, 20.000m, 4.89m, 200, 180, "Venda atacado", "Cliente comercial", "João Santos", new DateTime(2024, 1, 20, 16, 45, 0), "PDV-002" },
                    { 7, 11, 1, 142.000m, 2.99m, 150, 8, "Venda promoção", "Liquidação de estoque", "João Santos", new DateTime(2024, 1, 20, 9, 15, 0), "PDV-003" },
                    { 8, 5, 1, 47.000m, 7.49m, 50, 3, "Venda normal", "Operação padrão", "Ana Costa", new DateTime(2024, 1, 24, 11, 45, 0), "PDV-004" },
                    
                    // Correções (TipoMovimentacao = 2)
                    { 9, 12, 2, 18.000m, 11.80m, 60, 42, "Correção de inventário", "Discrepância encontrada no estoque físico", "Supervisor", new DateTime(2024, 1, 17, 8, 30, 0), "INV-001" },
                    { 14, 4, 2, 11.000m, 3.80m, 120, 131, "Correção de erro", "", "Sistema", new DateTime(2026, 1, 28, 18, 51, 9), "" },
                    { 18, 16, 2, 2.000m, 860.00m, 22, 20, "Correção de erro", "", "Sistema", new DateTime(2026, 1, 28, 21, 48, 7), "" },
                    { 19, 16, 2, 2.000m, 860.00m, 20, 22, "Correção de erro", "", "Sistema", new DateTime(2026, 1, 28, 21, 48, 26), "" },
                    { 20, 13, 2, 8.000m, 940.00m, 28, 20, "Ajuste de contagem", "", "Sistema", new DateTime(2026, 1, 28, 21, 53, 56), "" },
                    { 21, 13, 2, 10.000m, 940.00m, 20, 30, "Correção de erro", "", "Sistema", new DateTime(2026, 1, 28, 21, 56, 29), "" },
                    { 22, 13, 2, 12.000m, 940.00m, 30, 18, "Correção de erro", "", "Sistema", new DateTime(2026, 1, 28, 22, 38, 4), "" },
                    { 25, 13, 2, 6.000m, 940.00m, 16, 10, "Ajuste de contagem", "", "Sistema", new DateTime(2026, 1, 29, 0, 51, 8), "" },
                    
                    // Perdas (TipoMovimentacao = 3)
                    { 10, 7, 3, 15.000m, 2.80m, 60, 45, "Produto vencido", "Lote com data de validade expirada", "Ana Costa", new DateTime(2024, 1, 19, 11, 20, 0), "PER-001" },
                    { 11, 17, 3, 19.000m, 16.99m, 20, 1, "Produto vencido", "Papel higiênico danificado", "Carlos Lima", new DateTime(2024, 1, 23, 16, 20, 0), "PER-002" },
                    { 12, 20, 3, 3.000m, 1.00m, 55, 52, "Produto danificado", "", "Sistema", new DateTime(2026, 1, 28, 18, 48, 34), "" },
                    { 13, 20, 3, 5.000m, 1.25m, 52, 47, "Produto danificado", "", "Sistema", new DateTime(2026, 1, 28, 18, 48, 57), "" },
                    
                    // Mais saídas
                    { 15, 4, 1, 10.000m, 5.49m, 131, 121, "Venda balcão", "", "Sistema", new DateTime(2026, 1, 28, 18, 51, 44), "" },
                    { 16, 17, 1, 1.000m, 14.36m, 1, 0, "Venda balcão", "", "Sistema", new DateTime(2026, 1, 28, 20, 7, 46), "" },
                    { 17, 20, 1, 10.000m, 2.00m, 47, 37, "Venda promoção", "", "Sistema", new DateTime(2026, 1, 28, 20, 45, 26), "" },
                    
                    // Mais entradas
                    { 23, 13, 0, 3.000m, 940.00m, 18, 21, "Devolução de cliente", "", "Sistema", new DateTime(2026, 1, 28, 22, 38, 24), "" },
                    { 24, 13, 1, 5.000m, 1299.00m, 21, 16, "Venda promoção", "", "Sistema", new DateTime(2026, 1, 28, 22, 38, 49), "" }
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ================================
            // REMOVER MOVIMENTAÇÕES
            // ================================
            migrationBuilder.DeleteData(
                table: "MovimentacoesEstoque",
                keyColumn: "Id",
                keyValues: new object[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 });

            // ================================
            // REMOVER PRODUTOS
            // ================================
            migrationBuilder.DeleteData(
                table: "Produtos",
                keyColumn: "Id",
                keyValues: new object[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 });
        }
    }
}
