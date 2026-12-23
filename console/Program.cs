using ProvaCampJiu.Controll;
using ProvaCampJiu.GenericRepository;
using ProvaCampJiu.Models;
using ProvaCampJiu.Service;
using ProvaCampJiu.View;
using System.Linq;

namespace ProvaCampJiu
{
    class Program
    {
        static void Main(string[] args)
        {
            // Categorias 
            var categoria1 = new Categoria{ IdCategoria = 1,Nome = "Peso Galo", PesoMin = 0, PesoMax = 57.100};
            var categoria2 = new Categoria{ IdCategoria = 2,Nome = "Peso Pluma", PesoMin = 57.100, PesoMax = 64.100};
            var categoria3 = new Categoria{ IdCategoria = 3,Nome = "Peso Pena", PesoMin = 64.100, PesoMax = 70.100};
            var categoria4 = new Categoria{ IdCategoria = 4,Nome = "Peso Leve", PesoMin = 70.100, PesoMax = 76.100};
            var categoria5 = new Categoria{ IdCategoria = 5,Nome = "Peso Médio", PesoMin = 76.100, PesoMax = 82.100};
            var categoria6 = new Categoria{ IdCategoria = 6,Nome = "Peso Meio Pesado", PesoMin = 82.100, PesoMax = 88.100};
            var categoria7 = new Categoria{ IdCategoria = 7,Nome = "Peso Pesado", PesoMin = 88.100, PesoMax = 94.100};
            var categoria8 = new Categoria{ IdCategoria = 8,Nome = "Peso Super Pesado", PesoMin = 94.100, PesoMax = 300};
            //Academias
            var academia1 = new Academia { IdAcademia = 1, NomeAcademia = "Marcio Frank", ProfessorNome = "Breno" };
            var academia2 = new Academia { IdAcademia = 2, NomeAcademia = "Olímpio", ProfessorNome = "Chaise" };
            var academia3 = new Academia { IdAcademia = 3, NomeAcademia = "Legado", ProfessorNome = "CaraBão" };
            var academia4 = new Academia { IdAcademia = 4, NomeAcademia = "Integração", ProfessorNome = "Junior" };

// Marcio Frank

var atleta1 = new Atleta { Id = "AT001", Nome = "Lucas Andrade", Idade = 24, Peso = 72.5, Faixa = "Azul", Academia = academia1.NomeAcademia };
var atleta2 = new Atleta { Id = "AT002", Nome = "Pedro Henrique", Idade = 21, Peso = 68.0, Faixa = "Branca", Academia = academia1.NomeAcademia };
var atleta3 = new Atleta { Id = "AT003", Nome = "Rafael Costa", Idade = 28, Peso = 82.3, Faixa = "Roxa", Academia = academia1.NomeAcademia };
var atleta4 = new Atleta { Id = "AT004", Nome = "Gabriel Lima", Idade = 19, Peso = 65.5, Faixa = "Azul", Academia = academia1.NomeAcademia };
var atleta5 = new Atleta { Id = "AT005", Nome = "Bruno Almeida", Idade = 32, Peso = 90.0, Faixa = "Marrom", Academia = academia1.NomeAcademia };
var atleta6 = new Atleta { Id = "AT006", Nome = "Felipe Martins", Idade = 26, Peso = 76.8, Faixa = "Azul", Academia = academia1.NomeAcademia };
var atleta7 = new Atleta { Id = "AT007", Nome = "Matheus Rocha", Idade = 23, Peso = 70.2, Faixa = "Branca", Academia = academia1.NomeAcademia };
var atleta8 = new Atleta { Id = "AT008", Nome = "Diego Ferreira", Idade = 35, Peso = 95.4, Faixa = "Preta", Academia = academia1.NomeAcademia };
var atleta9 = new Atleta { Id = "AT009", Nome = "João Victor", Idade = 22, Peso = 73.6, Faixa = "Azul", Academia = academia1.NomeAcademia };
var atleta10 = new Atleta { Id = "AT010", Nome = "Thiago Ribeiro", Idade = 29, Peso = 84.0, Faixa = "Roxa", Academia = academia1.NomeAcademia };
var atleta11 = new Atleta { Id = "AT011", Nome = "Eduardo Santos", Idade = 27, Peso = 78.5, Faixa = "Marrom", Academia = academia1.NomeAcademia };
var atleta12 = new Atleta { Id = "AT012", Nome = "Gustavo Oliveira", Idade = 20, Peso = 67.3, Faixa = "Branca", Academia = academia1.NomeAcademia };


// Olímpio

var atleta13 = new Atleta { Id = "AT013", Nome = "André Carvalho", Idade = 25, Peso = 74.2, Faixa = "Azul", Academia = academia2.NomeAcademia };
var atleta14 = new Atleta { Id = "AT014", Nome = "Carlos Eduardo", Idade = 30, Peso = 88.5, Faixa = "Roxa", Academia = academia2.NomeAcademia };
var atleta15 = new Atleta { Id = "AT015", Nome = "Vinicius Souza", Idade = 22, Peso = 69.0, Faixa = "Branca", Academia = academia2.NomeAcademia };
var atleta16 = new Atleta { Id = "AT016", Nome = "Leonardo Barbosa", Idade = 34, Peso = 92.4, Faixa = "Marrom", Academia = academia2.NomeAcademia };
var atleta17 = new Atleta { Id = "AT017", Nome = "Rodrigo Pereira", Idade = 28, Peso = 81.7, Faixa = "Azul", Academia = academia2.NomeAcademia };
var atleta18 = new Atleta { Id = "AT018", Nome = "Henrique Dias", Idade = 19, Peso = 63.8, Faixa = "Branca", Academia = academia2.NomeAcademia };
var atleta19 = new Atleta { Id = "AT019", Nome = "Samuel Nascimento", Idade = 26, Peso = 77.2, Faixa = "Roxa", Academia = academia2.NomeAcademia };
var atleta20 = new Atleta { Id = "AT020", Nome = "Marcos Vinicius", Idade = 38, Peso = 99.5, Faixa = "Preta", Academia = academia2.NomeAcademia };
var atleta21 = new Atleta { Id = "AT021", Nome = "Daniel Castro", Idade = 24, Peso = 71.6, Faixa = "Azul", Academia = academia2.NomeAcademia };
var atleta22 = new Atleta { Id = "AT022", Nome = "Alexandre Gomes", Idade = 31, Peso = 86.3, Faixa = "Marrom", Academia = academia2.NomeAcademia };
var atleta23 = new Atleta { Id = "AT023", Nome = "Caio Monteiro", Idade = 21, Peso = 66.4, Faixa = "Branca", Academia = academia2.NomeAcademia };
var atleta24 = new Atleta { Id = "AT024", Nome = "Igor Fernandes", Idade = 27, Peso = 79.8, Faixa = "Roxa", Academia = academia2.NomeAcademia };


// Legado

var atleta25 = new Atleta { Id = "AT025", Nome = "Renan Moreira", Idade = 23, Peso = 72.0, Faixa = "Azul", Academia = academia3.NomeAcademia };
var atleta26 = new Atleta { Id = "AT026", Nome = "Wesley Rodrigues", Idade = 29, Peso = 85.6, Faixa = "Roxa", Academia = academia3.NomeAcademia };
var atleta27 = new Atleta { Id = "AT027", Nome = "Arthur Melo", Idade = 20, Peso = 64.5, Faixa = "Branca", Academia = academia3.NomeAcademia };
var atleta28 = new Atleta { Id = "AT028", Nome = "Fernando Batista", Idade = 36, Peso = 93.2, Faixa = "Preta", Academia = academia3.NomeAcademia };
var atleta29 = new Atleta { Id = "AT029", Nome = "Ricardo Teixeira", Idade = 33, Peso = 89.7, Faixa = "Marrom", Academia = academia3.NomeAcademia };
var atleta30 = new Atleta { Id = "AT030", Nome = "Murilo Azevedo", Idade = 25, Peso = 75.3, Faixa = "Azul", Academia = academia3.NomeAcademia };
var atleta31 = new Atleta { Id = "AT031", Nome = "Davi Cardoso", Idade = 18, Peso = 61.8, Faixa = "Branca", Academia = academia3.NomeAcademia };
var atleta32 = new Atleta { Id = "AT032", Nome = "Jorge Henrique", Idade = 30, Peso = 83.5, Faixa = "Roxa", Academia = academia3.NomeAcademia };
var atleta33 = new Atleta { Id = "AT033", Nome = "Paulo Roberto", Idade = 40, Peso = 101.0, Faixa = "Preta", Academia = academia3.NomeAcademia };
var atleta34 = new Atleta { Id = "AT034", Nome = "Nathan Oliveira", Idade = 22, Peso = 69.5, Faixa = "Azul", Academia = academia3.NomeAcademia };
var atleta35 = new Atleta { Id = "AT035", Nome = "Cristiano Mendes", Idade = 34, Peso = 91.4, Faixa = "Marrom", Academia = academia3.NomeAcademia };
var atleta36 = new Atleta { Id = "AT036", Nome = "Luan Correia", Idade = 24, Peso = 73.7, Faixa = "Branca", Academia = academia3.NomeAcademia };


// Integração

var atleta37 = new Atleta { Id = "AT037", Nome = "José Augusto", Idade = 27, Peso = 80.5, Faixa = "Azul", Academia = academia4.NomeAcademia };
var atleta38 = new Atleta { Id = "AT038", Nome = "Vitor Hugo", Idade = 21, Peso = 67.2, Faixa = "Branca", Academia = academia4.NomeAcademia };
var atleta39 = new Atleta { Id = "AT039", Nome = "Márcio Silva", Idade = 32, Peso = 88.8, Faixa = "Marrom", Academia = academia4.NomeAcademia };
var atleta40 = new Atleta { Id = "AT040", Nome = "Alan Ribeiro", Idade = 26, Peso = 76.4, Faixa = "Roxa", Academia = academia4.NomeAcademia };
var atleta41 = new Atleta { Id = "AT041", Nome = "Patrick Almeida", Idade = 23, Peso = 71.9, Faixa = "Azul", Academia = academia4.NomeAcademia };
var atleta42 = new Atleta { Id = "AT042", Nome = "Roberto Carlos", Idade = 42, Peso = 103.5, Faixa = "Preta", Academia = academia4.NomeAcademia };
var atleta43 = new Atleta { Id = "AT043", Nome = "Enzo Gabriel", Idade = 19, Peso = 62.7, Faixa = "Branca", Academia = academia4.NomeAcademia };
var atleta44 = new Atleta { Id = "AT044", Nome = "César Augusto", Idade = 31, Peso = 86.2, Faixa = "Roxa", Academia = academia4.NomeAcademia };
var atleta45 = new Atleta { Id = "AT045", Nome = "Emanuel Lopes", Idade = 28, Peso = 82.0, Faixa = "Marrom", Academia = academia4.NomeAcademia };
var atleta46 = new Atleta { Id = "AT046", Nome = "Jonathan Freitas", Idade = 24, Peso = 74.6, Faixa = "Azul", Academia = academia4.NomeAcademia };
var atleta47 = new Atleta { Id = "AT047", Nome = "William Nunes", Idade = 20, Peso = 68.3, Faixa = "Branca", Academia = academia4.NomeAcademia };
var atleta48 = new Atleta { Id = "AT048", Nome = "Douglas Araújo", Idade = 35, Peso = 94.7, Faixa = "Preta", Academia = academia4.NomeAcademia };

//Lists para o foreach
            
List<Atleta> atletas = new List<Atleta>
{
    atleta1, atleta2, atleta3, atleta4, atleta5, atleta6, atleta7, atleta8, atleta9, atleta10, atleta11, atleta12, atleta13, atleta14, atleta15, atleta16, atleta17, atleta18, atleta19, atleta20, 
    atleta21, atleta22, atleta23, atleta24, atleta25, atleta26, atleta27, atleta28, atleta29, atleta30, atleta31, atleta32, atleta33, atleta34, atleta35, atleta36, atleta37, atleta38, atleta39, 
    atleta40, atleta41, atleta42, atleta43, atleta44, atleta45, atleta46, atleta47, atleta48
};
List<Academia> academias = new List<Academia>
{
        academia1, academia2, academia3, academia4
};
List<Categoria> categorias = new List<Categoria>
{
   categoria1, categoria2, categoria3, categoria4, categoria5, categoria6, categoria7, categoria8
};

var ctrlAcademia = new GenericController<Academia>(new GenericRepository<Academia>(), new GenericView<Academia>(), new GenericService<Academia>());
var ctrlAtleta = new GenericController<Atleta>( new GenericRepository<Atleta>(), new GenericView<Atleta>(), new GenericService<Atleta>());
var ctrlCategoria = new GenericController<Categoria>(new GenericRepository<Categoria>(), new GenericView<Categoria>(), new GenericService<Categoria>());
var ctrlChaveamento = new GenericController<Chave>(new GenericRepository<Chave>(), new GenericView<Chave>(), new GenericService<Chave>());
//Categorias

foreach (var atleta in atletas)
{
    if (atleta.Peso >= 0 && atleta.Peso <= 57.100)
    {
        atleta.Categoria = categoria1;
    }
    else if (atleta.Peso > 57.100 && atleta.Peso <= 64.100)
    {
        atleta.Categoria = categoria2;
    }
    else if (atleta.Peso > 64.100 && atleta.Peso <= 70.100)
    {
        atleta.Categoria = categoria3;
    }
    else if (atleta.Peso > 70.100 && atleta.Peso <= 76.100)
    {
        atleta.Categoria = categoria4;
    }
    else if (atleta.Peso > 76.100 && atleta.Peso <= 82.100)
    {
        atleta.Categoria = categoria5;
    }
    else if (atleta.Peso > 82.100 && atleta.Peso <= 88.100)
    {
        atleta.Categoria = categoria6;
    }
    else if (atleta.Peso > 88.100 && atleta.Peso <= 94.100)
    {
        atleta.Categoria = categoria7;
    }
    else if (atleta.Peso > 94.100 && atleta.Peso <= 300)
    {
        atleta.Categoria = categoria8;
    }
}

//Chaveamento 
         var lutasGeradas = new List<(
    int Numero,
    Categoria Categoria,
    string Faixa,
    Atleta Atleta1,
    Atleta Atleta2)>();

var classificadosPorBye = new List<Atleta>();
int numeroLuta = 1;

var categoriasOrdenadas = categorias
    .OrderBy(categoria => categoria.IdCategoria)
    .ToList();

for (int c = 0; c < categoriasOrdenadas.Count; c++)
{
    var categoriaAtual = categoriasOrdenadas[c];

    var gruposPorFaixa = atletas
        .Where(atleta =>
            atleta.Categoria != null &&
            atleta.Categoria.IdCategoria == categoriaAtual.IdCategoria)
        .GroupBy(atleta => atleta.Faixa)
        .ToList();

    Console.WriteLine(
        $"\nCategoria {categoriaAtual.IdCategoria}: {categoriaAtual.Nome}");

    if (gruposPorFaixa.Count == 0)
    {
        Console.WriteLine("Nenhum atleta inscrito.");
        continue;
    }

    for (int f = 0; f < gruposPorFaixa.Count; f++)
    {
        string faixaAtual = gruposPorFaixa[f].Key;

        var atletasDaFaixa = gruposPorFaixa[f]
            .OrderBy(atleta => atleta.Id)
            .ToList();

        Console.WriteLine($"\nFaixa: {faixaAtual}");

        int tamanhoChave = 2;

        while (tamanhoChave < atletasDaFaixa.Count)
            tamanhoChave *= 2;

        int quantidadeByes = tamanhoChave - atletasDaFaixa.Count;

        // Primeiro: verifica e trata os byes.
        if (quantidadeByes > 0)
        {
            for (int b = 0; b < quantidadeByes; b++)
            {
                var atletaBye = atletasDaFaixa[b];
                classificadosPorBye.Add(atletaBye);

                Console.WriteLine(
                    $"BYE: {atletaBye.Id} - {atletaBye.Nome}" +
                    $" | Faixa: {faixaAtual}" +
                    $" | Categoria: {categoriaAtual.Nome}" +
                    " | Avança sem lutar.");
            }
        }

        // Depois: monta as lutas com os atletas restantes.
        for (int i = quantidadeByes; i < atletasDaFaixa.Count; i += 2)
        {
            var atletaA = atletasDaFaixa[i];
            var atletaB = atletasDaFaixa[i + 1];

            lutasGeradas.Add((
                numeroLuta,
                categoriaAtual,
                faixaAtual,
                atletaA,
                atletaB));

            Console.WriteLine(
                $"\nLuta {numeroLuta}" +
                $" | Categoria: {categoriaAtual.Nome}" +
                $" | Faixa: {faixaAtual}");

            Console.WriteLine(
                $"{atletaA.Id} - {atletaA.Nome} ({atletaA.Academia})" +
                $" X {atletaB.Id} - {atletaB.Nome} ({atletaB.Academia})");

            numeroLuta++;
        }
    }
}
            //Genérico
            
            Console.WriteLine("CAMPEONATO DE JIU-JITSU");
            
            foreach (var academia in academias)
            {
             ctrlAcademia.Cadastrar(academia);    
            }
            
            ctrlAcademia.Processar( titulo: "Lista de Academias", arquivoCsv: "academias.csv", cabecalhoCsv: "IdAcademia;NomeAcademia;ProfessorNome", regraConversao: a => $"{a.IdAcademia};{a.NomeAcademia};{a.ProfessorNome}");
            

            foreach (var atleta in atletas)
            {
                ctrlAtleta.Cadastrar(atleta);
            }
            ctrlAtleta.Processar(titulo: "Lista de Atletas", arquivoCsv: "atletas.csv", cabecalhoCsv: "Id;Nome;Idade;Peso;Faixa;Academia", regraConversao: a => $"{a.Id};{a.Nome};{a.Idade};{a.Peso};{a.Faixa};{a.Academia}");
            

            foreach (var categoria in categorias)
            {
                ctrlCategoria.Cadastrar(categoria);
            }
            ctrlCategoria.Processar(titulo: "Lista de Categorias", arquivoCsv: "categorias.csv", cabecalhoCsv: "IdCategoria;Nome;PesoMin;PesoMax", regraConversao: c => $"{c.IdCategoria};{c.Nome};{c.PesoMin};{c.PesoMax}");
            Console.WriteLine("Arquivos CSV gerados com sucesso.");
        }
    }
}