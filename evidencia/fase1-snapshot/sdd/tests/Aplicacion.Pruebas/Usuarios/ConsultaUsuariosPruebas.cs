using System.Reflection;
using Aplicacion.Comun;
using Aplicacion.Pruebas.Dobles;
using Aplicacion.Usuarios;
using Dominio.Constantes;

namespace Aplicacion.Pruebas.Usuarios;

public class ConsultaUsuariosPruebas
{
    private readonly EscenarioPrueba _e = new();

    [Fact]
    public async Task Consulta_un_usuario_con_estado_y_roles()
    {
        var rol = _e.CrearRol("Consulta", OpcionesMenu.Reportes);
        var usuario = _e.CrearUsuario("carlos", activo: false, roles: rol);

        var resultado = await new ConsultarUsuario(_e.Usuarios, _e.Reloj).EjecutarAsync(usuario.Id);

        Assert.True(resultado.EsExitoso);
        Assert.False(resultado.Valor.Activo);
        Assert.Equal("carlos", resultado.Valor.NombreUsuario);
        Assert.Equal("Consulta", Assert.Single(resultado.Valor.Roles).Nombre);
    }

    [Fact]
    public async Task Informa_si_el_usuario_esta_bloqueado()
    {
        var usuario = _e.CrearUsuario("carlos");
        for (var i = 0; i < 5; i++)
        {
            usuario.RegistrarIntentoFallido(_e.PoliticaBloqueo, _e.Ahora);
        }

        var resultado = await new ConsultarUsuario(_e.Usuarios, _e.Reloj).EjecutarAsync(usuario.Id);
        _e.Reloj.Advance(TimeSpan.FromMinutes(16));
        var despues = await new ConsultarUsuario(_e.Usuarios, _e.Reloj).EjecutarAsync(usuario.Id);

        Assert.True(resultado.Valor.Bloqueado);
        Assert.False(despues.Valor.Bloqueado);
    }

    [Fact]
    public async Task Un_usuario_inexistente_devuelve_no_encontrado()
    {
        var resultado = await new ConsultarUsuario(_e.Usuarios, _e.Reloj).EjecutarAsync(Guid.NewGuid());

        Assert.Equal(TipoError.NoEncontrado, resultado.Error!.Tipo);
    }

    [Fact]
    public async Task Lista_paginado_y_ordenado_por_nombre()
    {
        foreach (var nombre in new[] { "delta", "alfa", "charlie", "bravo", "eco" })
        {
            _e.CrearUsuario(nombre);
        }

        var resultado = await new ListarUsuarios(_e.Usuarios, _e.Reloj).EjecutarAsync(2, 2);

        Assert.Equal(5, resultado.Valor.Total);
        Assert.Equal(["charlie", "delta"], resultado.Valor.Elementos.Select(u => u.NombreUsuario));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 101)]
    public async Task Rechaza_parametros_de_pagina_fuera_de_rango(int pagina, int tamano)
    {
        var resultado = await new ListarUsuarios(_e.Usuarios, _e.Reloj).EjecutarAsync(pagina, tamano);

        Assert.Equal(TipoError.Validacion, resultado.Error!.Tipo);
    }

    [Fact]
    public void El_dto_no_tiene_ninguna_propiedad_de_contrasena_ni_de_hash()
    {
        var propiedades = typeof(UsuarioDto).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        Assert.DoesNotContain(propiedades, p => p.Name.Contains("Hash", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propiedades, p => p.Name.Contains("Clave", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            propiedades,
            p => p.Name.Contains("Contrasena", StringComparison.OrdinalIgnoreCase) && p.PropertyType != typeof(bool));
    }
}
