using Seguridad.Dominio.Entidades;

namespace Seguridad.Aplicacion.Abstracciones;

public enum ResultadoVerificacionContrasena
{
    Incorrecta,
    Correcta,
    CorrectaConHashObsoleto
}

public interface IHasheadorContrasena
{
    string Hashear(string contrasena);

    /// <summary>Con <paramref name="hash"/> nulo ejecuta un cálculo equivalente y devuelve siempre Incorrecta.</summary>
    ResultadoVerificacionContrasena Verificar(string? hash, string contrasena);
}

public sealed record TokenEmitido(string Token, DateTimeOffset ExpiraEn);

public interface IEmisorTokens
{
    TimeSpan Vigencia { get; }

    TokenEmitido Emitir(Sesion sesion, Usuario usuario);
}
