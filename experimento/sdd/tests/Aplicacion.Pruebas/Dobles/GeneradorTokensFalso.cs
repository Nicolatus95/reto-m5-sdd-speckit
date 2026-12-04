using Aplicacion.Abstracciones;

namespace Aplicacion.Pruebas.Dobles;

public class GeneradorTokensFalso : IGeneradorTokens
{
    private int _contador;

    public (string Token, string Hash) Generar()
    {
        var token = $"token-{++_contador}";
        return (token, Hashear(token));
    }

    public string Hashear(string token) => $"h({token})";
}
