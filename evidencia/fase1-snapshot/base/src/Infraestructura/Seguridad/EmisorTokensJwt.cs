using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Seguridad.Aplicacion.Abstracciones;
using Seguridad.Dominio.Entidades;

namespace Seguridad.Infraestructura.Seguridad;

public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";

    [Required, MinLength(32)]
    public string Clave { get; set; } = string.Empty;

    [Required]
    public string Emisor { get; set; } = string.Empty;

    [Required]
    public string Audiencia { get; set; } = string.Empty;

    [Range(1, 480)]
    public int VigenciaMinutos { get; set; } = 30;

    public SymmetricSecurityKey CrearLlave() => new(Encoding.UTF8.GetBytes(Clave));

    public TokenValidationParameters CrearParametrosDeValidacion() =>
        new()
        {
            ValidateIssuer = true,
            ValidIssuer = Emisor,
            ValidateAudience = true,
            ValidAudience = Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = CrearLlave(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = JwtRegisteredClaimNames.UniqueName
        };
}

internal sealed class EmisorTokensJwt(IOptions<OpcionesJwt> opciones) : IEmisorTokens
{
    private readonly OpcionesJwt _opciones = opciones.Value;
    private readonly JsonWebTokenHandler _manejador = new();

    public TimeSpan Vigencia => TimeSpan.FromMinutes(_opciones.VigenciaMinutos);

    public TokenEmitido Emitir(Sesion sesion, Usuario usuario)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _opciones.Emisor,
            Audience = _opciones.Audiencia,
            IssuedAt = sesion.EmitidaEn.UtcDateTime,
            NotBefore = sesion.EmitidaEn.UtcDateTime,
            Expires = sesion.ExpiraEn.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = usuario.Id.ToString(),
                [JwtRegisteredClaimNames.Jti] = sesion.Id.ToString(),
                [JwtRegisteredClaimNames.UniqueName] = usuario.NombreUsuario
            },
            SigningCredentials = new SigningCredentials(_opciones.CrearLlave(), SecurityAlgorithms.HmacSha256)
        };

        return new TokenEmitido(_manejador.CreateToken(descriptor), sesion.ExpiraEn);
    }
}
