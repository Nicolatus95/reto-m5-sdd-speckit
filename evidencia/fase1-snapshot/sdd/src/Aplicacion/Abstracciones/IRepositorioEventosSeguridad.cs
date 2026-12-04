using Dominio.Entidades;

namespace Aplicacion.Abstracciones;

public interface IRepositorioEventosSeguridad
{
    Task AgregarAsync(EventoSeguridad evento);
}
