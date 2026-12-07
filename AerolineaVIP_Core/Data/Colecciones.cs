namespace AerolineaVIP_Core.Data
{
    // UN SOLO LUGAR con los nombres de las colecciones de MongoDB.
    // Si se cambia el script de base de datos (por ejemplo por el oficial), solo se ajusta aqui
    // y en AerolineaMongoContext.
    public static class Colecciones
    {
        public const string Catalogos = "catalogos";
        public const string Aeropuertos = "aeropuertos";
        public const string Rutas = "rutas";
        public const string Aeronaves = "aeronaves";
        public const string Vuelos = "vuelos";
        public const string Pasajeros = "pasajeros";
        public const string Itinerarios = "itinerarios";
        public const string Reservas = "reservas";
        public const string Asignaciones = "asignaciones";
        public const string Compras = "compras";
        public const string DatosEmisor = "datosEmisor";
        public const string Auditoria = "auditoria";

        // Tipo de catalogo que indica que estados de asignacion ocupan asiento
        public const string TipoEstadoAsignacion = "EstadoAsignacion";
    }
}
