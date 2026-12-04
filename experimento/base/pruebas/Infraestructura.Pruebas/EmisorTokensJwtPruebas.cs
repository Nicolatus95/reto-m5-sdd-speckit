using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Seguridad.Dominio.Entidades;
using Seguridad.Infraestructura.Seguridad;

namespace Seguridad.Infraestructura.Pruebas;

public class EmisorTokensJwtPruebas
{
    private static readonly DateTimeOffset Ahora = DateTimeOffset.UtcNow;

    private static readonly OpcionesJwt Opciones = new()
    {
        Clave = "clave-de-pruebas-con-longitud-suficiente-0123456789",
        Emisor = "emisor",
        Audiencia = "audiencia",
        VigenciaMinutos = 30
    };

    private readonly Usuario _usuario = Usuario.Crear("maria", "María", "hash", Ahora, false);
    private readonly EmisorTokensJwt _emisor = new(Options.Create(Opciones));

    private async Task<TokenValidationResult> Validar(string token, OpcionesJwt? opciones = null) =>
        await new JsonWebTokenHandler().ValidateTokenAsync(token, (opciones ?? Opciones).CrearParametrosDeValidacion());

    [Fact]
    public async Task El_token_emitido_es_valido_e_identifica_usuario_y_sesion_sin_incluir_permisos()
    {
        var sesion = Sesion.Iniciar(_usuario.Id, Ahora, _emisor.Vigencia);

        var emitido = _emisor.Emitir(sesion, _usuario);
        var resultado = await Validar(emitido.Token);

        Assert.True(resultado.IsValid);
        var token = (JsonWebToken)resultado.SecurityToken;
        Assert.Equal(_usuario.Id.ToString(), token.Subject);
        Assert.Equal(sesion.Id.ToString(), token.Id);
        Assert.Equal(sesion.ExpiraEn, emitido.ExpiraEn);
        Assert.DoesNotContain(token.Claims, c => c.Type is "role" or "roles" or "permisos");
    }

    [Fact]
    public async Task Rechaza_un_token_expirado()
    {
        var sesion = Sesion.Iniciar(_usuario.Id, Ahora.AddHours(-2), TimeSpan.FromMinutes(30));

        var resultado = await Validar(_emisor.Emitir(sesion, _usuario).Token);

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public async Task Rechaza_un_token_alterado()
    {
        var token = _emisor.Emitir(Sesion.Iniciar(_usuario.Id, Ahora, _emisor.Vigencia), _usuario).Token;
        var partes = token.Split('.');
        var alterado = $"{partes[0]}.{partes[1]}.{new string(partes[2].Reverse().ToArray())}";

        Assert.False((await Validar(alterado)).IsValid);
    }

    [Fact]
    public async Task Rechaza_tokens_firmados_con_otra_clave_emisor_o_audiencia()
    {
        var token = _emisor.Emitir(Sesion.Iniciar(_usuario.Id, Ahora, _emisor.Vigencia), _usuario).Token;

        Assert.False((await Validar(token, Copia(clave: "otra-clave-distinta-con-longitud-suficiente-9876543210"))).IsValid);
        Assert.False((await Validar(token, Copia(emisor: "otro"))).IsValid);
        Assert.False((await Validar(token, Copia(audiencia: "otra"))).IsValid);
    }

    [Fact]
    public async Task Rechaza_tokens_sin_firma_o_con_otro_algoritmo()
    {
        var sinFirma = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Opciones.Emisor,
            Audience = Opciones.Audiencia,
            Expires = Ahora.AddMinutes(5).UtcDateTime,
            Claims = new Dictionary<string, object> { ["sub"] = Guid.NewGuid().ToString() }
        });
        var hs512 = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Opciones.Emisor,
            Audience = Opciones.Audiencia,
            Expires = Ahora.AddMinutes(5).UtcDateTime,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Opciones.Clave + Opciones.Clave)), SecurityAlgorithms.HmacSha512)
        });

        Assert.False((await Validar(sinFirma)).IsValid);
        Assert.False((await Validar(hs512)).IsValid);
    }

    [Fact]
    public void La_clave_corta_no_pasa_la_validacion_de_opciones()
    {
        var contexto = new System.ComponentModel.DataAnnotations.ValidationContext(new OpcionesJwt { Clave = "corta", Emisor = "e", Audiencia = "a" });
        var errores = new List<System.ComponentModel.DataAnnotations.ValidationResult>();

        Assert.False(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(contexto.ObjectInstance, contexto, errores, true));
    }

    private static OpcionesJwt Copia(string? clave = null, string? emisor = null, string? audiencia = null) =>
        new()
        {
            Clave = clave ?? Opciones.Clave,
            Emisor = emisor ?? Opciones.Emisor,
            Audiencia = audiencia ?? Opciones.Audiencia,
            VigenciaMinutos = Opciones.VigenciaMinutos
        };
}
