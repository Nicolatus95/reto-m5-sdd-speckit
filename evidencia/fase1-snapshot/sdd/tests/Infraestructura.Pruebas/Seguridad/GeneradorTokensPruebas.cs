using Infraestructura.Seguridad;

namespace Infraestructura.Pruebas.Seguridad;

public class GeneradorTokensPruebas
{
    private readonly GeneradorTokens _generador = new();

    [Fact]
    public void Genera_tokens_unicos_de_256_bits_en_base64url()
    {
        var tokens = Enumerable.Range(0, 50).Select(_ => _generador.Generar().Token).ToList();

        Assert.Equal(50, tokens.Distinct().Count());
        Assert.All(tokens, t =>
        {
            Assert.Equal(43, t.Length);
            Assert.Matches("^[A-Za-z0-9_-]+$", t);
        });
    }

    [Fact]
    public void El_hash_es_determinista_y_no_revela_el_token()
    {
        var (token, hash) = _generador.Generar();

        Assert.Equal(hash, _generador.Hashear(token));
        Assert.NotEqual(token, hash);
        Assert.Equal(64, hash.Length);
        Assert.NotEqual(hash, _generador.Hashear(token + "x"));
    }
}
