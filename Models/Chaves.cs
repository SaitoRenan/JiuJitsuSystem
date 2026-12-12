namespace ProvaCampJiu.Models;

public class Chave
{
    public string Lutas { get; set; }
    public Atleta Atletas { get; set; }
    public Categoria Categoria { get; set; }
    public Academia Academia { get; set; }

    public Chave()
    {
    }

    public Chave(string lutas, Atleta atletas, Categoria categoria, Academia academia)
    {
        Lutas = lutas;
        Atletas = atletas;
        Categoria = categoria;
        Academia = academia;
    }

    public override string ToString()
    {
        return
            $"{nameof(Lutas)}: {Lutas}, {nameof(Atletas)}: {Atletas}, {nameof(Categoria)}: {Categoria}, {nameof(Academia)}: {Academia}";
    }
}