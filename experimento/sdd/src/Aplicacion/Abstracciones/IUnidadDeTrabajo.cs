using Aplicacion.Comun;

namespace Aplicacion.Abstracciones;

public interface IUnidadDeTrabajo
{
    Task<Resultado> GuardarCambiosAsync();

    Task<TResultado> EjecutarEnTransaccionAsync<TResultado>(Func<Task<TResultado>> operacion)
        where TResultado : Resultado;

    void ProtegerAdministracion();

    /// <summary>Descarta los cambios pendientes y las entidades en memoria para reintentar tras un conflicto.</summary>
    void DescartarCambios();
}
