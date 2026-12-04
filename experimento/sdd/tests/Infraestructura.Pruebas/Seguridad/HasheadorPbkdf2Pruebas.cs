using Infraestructura.Seguridad;

namespace Infraestructura.Pruebas.Seguridad;

public class HasheadorPbkdf2Pruebas
{
    private readonly HasheadorPbkdf2 _hasheador = new(1000);

    [Fact]
    public void Verifica_la_contrasena_correcta_y_rechaza_la_incorrecta()
    {
        var hash = _hasheador.Hashear("Zx9!kQm2#Lp7");

        Assert.True(_hasheador.Verificar(hash, "Zx9!kQm2#Lp7"));
        Assert.False(_hasheador.Verificar(hash, "Zx9!kQm2#Lp8"));
    }

    [Fact]
    public void La_misma_contrasena_produce_hashes_distintos_por_la_sal()
    {
        Assert.NotEqual(_hasheador.Hashear("Zx9!kQm2#Lp7"), _hasheador.Hashear("Zx9!kQm2#Lp7"));
    }

    [Fact]
    public void Usa_el_formato_versionado_sin_la_contrasena_en_claro()
    {
        var hash = _hasheador.Hashear("Zx9!kQm2#Lp7");
        var partes = hash.Split('.');

        Assert.Equal(4, partes.Length);
        Assert.Equal("v1", partes[0]);
        Assert.Equal("1000", partes[1]);
        Assert.Equal(16, Convert.FromBase64String(partes[2]).Length);
        Assert.Equal(32, Convert.FromBase64String(partes[3]).Length);
        Assert.DoesNotContain("Zx9!kQm2#Lp7", hash, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("basura")]
    [InlineData("v1.abc.AAAA.AAAA")]
    [InlineData("v2.1000.AAAA.AAAA")]
    [InlineData("v1.1000.no-es-base64.AAAA")]
    public void Un_hash_con_formato_invalido_no_verifica_ni_lanza(string hash)
    {
        Assert.False(_hasheador.Verificar(hash, "Zx9!kQm2#Lp7"));
        Assert.True(_hasheador.NecesitaRehash(hash));
    }

    [Fact]
    public void Pide_rehash_si_las_iteraciones_son_menores_a_las_configuradas()
    {
        var viejo = new HasheadorPbkdf2(500).Hashear("Zx9!kQm2#Lp7");

        Assert.True(_hasheador.NecesitaRehash(viejo));
        Assert.True(_hasheador.Verificar(viejo, "Zx9!kQm2#Lp7"));
        Assert.False(_hasheador.NecesitaRehash(_hasheador.Hashear("Zx9!kQm2#Lp7")));
    }

    [Fact]
    public void El_hash_ficticio_es_valido_pero_no_verifica_contrasenas_comunes()
    {
        Assert.False(_hasheador.NecesitaRehash(_hasheador.HashFicticio));
        Assert.False(_hasheador.Verificar(_hasheador.HashFicticio, "Zx9!kQm2#Lp7"));
    }
}
