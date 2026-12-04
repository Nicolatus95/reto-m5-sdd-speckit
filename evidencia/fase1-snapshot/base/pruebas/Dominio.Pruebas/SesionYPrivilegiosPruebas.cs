using Seguridad.Dominio.Entidades;
using Seguridad.Dominio.Excepciones;
using Seguridad.Dominio.Reglas;

namespace Seguridad.Dominio.Pruebas;

public class SesionPruebas
{
    private static readonly DateTimeOffset Ahora = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Esta_vigente_hasta_que_expira()
    {
        var sesion = Sesion.Iniciar(Guid.NewGuid(), Ahora, TimeSpan.FromMinutes(30));

        Assert.True(sesion.EstaVigente(Ahora.AddMinutes(29)));
        Assert.False(sesion.EstaVigente(Ahora.AddMinutes(30)));
    }

    [Fact]
    public void Una_sesion_revocada_deja_de_estar_vigente_y_conserva_la_primera_fecha()
    {
        var sesion = Sesion.Iniciar(Guid.NewGuid(), Ahora, TimeSpan.FromMinutes(30));

        sesion.Revocar(Ahora.AddMinutes(1));
        sesion.Revocar(Ahora.AddMinutes(5));

        Assert.False(sesion.EstaVigente(Ahora.AddMinutes(2)));
        Assert.Equal(Ahora.AddMinutes(1), sesion.RevocadaEn);
    }
}

public class ReglasDePrivilegiosPruebas
{
    private static readonly IReadOnlySet<OpcionMenu> Reportes = new HashSet<OpcionMenu> { OpcionMenu.Reportes };

    [Fact]
    public void Permite_otorgar_un_subconjunto_de_los_propios()
    {
        ReglasDePrivilegios.ValidarOtorgamiento(Reportes, [OpcionMenu.Reportes]);
        ReglasDePrivilegios.ValidarOtorgamiento(Reportes, []);
    }

    [Fact]
    public void Impide_otorgar_opciones_que_no_se_poseen()
    {
        Assert.Throws<ExcepcionOperacionNoPermitida>(
            () => ReglasDePrivilegios.ValidarOtorgamiento(Reportes, [OpcionMenu.Reportes, OpcionMenu.SeguridadRoles]));
    }

    [Fact]
    public void Impide_gestionar_a_quien_tiene_mas_permisos()
    {
        var objetivo = new HashSet<OpcionMenu> { OpcionMenu.Reportes, OpcionMenu.Catalogos };

        Assert.Throws<ExcepcionOperacionNoPermitida>(() => ReglasDePrivilegios.ValidarGestion(Reportes, objetivo));
        ReglasDePrivilegios.ValidarGestion(objetivo, Reportes);
    }
}
