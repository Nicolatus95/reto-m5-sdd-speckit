namespace Aplicacion.Abstracciones;

public interface IHasheadorContrasena
{
    string HashFicticio { get; }

    string Hashear(string contrasena);

    bool Verificar(string hash, string contrasena);

    bool NecesitaRehash(string hash);
}
