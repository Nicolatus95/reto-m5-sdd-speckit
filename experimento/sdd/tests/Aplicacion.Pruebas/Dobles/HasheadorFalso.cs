using Aplicacion.Abstracciones;

namespace Aplicacion.Pruebas.Dobles;

public class HasheadorFalso : IHasheadorContrasena
{
    public const string PrefijoViejo = "hash-viejo:";

    public int Verificaciones { get; private set; }

    public string HashFicticio => "hash:__ficticio__";

    public string Hashear(string contrasena) => "hash:" + contrasena;

    public bool Verificar(string hash, string contrasena)
    {
        Verificaciones++;
        return hash == "hash:" + contrasena || hash == PrefijoViejo + contrasena;
    }

    public bool NecesitaRehash(string hash) => hash.StartsWith(PrefijoViejo, StringComparison.Ordinal);
}
