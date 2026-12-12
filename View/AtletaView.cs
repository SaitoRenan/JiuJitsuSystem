using ProvaCampJiu.Models;

namespace ProvaCampJiu.View;

public class AtletaView
{
    public Atleta LerAtleta()
    {
        Console.Write("Nome: ");
        string nome = Console.ReadLine();

        Console.Write("Idade: ");
        int idade = int.Parse(Console.ReadLine());

        Console.Write("Faixa: ");
        string faixa = Console.ReadLine();

        return new Atleta
        {
            Nome = nome,
            Idade = idade,
            Faixa = faixa
        };
    }
}