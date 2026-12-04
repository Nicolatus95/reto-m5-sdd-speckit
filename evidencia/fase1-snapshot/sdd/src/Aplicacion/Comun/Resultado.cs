namespace Aplicacion.Comun;

public class Resultado
{
    protected Resultado(Error? error) => Error = error;

    public bool EsExitoso => Error is null;

    public Error? Error { get; }

    public static Resultado Exito() => new(null);

    public static Resultado Fallo(Error error) => new(error);

    public static Resultado<T> Exito<T>(T valor) => new(valor, null);

    public static Resultado<T> Fallo<T>(Error error) => new(default, error);
}

public sealed class Resultado<T> : Resultado
{
    private readonly T? _valor;

    internal Resultado(T? valor, Error? error)
        : base(error) => _valor = valor;

    public T Valor => EsExitoso
        ? _valor!
        : throw new InvalidOperationException("Un resultado fallido no tiene valor.");
}
