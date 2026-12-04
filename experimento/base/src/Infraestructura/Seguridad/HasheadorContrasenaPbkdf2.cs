using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Seguridad.Aplicacion.Abstracciones;

namespace Seguridad.Infraestructura.Seguridad;

public sealed class OpcionesHash
{
    public const string Seccion = "Seguridad:Hash";

    [Range(10_000, 10_000_000)]
    public int Iteraciones { get; set; } = 210_000;
}

internal sealed class HasheadorContrasenaPbkdf2 : IHasheadorContrasena
{
    private const string Prefijo = "v1.pbkdf2-sha512";
    private const int TamanoSal = 16;
    private const int TamanoHash = 32;
    private static readonly HashAlgorithmName Algoritmo = HashAlgorithmName.SHA512;

    private readonly int _iteraciones;
    private readonly string _hashFicticio;

    public HasheadorContrasenaPbkdf2(IOptions<OpcionesHash> opciones)
    {
        _iteraciones = opciones.Value.Iteraciones;
        _hashFicticio = Hashear(Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)));
    }

    public string Hashear(string contrasena)
    {
        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, _iteraciones, Algoritmo, TamanoHash);
        return $"{Prefijo}${_iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public ResultadoVerificacionContrasena Verificar(string? hash, string contrasena)
    {
        if (hash is null)
        {
            Verificar(_hashFicticio, contrasena);
            return ResultadoVerificacionContrasena.Incorrecta;
        }

        if (!TryLeer(hash, out var iteraciones, out var sal, out var esperado))
        {
            return ResultadoVerificacionContrasena.Incorrecta;
        }

        var calculado = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, iteraciones, Algoritmo, esperado.Length);
        if (!CryptographicOperations.FixedTimeEquals(calculado, esperado))
        {
            return ResultadoVerificacionContrasena.Incorrecta;
        }

        return iteraciones < _iteraciones
            ? ResultadoVerificacionContrasena.CorrectaConHashObsoleto
            : ResultadoVerificacionContrasena.Correcta;
    }

    private static bool TryLeer(string hash, out int iteraciones, out byte[] sal, out byte[] esperado)
    {
        iteraciones = 0;
        sal = [];
        esperado = [];

        var partes = hash.Split('$');
        if (partes.Length != 4 || partes[0] != Prefijo || !int.TryParse(partes[1], out iteraciones) || iteraciones < 1)
        {
            return false;
        }

        try
        {
            sal = Convert.FromBase64String(partes[2]);
            esperado = Convert.FromBase64String(partes[3]);
            return sal.Length > 0 && esperado.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
