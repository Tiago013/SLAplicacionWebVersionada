using AplicacionWebVersionada.Infraestructura;

namespace AplicacionWebVersionada.Tests.Unitarias;

public class VersionAplicacionTests
{
    [Fact]
    public void Actual_EsSemVerSinMetadatosDeCompilacion()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$", VersionAplicacion.Actual);
    }

    [Fact]
    public void Actual_CoincideConLaVersionDelEnsamblado()
    {
        var version = typeof(VersionAplicacion).Assembly.GetName().Version!;

        Assert.StartsWith($"{version.Major}.{version.Minor}.{version.Build}", VersionAplicacion.Actual, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_EnsambladoNulo_LanzaExcepcion()
    {
        Assert.Throws<ArgumentNullException>(() => VersionAplicacion.Leer(null!));
    }
}
