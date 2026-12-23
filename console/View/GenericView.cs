namespace ProvaCampJiu.View;

public class GenericView<T>
{
    public void Mostrar(string titulo, List<T> itens)
    {
        Console.WriteLine($"\n {titulo.ToUpper()} (Modo Genérico)");
        foreach (var item in itens)
        {
            Console.WriteLine(item.ToString());
        }
    }
    public void MostrarMensagem(string mensagem)
    {
        Console.WriteLine(mensagem);
    }
}