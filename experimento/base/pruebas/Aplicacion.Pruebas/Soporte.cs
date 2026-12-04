using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Aplicacion.Comun;
using Seguridad.Dominio.Entidades;

namespace Seguridad.Aplicacion.Pruebas;

public sealed class RelojFijo(DateTimeOffset inicio) : TimeProvider
{
    private DateTimeOffset _ahora = inicio;

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
}

public sealed class HasheadorFalso : IHasheadorContrasena
{
    public int VerificacionesFicticias { get; private set; }
    public bool HashesObsoletos { get; set; }

    public string Hashear(string contrasena) => $"hash:{contrasena}";

    public ResultadoVerificacionContrasena Verificar(string? hash, string contrasena)
    {
        if (hash is null)
        {
            VerificacionesFicticias++;
            return ResultadoVerificacionContrasena.Incorrecta;
        }

        if (hash != Hashear(contrasena))
        {
            return ResultadoVerificacionContrasena.Incorrecta;
        }

        return HashesObsoletos ? ResultadoVerificacionContrasena.CorrectaConHashObsoleto : ResultadoVerificacionContrasena.Correcta;
    }
}

public sealed class EmisorTokensFalso : IEmisorTokens
{
    public TimeSpan Vigencia => TimeSpan.FromMinutes(30);

    public TokenEmitido Emitir(Sesion sesion, Usuario usuario) => new($"token-{sesion.Id}", sesion.ExpiraEn);
}

public sealed class RepositoriosEnMemoria : IRepositorioUsuarios, IRepositorioRoles, IRepositorioSesiones, IRegistroAuditoria, IUnidadDeTrabajo
{
    public List<Usuario> Usuarios { get; } = [];
    public List<Rol> Roles { get; } = [];
    public List<Sesion> Sesiones { get; } = [];
    public List<EventoAuditoria> Auditoria { get; } = [];
    public int Guardados { get; private set; }

    Task<Usuario?> IRepositorioUsuarios.ObtenerPorIdAsync(Guid id, CancellationToken cancelacion) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));

    public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuarioNormalizado, CancellationToken cancelacion) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.NombreUsuario == nombreUsuarioNormalizado));

    public Task<bool> ExisteNombreUsuarioAsync(string nombreUsuarioNormalizado, CancellationToken cancelacion) =>
        Task.FromResult(Usuarios.Any(u => u.NombreUsuario == nombreUsuarioNormalizado));

    public Task<(IReadOnlyList<Usuario> Elementos, int Total)> ListarAsync(int pagina, int tamanoPagina, CancellationToken cancelacion)
    {
        IReadOnlyList<Usuario> elementos = [.. Usuarios.OrderBy(u => u.NombreUsuario).Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)];
        return Task.FromResult((elementos, Usuarios.Count));
    }

    public void Agregar(Usuario usuario) => Usuarios.Add(usuario);

    Task<Rol?> IRepositorioRoles.ObtenerPorIdAsync(Guid id, CancellationToken cancelacion) =>
        Task.FromResult(Roles.FirstOrDefault(r => r.Id == id));

    public Task<IReadOnlyList<Rol>> ObtenerPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Rol>>([.. Roles.Where(r => ids.Contains(r.Id))]);

    public Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId, CancellationToken cancelacion) =>
        Task.FromResult(Roles.Any(r => string.Equals(r.Nombre, nombre, StringComparison.OrdinalIgnoreCase) && r.Id != excluyendoId));

    public Task<IReadOnlyList<Rol>> ListarAsync(CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Rol>>([.. Roles.OrderBy(r => r.Nombre)]);

    public void Agregar(Rol rol) => Roles.Add(rol);

    Task<Sesion?> IRepositorioSesiones.ObtenerPorIdAsync(Guid id, CancellationToken cancelacion) =>
        Task.FromResult(Sesiones.FirstOrDefault(s => s.Id == id));

    public Task<IReadOnlyList<Sesion>> ObtenerVigentesDeUsuarioAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Sesion>>([.. Sesiones.Where(s => s.UsuarioId == usuarioId && s.EstaVigente(ahora))]);

    public void Agregar(Sesion sesion) => Sesiones.Add(sesion);

    public void Registrar(TipoEventoAuditoria tipo, Guid? actorId, string? nombreUsuarioActor, string? detalle, string? direccionIp) =>
        Auditoria.Add(EventoAuditoria.Registrar(DateTimeOffset.UtcNow, tipo, actorId, nombreUsuarioActor, detalle, direccionIp));

    public Task GuardarCambiosAsync(CancellationToken cancelacion)
    {
        Guardados++;
        return Task.CompletedTask;
    }
}

/// <summary>Arma los casos de uso con dobles en memoria y siembra un administrador y un rol de consulta.</summary>
public sealed class Entorno
{
    public static readonly DateTimeOffset Inicio = new(2026, 6, 1, 9, 0, 0, TimeSpan.Zero);
    public const string ContrasenaValida = "Contrasena#Segura1";

    public Entorno()
    {
        Reloj = new RelojFijo(Inicio);
        Hasheador = new HasheadorFalso();
        Administrador = AgregarUsuario("admin", ContrasenaValida, [Rol.CrearAdministrador()], requiereCambio: false);
        RolReportes = Rol.Crear("Reportes", null, [OpcionMenu.Reportes]);
        Repos.Roles.Add(RolReportes);
        Repos.Roles.AddRange(Administrador.Roles);
    }

    public RepositoriosEnMemoria Repos { get; } = new();
    public RelojFijo Reloj { get; }
    public HasheadorFalso Hasheador { get; }
    public EmisorTokensFalso Emisor { get; } = new();
    public Usuario Administrador { get; }
    public Rol RolReportes { get; }

    public Usuario AgregarUsuario(string nombre, string contrasena, IEnumerable<Rol> roles, bool requiereCambio = false)
    {
        var usuario = Usuario.Crear(nombre, $"Nombre de {nombre}", Hasheador.Hashear(contrasena), Reloj.GetUtcNow(), requiereCambio);
        usuario.AsignarRoles(roles);
        Repos.Usuarios.Add(usuario);
        return usuario;
    }

    public Sesion AgregarSesion(Usuario usuario)
    {
        var sesion = Sesion.Iniciar(usuario.Id, Reloj.GetUtcNow(), TimeSpan.FromMinutes(30));
        Repos.Sesiones.Add(sesion);
        return sesion;
    }

    public Actor ActorDe(Usuario usuario) => new(usuario.Id, AgregarSesion(usuario).Id, "10.0.0.1");

    public ServicioDeActor ServicioDeActor => new(Repos, Reloj);
}
