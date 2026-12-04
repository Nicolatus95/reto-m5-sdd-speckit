using Aplicacion.Abstracciones;
using Dominio.Reglas;

namespace Aplicacion.Comun;

/// <summary>
/// Debe usarse dentro de <see cref="IUnidadDeTrabajo.EjecutarEnTransaccionAsync{TResultado}"/>: guarda los cambios
/// pendientes para que el conteo los vea y, si el resultado es un fallo, la transacción los revierte.
/// </summary>
public class ProtectorAdministracion(IRepositorioUsuarios usuarios, IUnidadDeTrabajo unidad) : ICasoDeUso
{
    public Resultado VerificarAutodesactivacion(Guid actorId, Guid objetivoId) =>
        ReglaAdministracion.EsAutodesactivacion(actorId, objetivoId)
            ? Resultado.Fallo(Error.Conflicto("Un usuario no puede desactivarse a sí mismo."))
            : Resultado.Exito();

    public async Task<Resultado> VerificarTrasCambioAsync()
    {
        unidad.ProtegerAdministracion();
        var guardado = await unidad.GuardarCambiosAsync();
        if (!guardado.EsExitoso)
        {
            return guardado;
        }

        var activos = await usuarios.ListarActivosConRolesAsync();
        return ReglaAdministracion.ContarAdministradoresActivos(activos) == 0
            ? Resultado.Fallo(Error.Conflicto("La operación dejaría al sistema sin un administrador activo."))
            : Resultado.Exito();
    }
}
