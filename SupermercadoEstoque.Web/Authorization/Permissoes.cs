namespace SupermercadoEstoque.Web.Authorization
{
    /// <summary>
    /// Nomes reservados de perfis de sistema; não são concessões de autorização.
    /// </summary>
    public static class Permissoes
    {
        // Nomes reservados; usados apenas na proteção administrativa.
        public const string Administrador = "Administrador";
        public const string Gerente = "Gerente";
        public const string Operador = "Operador";
        public const string Consulta = "Consulta";

    }
}
