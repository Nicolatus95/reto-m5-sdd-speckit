using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Dominio.Constantes;

namespace Aplicacion.Pruebas.Comun;

public class ProtectorAdministracionPruebas
{
    private readonly EscenarioPrueba _e = new();

    [Fact]
    public async Task Rechaza_dejar_cero_administradores()
    {
        var admin = _e.CrearAdministrador();

        admin.Desactivar();
        var resultado = await _e.Protector.VerificarTrasCambioAsync();

        Assert.Equal(TipoError.Conflicto, resultado.Error?.Tipo);
        Assert.Equal(1, _e.Almacen.ProteccionesDeAdministracion);
    }

    [Fact]
    public async Task Permite_el_cambio_si_queda_otro_administrador()
    {
        var uno = _e.CrearAdministrador("uno");
        _e.CrearAdministrador("dos");

        uno.Desactivar();

        Assert.True((await _e.Protector.VerificarTrasCambioAsync()).EsExitoso);
    }

    [Fact]
    public async Task Rechaza_quitar_la_ultima_opcion_de_seguridad_a_un_rol()
    {
        var rol = _e.CrearRolAdministrador();
        _e.CrearUsuario("uno", roles: rol);

        rol.Editar(rol.Nombre, [OpcionesMenu.Reportes]);

        Assert.False((await _e.Protector.VerificarTrasCambioAsync()).EsExitoso);
    }

    [Fact]
    public void Rechaza_la_autodesactivacion()
    {
        var id = Guid.NewGuid();

        Assert.Equal(TipoError.Conflicto, _e.Protector.VerificarAutodesactivacion(id, id).Error?.Tipo);
        Assert.True(_e.Protector.VerificarAutodesactivacion(id, Guid.NewGuid()).EsExitoso);
    }

    [Fact]
    public async Task La_transaccion_revierte_el_cambio_si_deja_cero_administradores()
    {
        var admin = _e.CrearAdministrador();

        var resultado = await _e.Unidad.EjecutarEnTransaccionAsync(async () =>
        {
            admin.Desactivar();
            return await _e.Protector.VerificarTrasCambioAsync();
        });

        Assert.False(resultado.EsExitoso);
        Assert.True(admin.Activo);
    }

    [Fact]
    public async Task La_transaccion_confirma_si_el_resultado_es_exitoso()
    {
        var uno = _e.CrearAdministrador("uno");
        _e.CrearAdministrador("dos");

        var resultado = await _e.Unidad.EjecutarEnTransaccionAsync(async () =>
        {
            uno.Desactivar();
            return await _e.Protector.VerificarTrasCambioAsync();
        });

        Assert.True(resultado.EsExitoso);
        Assert.False(uno.Activo);
    }
}
