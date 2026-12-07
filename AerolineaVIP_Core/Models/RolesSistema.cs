namespace AerolineaVIP_Core.Models
{
    // Nombres de los roles del sistema (un solo lugar para no escribirlos a mano)
    public static class RolesSistema
    {
        public const string Superusuario = "Superusuario";
        public const string Administrador = "Administrador";
        public const string Counter = "Counter";
        public const string Pasajero = "Pasajero";

        // Para [Authorize(Roles = RolesSistema.SuperYAdmin)]
        public const string SuperYAdmin = Superusuario + "," + Administrador;
        public const string PersonalInterno = Superusuario + "," + Administrador + "," + Counter;

        public static readonly string[] Todos = { Superusuario, Administrador, Counter, Pasajero };

        // Rol que un visitante puede elegir al registrarse (el unico permitido)
        public const string RolRegistroPublico = Pasajero;

        public static bool EsRolBase(string? nombre)
        {
            return nombre != null && Todos.Contains(nombre, StringComparer.OrdinalIgnoreCase);
        }
    }
}
