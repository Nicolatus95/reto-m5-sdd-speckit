using Dominio.Constantes;
using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Persistencia;

namespace Infraestructura.Pruebas.Persistencia;

public class RepositoriosPruebas : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private readonly ContextoSqlite _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public async Task Lista_los_usuarios_activos_con_roles_y_opciones_y_omite_los_desactivados()
    {
        await using (var db = _sqlite.Crear())
        {
            var usuariosRol = Rol.Crear("Usuarios", [OpcionesMenu.SeguridadUsuarios]);
            var rolesRol = Rol.Crear("Roles", [OpcionesMenu.SeguridadRoles]);
            var admin = Usuario.Crear("admin", "Admin", "h", false, Ahora);
            admin.AsignarRoles([usuariosRol, rolesRol]);
            var desactivado = Usuario.Crear("baja", "Baja", "h", false, Ahora);
            desactivado.AsignarRoles([usuariosRol, rolesRol]);
            desactivado.Desactivar();
            db.AddRange(usuariosRol, rolesRol, admin, desactivado);
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var activos = await new RepositorioUsuarios(lectura).ListarActivosConRolesAsync();

        var unico = Assert.Single(activos);
        Assert.Equal("admin", unico.NombreUsuario);
        Assert.Equal(2, unico.Roles.Count);
        Assert.True(ReglaAdministracion.EsAdministrador(unico));
    }

    [Fact]
    public async Task Obtiene_un_usuario_por_nombre_normalizado()
    {
        await using (var db = _sqlite.Crear())
        {
            db.Usuarios.Add(Usuario.Crear("Carlos", "Carlos", "h", false, Ahora));
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var repositorio = new RepositorioUsuarios(lectura);

        Assert.NotNull(await repositorio.ObtenerPorNombreNormalizadoAsync(ReglaNombreUsuario.Normalizar("cARLOS")));
        Assert.Null(await repositorio.ObtenerPorNombreNormalizadoAsync("OTRO"));
    }

    [Fact]
    public async Task Pagina_los_usuarios_ordenados_por_nombre()
    {
        await using (var db = _sqlite.Crear())
        {
            foreach (var nombre in new[] { "carla", "ana", "beto", "dora", "eva" })
            {
                db.Usuarios.Add(Usuario.Crear(nombre, nombre, "h", false, Ahora));
            }

            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var pagina = await new RepositorioUsuarios(lectura).ListarAsync(2, 2);

        Assert.Equal(5, pagina.Total);
        Assert.Equal(["carla", "dora"], pagina.Elementos.Select(u => u.NombreUsuario));
    }

    [Fact]
    public async Task Los_roles_se_listan_con_sus_opciones_y_se_busca_por_nombre()
    {
        Guid id;
        await using (var db = _sqlite.Crear())
        {
            var rol = Rol.Crear("Consulta", [OpcionesMenu.Reportes, OpcionesMenu.Catalogos]);
            id = rol.Id;
            db.Roles.Add(rol);
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var repositorio = new RepositorioRoles(lectura);

        var pagina = await repositorio.ListarAsync(1, 10);
        Assert.Equal(2, Assert.Single(pagina.Elementos).Opciones.Count);
        Assert.True(await repositorio.ExistePorNombreNormalizadoAsync("CONSULTA", null));
        Assert.False(await repositorio.ExistePorNombreNormalizadoAsync("CONSULTA", id));
        Assert.Single(await repositorio.ObtenerPorIdsAsync([id]));
    }

    [Fact]
    public async Task Cierra_todas_las_sesiones_abiertas_de_un_usuario_salvo_la_indicada()
    {
        await using var db = _sqlite.Crear();
        var usuario = Usuario.Crear("carlos", "Carlos", "h", false, Ahora);
        var a = Sesion.Abrir(usuario.Id, "a", Ahora, Ahora.AddHours(8));
        var b = Sesion.Abrir(usuario.Id, "b", Ahora, Ahora.AddHours(8));
        db.Usuarios.Add(usuario);
        db.Sesiones.AddRange(a, b);
        await db.SaveChangesAsync();

        await new RepositorioSesiones(db).CerrarTodasDeUsuarioAsync(
            usuario.Id, MotivoCierreSesion.ContrasenaCambiada, Ahora.AddMinutes(1), a.Id);

        Assert.Null(a.CerradaUtc);
        Assert.NotNull(b.CerradaUtc);
        Assert.Equal(MotivoCierreSesion.ContrasenaCambiada, b.MotivoCierre);
    }

    [Fact]
    public async Task Obtiene_una_sesion_por_el_hash_del_token()
    {
        await using (var db = _sqlite.Crear())
        {
            var usuario = Usuario.Crear("carlos", "Carlos", "h", false, Ahora);
            db.Usuarios.Add(usuario);
            db.Sesiones.Add(Sesion.Abrir(usuario.Id, "hash-1", Ahora, Ahora.AddHours(8)));
            await db.SaveChangesAsync();
        }

        await using var lectura = _sqlite.Crear();
        var repositorio = new RepositorioSesiones(lectura);

        Assert.NotNull(await repositorio.ObtenerPorHashAsync("hash-1"));
        Assert.Null(await repositorio.ObtenerPorHashAsync("otro"));
    }
}
