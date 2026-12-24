using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Services;

/// <summary>
/// Decide o dia, o tatame, a vez e a hora prevista de cada luta.
/// Só faz conta: não usa banco nem tela, por isso é fácil de testar.
/// </summary>
public static class CronogramaService
{
    private const int Troca = 2; // minutos entre uma luta e a outra, para chamar os próximos

    public static void Montar(List<Luta> lutas, List<Categoria> categorias, List<Dia> dias)
    {
        dias = dias.OrderBy(d => d.Inicio).ToList();
        foreach (var dia in dias)
        {
            // Categoria sem dia escolhido fica no primeiro.
            var doDia = categorias.Where(c => (c.DiaId ?? dias[0].Id) == dia.Id).ToList();
            var relogios = Enumerable.Repeat(dia.Inicio, dia.Tatames).ToArray(); // a hora em que cada tatame fica livre
            var ordem = new int[dia.Tatames];

            Encaixar(doDia.Where(c => !c.Absoluto));
            // O absoluto espera todas as categorias de peso acabarem, porque são as mesmas pessoas.
            Array.Fill(relogios, relogios.Max());
            Encaixar(doDia.Where(c => c.Absoluto));

            void Encaixar(IEnumerable<Categoria> grupo)
            {
                // 1) Cada categoria fica inteira em um tatame: o que tiver menos minutos até agora.
                var filas = Enumerable.Range(0, dia.Tatames).Select(_ => new List<Luta>()).ToArray();
                foreach (var c in grupo)
                {
                    var daCategoria = lutas.Where(l => l.CategoriaId == c.Id && l.Metodo != "BYE").OrderByDescending(l => l.Fase).ThenBy(l => l.Posicao).ToList();
                    daCategoria.ForEach(l => l.Minutos = c.Minutos);
                    filas.MinBy(f => f.Sum(l => l.Minutos + Troca))!.AddRange(daCategoria);
                }

                // 2) Em cada tatame, a próxima é a primeira da fila em que os dois atletas já descansaram.
                for (var t = 0; t < dia.Tatames; t++)
                {
                    var marcadas = new List<Luta>();
                    while (filas[t].Count > 0)
                    {
                        var proxima = filas[t].FirstOrDefault(l => Pronta(l, marcadas) <= relogios[t]) ?? filas[t].MinBy(l => Pronta(l, marcadas))!;
                        filas[t].Remove(proxima);
                        marcadas.Add(proxima);

                        var pronta = Pronta(proxima, marcadas);
                        proxima.DiaId = dia.Id;
                        proxima.Tatame = t + 1;
                        proxima.Ordem = ++ordem[t];
                        proxima.Previsto = pronta > relogios[t] ? pronta : relogios[t];
                        relogios[t] = proxima.Previsto.Value.AddMinutes(proxima.Minutos + Troca);
                    }
                }
            }
        }
    }

    /// <summary>A partir de que hora a luta pode começar: as duas que levam até ela acabaram, mais um descanso do tamanho de uma luta.</summary>
    private static DateTime Pronta(Luta luta, List<Luta> marcadas)
    {
        // As lutas da fase anterior vêm antes na fila. Se alguma ainda não foi marcada, esta espera.
        var hora = DateTime.MinValue;
        foreach (var anterior in marcadas.Where(m => m.CategoriaId == luta.CategoriaId && m.Fase == luta.Fase * 2 && m.Posicao / 2 == luta.Posicao))
        {
            var descansou = anterior.Previsto!.Value.AddMinutes(anterior.Minutos * 2 + Troca);
            if (descansou > hora) hora = descansou;
        }
        return hora;
    }
}
