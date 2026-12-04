namespace Aplicacion.Abstracciones;

public interface IGeneradorTokens
{
    (string Token, string Hash) Generar();

    string Hashear(string token);
}
