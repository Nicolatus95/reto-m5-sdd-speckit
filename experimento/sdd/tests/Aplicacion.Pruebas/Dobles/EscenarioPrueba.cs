using Aplicacion.Auditoria;
using Aplicacion.Comun;
using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;
using Microsoft.Extensions.Time.Testing;

namespace Aplicacion.Pruebas.Dobles;

public class EscenarioPrueba
{
    public const string ContrasenaValida = "Zx9!kQm2#Lp7";

    public EscenarioPrueba()
    {
        Reloj = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        Usuarios = new RepositorioUsuariosEnMemoria(Almacen);
        Roles = new RepositorioRolesEnMemoria(Almacen);
        Sesiones = new RepositorioSesionesEnMemoria(Almacen);
        Eventos = new RepositorioEventosEnMemoria(Almacen);
        Unidad = new UnidadDeTrabajoEnMemoria(Almacen);
        Registro = new RegistrarEventoSeguridad(Eventos, Reloj);
        Protector = new ProtectorAdministracion(Usuarios, Unidad);
        PoliticaSesion = Opciones.CrearPoliticaSesion();
        PoliticaBloqueo = Opciones.CrearPoliticaBloqueo();
        PoliticaContrasena = Opciones.CrearPoliticaContrasena();
        PoliticaVigenciaContrasena = Opciones.CrearPoliticaVigenciaContrasena();
        PoliticaHistorialContrasena = Opciones.CrearPoliticaHistorialContrasena();
    }

    public AlmacenEnMemoria Almacen { get; } = new();

    public FakeTimeProvider Reloj { get; }

    public OpcionesSeguridad Opciones { get; } = new();

    public RepositorioUsuariosEnMemoria Usuarios { get; }

    public RepositorioRolesEnMemoria Roles { get; }

    public RepositorioSesionesEnMemoria Sesiones { get; }

    public RepositorioEventosEnMemoria Eventos { get; }

    public UnidadDeTrabajoEnMemoria Unidad { get; }

    public HasheadorFalso Hasheador { get; } = new();

    public GeneradorTokensFalso Tokens { get; } = new();

    public RegistrarEventoSeguridad Registro { get; }

    public ProtectorAdministracion Protector { get; }

    public PoliticaSesion PoliticaSesion { get; }

    public PoliticaBloqueo PoliticaBloqueo { get; }

    public PoliticaContrasena PoliticaContrasena { get; }

    public PoliticaVigenciaContrasena PoliticaVigenciaContrasena { get; }

    public PoliticaHistorialContrasena PoliticaHistorialContrasena { get; }

    public DateTime Ahora => Reloj.GetUtcNow().UtcDateTime;

    public Rol CrearRol(string nombre, params string[] opciones)
    {
        var rol = Rol.Crear(nombre, opciones);
        Almacen.Roles.Add(rol);
        return rol;
    }

    public Rol CrearRolAdministrador(string nombre = "Administrador") =>
        CrearRol(nombre, OpcionesMenu.SeguridadUsuarios, OpcionesMenu.SeguridadRoles);

    public Usuario CrearUsuario(
        string nombre,
        string contrasena = ContrasenaValida,
        bool activo = true,
        bool debeCambiarContrasena = false,
        DateTime? contrasenaCambiadaUtc = null,
        params Rol[] roles)
    {
        var usuario = Usuario.Crear(
            nombre, nombre, Hasheador.Hashear(contrasena), debeCambiarContrasena, contrasenaCambiadaUtc ?? Ahora);
        usuario.AsignarRoles(roles);
        if (!activo)
        {
            usuario.Desactivar();
        }

        Almacen.Usuarios.Add(usuario);
        return usuario;
    }

    public Usuario CrearAdministrador(string nombre = "admin", Rol? rol = null) =>
        CrearUsuario(nombre, roles: [rol ?? CrearRolAdministrador($"Administrador {nombre}")]);

    public (Sesion Sesion, string Token) AbrirSesion(Usuario usuario)
    {
        var (token, hash) = Tokens.Generar();
        var sesion = Sesion.Abrir(usuario.Id, hash, Ahora, PoliticaSesion.CalcularExpiracion(Ahora));
        Almacen.Sesiones.Add(sesion);
        return (sesion, token);
    }
}
