using Aplicacion.Abstracciones;
using Aplicacion.Comun;

namespace Aplicacion.Pruebas.Dobles;

public class UnidadDeTrabajoEnMemoria(AlmacenEnMemoria almacen) : IUnidadDeTrabajo
{
    public Task<Resultado> GuardarCambiosAsync()
    {
        if (almacen.ConflictosPendientes > 0)
        {
            // Como en EF, el conflicto deja las entidades modificadas en memoria hasta que se descartan.
            almacen.ConflictosPendientes--;
            return Task.FromResult(Resultado.Fallo(Error.Conflicto("Conflicto de concurrencia.")));
        }

        almacen.Guardados++;
        almacen.ConfirmarBase();
        return Task.FromResult(Resultado.Exito());
    }

    public void ProtegerAdministracion() => almacen.ProteccionesDeAdministracion++;

    public void DescartarCambios() => almacen.RevertirBase();

    public async Task<TResultado> EjecutarEnTransaccionAsync<TResultado>(Func<Task<TResultado>> operacion)
        where TResultado : Resultado
    {
        var instantanea = InstantaneaAlmacen.Tomar(almacen);
        var resultado = await operacion();
        if (!resultado.EsExitoso)
        {
            instantanea.Restaurar();
            almacen.ConfirmarBase();
        }

        return resultado;
    }
}
