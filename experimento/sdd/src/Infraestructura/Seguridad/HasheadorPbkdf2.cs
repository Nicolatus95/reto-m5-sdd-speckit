using System.Security.Cryptography;
using Aplicacion.Abstracciones;

namespace Infraestructura.Seguridad;

public class HasheadorPbkdf2 : IHasheadorContrasena
{
    private const string Version = "v1";
    private const int TamanoSal = 16;
    private const int TamanoHash = 32;
    private static readonly HashAlgorithmName Algoritmo = HashAlgorithmName.SHA256;

    private readonly int _iteraciones;

    public HasheadorPbkdf2(int iteraciones)
    {
        _iteraciones = iteraciones;
        HashFicticio = Hashear("contrasena-ficticia-sin-usuario");
    }

    public string HashFicticio { get; }

    public string Hashear(string contrasena)
    {
        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, _iteraciones, Algoritmo, TamanoHash);
        return $"{Version}.{_iteraciones}.{Convert.ToBase64String(sal)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string hash, string contrasena)
    {
        if (!TryLeer(hash, out var iteraciones, out var sal, out var esperado))
        {
            return false;
        }

        var calculado = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, iteraciones, Algoritmo, esperado.Length);
        return CryptographicOperations.FixedTimeEquals(calculado, esperado);
    }

    public bool NecesitaRehash(string hash) =>
        !TryLeer(hash, out var iteraciones, out _, out _) || iteraciones < _iteraciones;

    private static bool TryLeer(string hash, out int iteraciones, out byte[] sal, out byte[] valor)
    {
        iteraciones = 0;
        sal = [];
        valor = [];
        var partes = hash.Split('.');
        if (partes.Length != 4
            || partes[0] != Version
            || !int.TryParse(partes[1], out iteraciones)
            || iteraciones <= 0)
        {
            return false;
        }

        try
        {
            sal = Convert.FromBase64String(partes[2]);
            valor = Convert.FromBase64String(partes[3]);
            return valor.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
