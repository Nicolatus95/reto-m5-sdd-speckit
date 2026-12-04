namespace Seguridad.Dominio.Excepciones;

public abstract class ExcepcionDeDominio(string mensaje) : Exception(mensaje);

public sealed class ExcepcionDeValidacion(string mensaje, IReadOnlyCollection<string>? detalles = null)
    : ExcepcionDeDominio(mensaje)
{
    public IReadOnlyCollection<string> Detalles { get; } = detalles ?? [];
}

public sealed class ExcepcionNoEncontrado(string mensaje) : ExcepcionDeDominio(mensaje);

public sealed class ExcepcionDeConflicto(string mensaje) : ExcepcionDeDominio(mensaje);

public sealed class ExcepcionCredencialesInvalidas() : ExcepcionDeDominio("Credenciales inválidas.");

public sealed class ExcepcionOperacionNoPermitida(string mensaje) : ExcepcionDeDominio(mensaje);
