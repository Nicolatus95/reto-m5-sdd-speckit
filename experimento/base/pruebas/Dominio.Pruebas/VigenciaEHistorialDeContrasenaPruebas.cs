using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Dominio.Pruebas;

public class VigenciaEHistorialDeContrasenaPruebas
{
    private static readonly DateTimeOffset Ahora = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static Usuario NuevoUsuario() => Usuario.Crear("maria", "María López", "hash0", Ahora, requiereCambioContrasena: false);

    [Fact]
    public void La_contrasena_caduca_al_cumplirse_la_vigencia()
    {
        Assert.False(PoliticaDeVigenciaDeContrasena.HaCaducado(Ahora, Ahora.AddDays(PoliticaDeVigenciaDeContrasena.VigenciaDias).AddTicks(-1)));
        Assert.True(PoliticaDeVigenciaDeContrasena.HaCaducado(Ahora, Ahora.AddDays(PoliticaDeVigenciaDeContrasena.VigenciaDias)));
    }

    [Fact]
    public void Una_contrasena_caducada_obliga_a_cambiarla_y_deja_al_usuario_sin_permisos()
    {
        var usuario = NuevoUsuario();
        usuario.AsignarRoles([Rol.Crear("A", null, [OpcionMenu.Reportes])]);
        var despues = Ahora + PoliticaDeVigenciaDeContrasena.Vigencia;

        Assert.False(usuario.DebeCambiarContrasena(despues - TimeSpan.FromSeconds(1)));
        Assert.True(usuario.DebeCambiarContrasena(despues));
        Assert.Single(usuario.OpcionesPermitidas(despues - TimeSpan.FromSeconds(1)));
        Assert.Empty(usuario.OpcionesPermitidas(despues));
        Assert.Single(usuario.OpcionesAsignadas());
    }

    [Fact]
    public void Cambiar_la_contrasena_reinicia_la_vigencia()
    {
        var usuario = NuevoUsuario();
        var cambio = Ahora + PoliticaDeVigenciaDeContrasena.Vigencia;

        usuario.CambiarContrasena("hash1", cambio);

        Assert.Equal(cambio, usuario.ContrasenaCambiadaEn);
        Assert.False(usuario.DebeCambiarContrasena(cambio + PoliticaDeVigenciaDeContrasena.Vigencia - TimeSpan.FromSeconds(1)));
        Assert.True(usuario.DebeCambiarContrasena(cambio + PoliticaDeVigenciaDeContrasena.Vigencia));
    }

    [Fact]
    public void Actualizar_el_hash_por_obsolescencia_no_reinicia_la_vigencia()
    {
        var usuario = NuevoUsuario();

        usuario.ActualizarHashContrasena("hash-nuevo-algoritmo");

        Assert.Equal(Ahora, usuario.ContrasenaCambiadaEn);
        Assert.Empty(usuario.Historial);
    }

    [Fact]
    public void Las_contrasenas_no_reutilizables_son_la_actual_y_las_anteriores()
    {
        var usuario = NuevoUsuario();
        usuario.CambiarContrasena("hash1", Ahora.AddDays(1));
        usuario.CambiarContrasena("hash2", Ahora.AddDays(2));

        Assert.Equal(["hash2", "hash1", "hash0"], usuario.HashesNoReutilizables());
    }

    [Fact]
    public void Solo_se_recuerdan_las_ultimas_contrasenas_definidas_por_la_politica()
    {
        var usuario = NuevoUsuario();
        for (var i = 1; i <= PoliticaDeHistorialDeContrasenas.Recordadas + 2; i++)
        {
            usuario.CambiarContrasena($"hash{i}", Ahora.AddDays(i));
        }

        var recordadas = usuario.HashesNoReutilizables().ToList();

        Assert.Equal(PoliticaDeHistorialDeContrasenas.Recordadas, recordadas.Count);
        Assert.Equal($"hash{PoliticaDeHistorialDeContrasenas.Recordadas + 2}", recordadas[0]);
        Assert.DoesNotContain("hash0", recordadas);
        Assert.DoesNotContain("hash1", recordadas);
        Assert.DoesNotContain("hash2", recordadas);
        Assert.Contains("hash3", recordadas);
    }
}
