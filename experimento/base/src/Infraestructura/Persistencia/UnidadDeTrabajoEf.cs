using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Excepciones;

namespace Seguridad.Infraestructura.Persistencia;

internal sealed class UnidadDeTrabajoEf(ContextoSeguridad contexto) : IUnidadDeTrabajo
{
    private const int ViolacionDeIndiceUnico = 2601;
    private const int ViolacionDeRestriccionUnica = 2627;

    public async Task GuardarCambiosAsync(CancellationToken cancelacion)
    {
        try
        {
            await contexto.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ExcepcionDeConflicto("El recurso fue modificado por otra operación. Reintente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ViolacionDeIndiceUnico or ViolacionDeRestriccionUnica })
        {
            throw new ExcepcionDeConflicto("Ya existe un registro con esos datos.");
        }
    }
}
