using AplicacionWebVersionada.Services;

namespace AplicacionWebVersionada.Tests.Unitarias;

public class ComparadorTextosTests
{
    private readonly ComparadorTextos _comparador = new();

    [Fact]
    public void TextosIguales_TodasLasLineasSonIguales()
    {
        var lineas = _comparador.Comparar("uno\ndos\ntres", "uno\ndos\ntres");

        Assert.All(lineas, l => Assert.Equal(TipoLinea.Igual, l.Tipo));
        Assert.Equal([1, 2, 3], lineas.Select(l => l.NumeroNuevo ?? 0));
    }

    [Fact]
    public void DosTextosVacios_NoHayLineas()
    {
        Assert.Empty(_comparador.Comparar(string.Empty, string.Empty));
    }

    [Fact]
    public void DesdeTextoVacio_TodasLasLineasSonAgregadas()
    {
        var lineas = _comparador.Comparar(string.Empty, "a\nb");

        Assert.Equal(
            [new LineaDiferencia(TipoLinea.Agregada, "a", null, 1), new LineaDiferencia(TipoLinea.Agregada, "b", null, 2)],
            lineas);
    }

    [Fact]
    public void HastaTextoVacio_TodasLasLineasSonEliminadas()
    {
        var lineas = _comparador.Comparar("a\nb", string.Empty);

        Assert.Equal(
            [new LineaDiferencia(TipoLinea.Eliminada, "a", 1, null), new LineaDiferencia(TipoLinea.Eliminada, "b", 2, null)],
            lineas);
    }

    [Fact]
    public void LineaCambiadaEnMedio_SeMarcaComoEliminadaYAgregada()
    {
        var lineas = _comparador.Comparar("uno\ndos\ntres", "uno\nDOS\ntres");

        Assert.Equal(
            [
                new LineaDiferencia(TipoLinea.Igual, "uno", 1, 1),
                new LineaDiferencia(TipoLinea.Eliminada, "dos", 2, null),
                new LineaDiferencia(TipoLinea.Agregada, "DOS", null, 2),
                new LineaDiferencia(TipoLinea.Igual, "tres", 3, 3),
            ],
            lineas);
    }

    [Fact]
    public void LineasInsertadasYBorradas_ConservanLaNumeracionDeCadaVersion()
    {
        var lineas = _comparador.Comparar("a\nb\nc\nd", "a\nc\nx\nd\ne");

        Assert.Equal(
            [
                new LineaDiferencia(TipoLinea.Igual, "a", 1, 1),
                new LineaDiferencia(TipoLinea.Eliminada, "b", 2, null),
                new LineaDiferencia(TipoLinea.Igual, "c", 3, 2),
                new LineaDiferencia(TipoLinea.Agregada, "x", null, 3),
                new LineaDiferencia(TipoLinea.Igual, "d", 4, 4),
                new LineaDiferencia(TipoLinea.Agregada, "e", null, 5),
            ],
            lineas);
    }

    [Fact]
    public void FinesDeLineaDistintos_NoCuentanComoCambio()
    {
        var lineas = _comparador.Comparar("uno\r\ndos", "uno\ndos");

        Assert.All(lineas, l => Assert.Equal(TipoLinea.Igual, l.Tipo));
    }

    [Fact]
    public void ElResultadoReconstruyeAmbosTextos()
    {
        const string anterior = "título\n\nintro\npunto 1\npunto 2\ncierre";
        const string nuevo = "título\nintro corregida\npunto 1\npunto 3\npunto 2\ncierre\nfirma";

        var lineas = _comparador.Comparar(anterior, nuevo);

        var reconstruidoAnterior = string.Join('\n', lineas.Where(l => l.Tipo != TipoLinea.Agregada).Select(l => l.Texto));
        var reconstruidoNuevo = string.Join('\n', lineas.Where(l => l.Tipo != TipoLinea.Eliminada).Select(l => l.Texto));
        Assert.Equal(anterior, reconstruidoAnterior);
        Assert.Equal(nuevo, reconstruidoNuevo);
    }

    [Fact]
    public void ArgumentoNulo_LanzaExcepcion()
    {
        Assert.Throws<ArgumentNullException>(() => _comparador.Comparar(null!, "a"));
        Assert.Throws<ArgumentNullException>(() => _comparador.Comparar("a", null!));
    }
}
