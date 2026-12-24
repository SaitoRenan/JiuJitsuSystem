using System.Text;

namespace JiuJitsuSystem.Services;

/// <summary>Monta um arquivo que o Excel abre. A mesma ideia do GenericService da versão de console.</summary>
public static class Planilha
{
    public static byte[] Montar(string[] titulos, IEnumerable<object?[]> linhas)
    {
        var texto = string.Join("\r\n", linhas.Prepend(titulos).Select(l => string.Join(';', l.Select(Celula))));
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(texto)]; // o começo avisa o Excel que tem acento
    }

    // Protege o ponto e vírgula, as aspas e textos que o Excel leria como fórmula.
    private static string Celula(object? valor)
    {
        var t = valor is decimal d ? d.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) : valor?.ToString() ?? "";
        if (t.Length > 0 && "=+-@\t\r".Contains(t[0])) t = "'" + t;
        return t.IndexOfAny([';', '"', '\n']) >= 0 ? $"\"{t.Replace("\"", "\"\"")}\"" : t;
    }
}
