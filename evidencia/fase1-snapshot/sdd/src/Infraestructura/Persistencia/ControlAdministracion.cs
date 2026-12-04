namespace Infraestructura.Persistencia;

public class ControlAdministracion
{
    public int Id { get; init; } = 1;

    public int Version { get; private set; }

    public void Tocar() => Version++;
}
