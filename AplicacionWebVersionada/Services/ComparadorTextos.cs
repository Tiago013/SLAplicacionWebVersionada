namespace AplicacionWebVersionada.Services;

/// <summary>Tipo de una línea en una comparación.</summary>
public enum TipoLinea
{
    /// <summary>La línea está en ambas versiones.</summary>
    Igual,

    /// <summary>La línea solo está en la versión nueva.</summary>
    Agregada,

    /// <summary>La línea solo está en la versión anterior.</summary>
    Eliminada,
}

/// <summary>
/// Una línea del resultado de una comparación.
/// </summary>
/// <param name="Tipo">Si la línea se mantiene, se agregó o se eliminó.</param>
/// <param name="Texto">Texto de la línea.</param>
/// <param name="NumeroAnterior">Número de línea en la versión anterior, si existe en ella.</param>
/// <param name="NumeroNuevo">Número de línea en la versión nueva, si existe en ella.</param>
public sealed record LineaDiferencia(TipoLinea Tipo, string Texto, int? NumeroAnterior, int? NumeroNuevo);

/// <summary>
/// Compara dos textos línea a línea, al estilo de <c>git diff</c>.
/// </summary>
public interface IComparadorTextos
{
    /// <summary>Calcula las diferencias entre dos textos.</summary>
    /// <param name="anterior">Texto de la versión anterior.</param>
    /// <param name="nuevo">Texto de la versión nueva.</param>
    /// <returns>Las líneas de ambos textos en orden, marcadas como iguales, agregadas o eliminadas.</returns>
    IReadOnlyList<LineaDiferencia> Comparar(string anterior, string nuevo);
}

/// <summary>
/// Implementación de <see cref="IComparadorTextos"/> basada en la subsecuencia común más larga (LCS).
/// Coste O(n·m) en tiempo y memoria, suficiente para documentos de texto de tamaño normal.
/// </summary>
public sealed class ComparadorTextos : IComparadorTextos
{
    /// <inheritdoc />
    public IReadOnlyList<LineaDiferencia> Comparar(string anterior, string nuevo)
    {
        ArgumentNullException.ThrowIfNull(anterior);
        ArgumentNullException.ThrowIfNull(nuevo);

        var a = DividirLineas(anterior);
        var b = DividirLineas(nuevo);

        // lcs[i, j] = longitud de la subsecuencia común más larga de a[i..] y b[j..].
        var lcs = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                lcs[i, j] = a[i] == b[j]
                    ? lcs[i + 1, j + 1] + 1
                    : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        var resultado = new List<LineaDiferencia>(a.Length + b.Length);
        int x = 0, y = 0;
        while (x < a.Length && y < b.Length)
        {
            if (a[x] == b[y])
            {
                resultado.Add(new LineaDiferencia(TipoLinea.Igual, a[x], x + 1, y + 1));
                x++;
                y++;
            }
            else if (lcs[x + 1, y] >= lcs[x, y + 1])
            {
                resultado.Add(new LineaDiferencia(TipoLinea.Eliminada, a[x], x + 1, null));
                x++;
            }
            else
            {
                resultado.Add(new LineaDiferencia(TipoLinea.Agregada, b[y], null, y + 1));
                y++;
            }
        }

        for (; x < a.Length; x++)
        {
            resultado.Add(new LineaDiferencia(TipoLinea.Eliminada, a[x], x + 1, null));
        }

        for (; y < b.Length; y++)
        {
            resultado.Add(new LineaDiferencia(TipoLinea.Agregada, b[y], null, y + 1));
        }

        return resultado;
    }

    private static string[] DividirLineas(string texto) =>
        texto.Length == 0 ? [] : texto.ReplaceLineEndings("\n").Split('\n');
}
