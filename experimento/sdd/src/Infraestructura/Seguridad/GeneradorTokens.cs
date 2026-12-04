using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Aplicacion.Abstracciones;

namespace Infraestructura.Seguridad;

public class GeneradorTokens : IGeneradorTokens
{
    private const int BytesToken = 32;

    public (string Token, string Hash) Generar()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(BytesToken));
        return (token, Hashear(token));
    }

    public string Hashear(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
