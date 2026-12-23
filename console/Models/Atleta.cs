namespace ProvaCampJiu.Models;

public class Atleta 
{
    public string Id { get; set; }
    public string Nome { get; set; }
    public int Idade { get; set; }
    public double Peso { get; set; }
    public string Faixa { get; set; }
    public string Academia { get; set; }
    public Categoria Categoria { get; set; }
    public Chave Chave { get; set; }

    public Atleta(string id, string nome, int idade, double peso, string faixa, string academia, Categoria categoria)
    {
        Id = id;
        Nome = nome;
        Idade = idade;
        Peso = peso;
        Faixa = faixa;
        Academia = academia;
        Categoria = categoria;
    }

    public Atleta(string id, string nome, int idade, double peso, string faixa, string academia, Categoria categoria, Chave chave)
    {
        Id = id;
        Nome = nome;
        Idade = idade;
        Peso = peso;
        Faixa = faixa;
        Academia = academia;
        Categoria = categoria;
        Chave = chave;
    }

    public Atleta()
    {
    }

    public override string ToString()
    {
        return
            $"{nameof(Id)}: {Id}, {nameof(Nome)}: {Nome}, {nameof(Idade)}: {Idade}, {nameof(Peso)}: {Peso}, {nameof(Faixa)}: {Faixa}, {nameof(Academia)}: {Academia}, {nameof(Categoria)}: {Categoria}, {nameof(Chave)}: {Chave}";
    }
}

