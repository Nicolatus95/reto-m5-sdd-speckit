using System.Collections;
using System.Reflection;

namespace Aplicacion.Pruebas.Dobles;

/// <summary>Copia del estado de las entidades del almacén para poder revertirlo (transacción o reintento).</summary>
public sealed class InstantaneaAlmacen
{
    private readonly List<(IList Lista, List<object?> Elementos)> _listas = [];
    private readonly List<(object Objeto, FieldInfo Campo, object? Valor)> _campos = [];

    private InstantaneaAlmacen()
    {
    }

    public static InstantaneaAlmacen Tomar(AlmacenEnMemoria almacen)
    {
        var instantanea = new InstantaneaAlmacen();
        foreach (var lista in new IList[] { almacen.Usuarios, almacen.Roles, almacen.Sesiones, almacen.Eventos })
        {
            instantanea.CapturarLista(lista);
            foreach (var entidad in lista.Cast<object>())
            {
                instantanea.CapturarCampos(entidad);
            }
        }

        return instantanea;
    }

    public void Restaurar()
    {
        foreach (var (lista, elementos) in _listas)
        {
            lista.Clear();
            foreach (var elemento in elementos)
            {
                lista.Add(elemento);
            }
        }

        foreach (var (objeto, campo, valor) in _campos)
        {
            campo.SetValue(objeto, valor);
        }
    }

    private void CapturarLista(IList lista) => _listas.Add((lista, lista.Cast<object?>().ToList()));

    private void CapturarCampos(object entidad)
    {
        foreach (var campo in entidad.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
        {
            var valor = campo.GetValue(entidad);
            _campos.Add((entidad, campo, valor));
            if (valor is IList hijos)
            {
                CapturarLista(hijos);
            }
        }
    }
}
