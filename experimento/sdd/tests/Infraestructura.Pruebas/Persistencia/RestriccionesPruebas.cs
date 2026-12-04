using Dominio.Constantes;
using Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Pruebas.Persistencia;

public class RestriccionesPruebas : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly ContextoSqlite _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public async Task El_catalogo_de_opciones_queda_sembrado()
    {
        await using var db = _sqlite.Crear();

        var codigos = await db.OpcionesMenu.Select(o => o.Codigo).ToListAsync();

        Assert.Equivalent(OpcionesMenu.Todas, codigos);
    }

    [Fact]
    public async Task Rechaza_nombres_de_usuario_repetidos_sin_distinguir_mayusculas()
    {
        await using var db = _sqlite.Crear();
        db.Usuarios.Add(Usuario.Crear("Carlos", "Uno", "h", false, Ahora));
        await db.SaveChangesAsync();

        db.Usuarios.Add(Usuario.Crear("cARLOS", "Dos", "h", false, Ahora));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Rechaza_nombres_de_rol_repetidos_sin_distinguir_mayusculas()
    {
        await using var db = _sqlite.Crear();
        db.Roles.Add(Rol.Crear("Consulta", [OpcionesMenu.Reportes]));
        await db.SaveChangesAsync();

        db.Roles.Add(Rol.Crear("CONSULTA", [OpcionesMenu.Catalogos]));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Rechaza_dos_sesiones_con_el_mismo_hash_de_token()
    {
        await using var db = _sqlite.Crear();
        var usuario = Usuario.Crear("carlos", "Carlos", "h", false, Ahora);
        db.Usuarios.Add(usuario);
        db.Sesiones.Add(Sesion.Abrir(usuario.Id, "mismo", Ahora, Ahora.AddHours(8)));
        await db.SaveChangesAsync();

        db.Sesiones.Add(Sesion.Abrir(usuario.Id, "mismo", Ahora, Ahora.AddHours(8)));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Dos_ediciones_simultaneas_del_mismo_usuario_chocan_por_la_version()
    {
        await using var inicial = _sqlite.Crear();
        var usuario = Usuario.Crear("carlos", "Carlos", "h", false, Ahora);
        inicial.Usuarios.Add(usuario);
        await inicial.SaveChangesAsync();

        await using var a = _sqlite.Crear();
        await using var b = _sqlite.Crear();
        var deA = await a.Usuarios.SingleAsync();
        var deB = await b.Usuarios.SingleAsync();
        deA.EditarNombreCompleto("Primero");
        deB.EditarNombreCompleto("Segundo");

        await a.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
        Assert.Equal(1, deA.Version);
    }

    [Fact]
    public async Task Cambiar_los_roles_de_un_usuario_incrementa_su_version()
    {
        await using var db = _sqlite.Crear();
        var rol = Rol.Crear("Consulta", [OpcionesMenu.Reportes]);
        var usuario = Usuario.Crear("carlos", "Carlos", "h", false, Ahora);
        db.AddRange(rol, usuario);
        await db.SaveChangesAsync();
        var antes = usuario.Version;

        usuario.AsignarRoles([rol]);
        await db.SaveChangesAsync();

        Assert.Equal(antes + 1, usuario.Version);
    }

    [Fact]
    public async Task Cambiar_las_opciones_de_un_rol_incrementa_su_version()
    {
        await using var db = _sqlite.Crear();
        var rol = Rol.Crear("Consulta", [OpcionesMenu.Reportes]);
        db.Roles.Add(rol);
        await db.SaveChangesAsync();
        var antes = rol.Version;

        rol.Editar("Consulta", [OpcionesMenu.Catalogos, OpcionesMenu.Reportes]);
        await db.SaveChangesAsync();

        await using var otra = _sqlite.Crear();
        var releido = await otra.Roles.Include(r => r.OpcionesAsignadas).SingleAsync();
        Assert.Equal(antes + 1, releido.Version);
        Assert.Equivalent(new[] { OpcionesMenu.Catalogos, OpcionesMenu.Reportes }, releido.Opciones);
    }

    [Fact]
    public async Task El_detalle_de_un_evento_se_guarda_con_un_maximo_de_200_caracteres()
    {
        await using var db = _sqlite.Crear();
        db.EventosSeguridad.Add(EventoSeguridad.Crear(
            Ahora, null, "carlos", AccionSeguridad.InicioSesion, ResultadoSeguridad.Fallido, null, new string('x', 400)));
        await db.SaveChangesAsync();

        await using var otra = _sqlite.Crear();
        Assert.Equal(200, (await otra.EventosSeguridad.SingleAsync()).Detalle!.Length);
    }

    [Fact]
    public async Task Los_instantes_se_leen_como_utc()
    {
        await using var db = _sqlite.Crear();
        db.Usuarios.Add(Usuario.Crear("carlos", "Carlos", "h", false, Ahora));
        await db.SaveChangesAsync();

        await using var otra = _sqlite.Crear();
        var usuario = await otra.Usuarios.SingleAsync();

        Assert.Equal(DateTimeKind.Utc, usuario.CreadoUtc.Kind);
        Assert.Equal(Ahora, usuario.CreadoUtc);
    }

    [Fact]
    public async Task No_se_puede_asignar_una_opcion_fuera_del_catalogo_a_nivel_de_base_de_datos()
    {
        await using var db = _sqlite.Crear();
        var rol = Rol.Crear("Consulta", [OpcionesMenu.Reportes]);
        db.Roles.Add(rol);
        await db.SaveChangesAsync();

        db.RolesOpciones.Add(new RolOpcion { RolId = rol.Id, OpcionCodigo = "Inexistente" });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
