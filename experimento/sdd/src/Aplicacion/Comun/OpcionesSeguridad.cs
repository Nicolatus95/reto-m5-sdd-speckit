using Dominio.Reglas;

namespace Aplicacion.Comun;

public class OpcionesSeguridad
{
    public const string Seccion = "Seguridad";

    public OpcionesContrasena PoliticaContrasena { get; set; } = new();

    public OpcionesBloqueo Bloqueo { get; set; } = new();

    public OpcionesSesion Sesion { get; set; } = new();

    public OpcionesHash Hash { get; set; } = new();

    public OpcionesVigenciaContrasena VigenciaContrasena { get; set; } = new();

    public OpcionesHistorialContrasena HistorialContrasena { get; set; } = new();

    public OpcionesAdministradorInicial AdministradorInicial { get; set; } = new();

    public bool AplicarMigraciones { get; set; }

    public PoliticaContrasena CrearPoliticaContrasena() => new(PoliticaContrasena.LongitudMinima);

    public PoliticaBloqueo CrearPoliticaBloqueo() => new(Bloqueo.IntentosMaximos, TimeSpan.FromMinutes(Bloqueo.DuracionMinutos));

    public PoliticaVigenciaContrasena CrearPoliticaVigenciaContrasena() => new(TimeSpan.FromDays(VigenciaContrasena.Dias));

    public PoliticaHistorialContrasena CrearPoliticaHistorialContrasena() => new(HistorialContrasena.Cantidad);

    public PoliticaSesion CrearPoliticaSesion() =>
        new(TimeSpan.FromMinutes(Sesion.InactividadMinutos), TimeSpan.FromHours(Sesion.DuracionMaximaHoras));
}

public class OpcionesContrasena
{
    public int LongitudMinima { get; set; } = 12;
}

public class OpcionesBloqueo
{
    public int IntentosMaximos { get; set; } = 5;

    public int DuracionMinutos { get; set; } = 15;
}

public class OpcionesSesion
{
    public int InactividadMinutos { get; set; } = 30;

    public int DuracionMaximaHoras { get; set; } = 8;
}

public class OpcionesVigenciaContrasena
{
    public int Dias { get; set; } = 90;
}

public class OpcionesHistorialContrasena
{
    public int Cantidad { get; set; } = 5;
}

public class OpcionesHash
{
    public int Iteraciones { get; set; } = 600_000;
}

public class OpcionesAdministradorInicial
{
    public string NombreUsuario { get; set; } = "admin";

    public string NombreCompleto { get; set; } = "Administrador";

    public string? Contrasena { get; set; }
}
