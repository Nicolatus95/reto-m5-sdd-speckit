using Aplicacion.Abstracciones;
using Aplicacion.Comun;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Persistencia;

public class UnidadDeTrabajo(SeguridadDbContext db) : IUnidadDeTrabajo
{
    public async Task<Resultado> GuardarCambiosAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return Resultado.Exito();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Resultado.Fallo(Error.Conflicto("El recurso fue modificado por otra operación; vuelva a intentarlo."));
        }
        catch (DbUpdateException excepcion) when (EsViolacionDeUnicidad(excepcion))
        {
            return Resultado.Fallo(Error.Conflicto("Ya existe un registro con ese nombre."));
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException excepcion) =>
        excepcion.InnerException switch
        {
            SqlException { Number: 2601 or 2627 } => true,
            { Message: var mensaje } => mensaje.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };

    public void DescartarCambios() => db.ChangeTracker.Clear();

    public void ProtegerAdministracion()
    {
        var control = db.ControlAdministracion.Find(1)
            ?? throw new InvalidOperationException("Falta la fila de control de administración.");
        control.Tocar();
    }

    public async Task<TResultado> EjecutarEnTransaccionAsync<TResultado>(Func<Task<TResultado>> operacion)
        where TResultado : Resultado
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var resultado = await operacion();
        if (resultado.EsExitoso)
        {
            await transaccion.CommitAsync();
        }
        else
        {
            await transaccion.RollbackAsync();
        }

        return resultado;
    }
}
