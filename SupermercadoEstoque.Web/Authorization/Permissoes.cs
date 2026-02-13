namespace SupermercadoEstoque.Web.Authorization
{
    /// <summary>
    /// Constantes de permissões do sistema
    /// </summary>
    public static class Permissoes
    {
        // Perfis
        public const string Administrador = "Administrador";
        public const string Gerente = "Gerente";
        public const string Operador = "Operador";
        public const string Consulta = "Consulta";

        // Grupos de acesso
        public const string TodosPerfis = $"{Administrador},{Gerente},{Operador},{Consulta}";
        public const string GerencialOuSuperior = $"{Administrador},{Gerente}";
        public const string OperacionalOuSuperior = $"{Administrador},{Gerente},{Operador}";
        public const string ApenasAdministrador = Administrador;
    }
}
