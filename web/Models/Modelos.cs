using System.Text.Json.Serialization;

namespace JiuJitsuSystem.Models;

// Cada classe representa uma linha que vem do banco.
// O Dapper preenche as propriedades pelo nome da coluna: academia_id vira AcademiaId.

public class Usuario
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Nome { get; set; } = "";
    [JsonIgnore] public string SenhaHash { get; set; } = ""; // nunca sai na API
    public string Papel { get; set; } = "";
}

public class Academia
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Professor { get; set; } = "";
    public int Atletas { get; set; } // quantos atletas ela tem (COUNT no SELECT)
}

/// <summary>O que qualquer visitante pode ver de um atleta.</summary>
public class AtletaPublico
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Sexo { get; set; } = "";
    public string Faixa { get; set; } = "";
    public int AcademiaId { get; set; }
    public string Academia { get; set; } = ""; // vem do JOIN com academias
}

/// <summary>O cadastro inteiro. Só o dono da conta e o administrador recebem.</summary>
public class Atleta : AtletaPublico
{
    public DateOnly Nascimento { get; set; }
    public decimal Peso { get; set; }
    public string Telefone { get; set; } = "";
    public string Responsavel { get; set; } = "";
    public int? UsuarioId { get; set; }

    /// <summary>No jiu-jitsu a idade conta pelo ano: quem faz 18 em dezembro já é adulto em janeiro.</summary>
    public int IdadeEm(int ano) => ano - Nascimento.Year;
}

public class Campeonato
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Cidade { get; set; } = "";
    public string Local { get; set; } = "";
    public string Descricao { get; set; } = "";
    public string Contato { get; set; } = "";
    public DateOnly InscricoesAte { get; set; }
    public decimal Valor { get; set; }
    public string ChavePix { get; set; } = "";
    public string Recebedor { get; set; } = "";
    public bool Publicado { get; set; }

    // Contas que vêm do SELECT
    public DateTime? Inicio { get; set; }
    public DateTime? Fim { get; set; }
    public int Categorias { get; set; }
    public int Inscritos { get; set; }
    public int Lutas { get; set; }
    public int LutasFeitas { get; set; }
    public bool TemChaves { get; set; }

    public string Situacao { get; set; } = "";
    public List<Dia> Dias { get; set; } = [];

    /// <summary>Em que momento o campeonato está. As telas e as regras usam isto.</summary>
    public Campeonato NoDia(DateOnly hoje)
    {
        Situacao = !Publicado ? "Rascunho"
            : !TemChaves ? hoje <= InscricoesAte ? "Inscrições abertas" : "Inscrições encerradas"
            : LutasFeitas == Lutas ? "Encerrado"
            : LutasFeitas > 0 || (Inicio is { } i && DateOnly.FromDateTime(i) <= hoje) ? "Em andamento" : "Chaves prontas";
        return this;
    }
}

public class Dia
{
    public int Id { get; set; }
    public int CampeonatoId { get; set; }
    public DateTime Inicio { get; set; }
    public int Tatames { get; set; }
}

public class Categoria
{
    public int Id { get; set; }
    public int CampeonatoId { get; set; }
    public string Nome { get; set; } = "";
    public string Classe { get; set; } = "";
    public string Sexo { get; set; } = "";
    public string Faixa { get; set; } = "";
    public int IdadeMin { get; set; }
    public int? IdadeMax { get; set; }
    public decimal? PesoMax { get; set; }
    public bool Absoluto { get; set; }
    public int Minutos { get; set; }
    public int? DiaId { get; set; }
    public int Inscritos { get; set; }
    public int Confirmados { get; set; }

    /// <summary>O atleta pode lutar aqui? Pode subir de peso, mas nunca descer.</summary>
    public bool Aceita(Atleta a, int idade) =>
        Sexo == a.Sexo && Faixa == a.Faixa && idade >= IdadeMin && (IdadeMax is null || idade <= IdadeMax) && (PesoMax is null || a.Peso <= PesoMax);
}

public class Inscricao
{
    public int Id { get; set; }
    public int CampeonatoId { get; set; }
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public bool Absoluto { get; set; }
    public decimal? PesoMax { get; set; }
    public int AtletaId { get; set; }
    public string Atleta { get; set; } = "";
    public int AcademiaId { get; set; }
    public string Academia { get; set; } = "";
    public string Faixa { get; set; } = "";
    public decimal Peso { get; set; }
    public string Pagamento { get; set; } = "";
    public decimal? Pesagem { get; set; }
    public bool Desclassificado { get; set; }
    public string Telefone { get; set; } = "";
    public string Responsavel { get; set; } = "";
    public int? UsuarioId { get; set; }

    // Só vêm preenchidos na lista "minhas inscrições"
    public string? Campeonato { get; set; }
    public decimal Valor { get; set; }

    public bool PassouDoPeso => Pesagem > PesoMax; // com PesoMax vazio, a comparação dá false
}

public class Luta
{
    public int Id { get; set; }
    public int CampeonatoId { get; set; }
    public string? Campeonato { get; set; }
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public string Faixa { get; set; } = "";
    public int Minutos { get; set; }
    public int Fase { get; set; }     // 1 = final, 2 = semifinal, 4 = quartas...
    public int Posicao { get; set; }  // 0, 1, 2... de cima para baixo na chave
    public int? Atleta1Id { get; set; }
    public string? Atleta1 { get; set; }
    public string? Academia1 { get; set; }
    public int? Atleta2Id { get; set; }
    public string? Atleta2 { get; set; }
    public string? Academia2 { get; set; }
    public bool Fora1 { get; set; }   // desclassificado na pesagem
    public bool Fora2 { get; set; }
    public int? VencedorId { get; set; }
    public string? Metodo { get; set; }
    public int Pontos1 { get; set; }
    public int Pontos2 { get; set; }
    public int Vantagens1 { get; set; }
    public int Vantagens2 { get; set; }
    public int Punicoes1 { get; set; }
    public int Punicoes2 { get; set; }
    public int? DiaId { get; set; }
    public int? Tatame { get; set; }
    public int? Ordem { get; set; }
    public DateTime? Previsto { get; set; }
    public DateTime? Comecou { get; set; }
    public int AFrente { get; set; }  // só na lista "minhas lutas"
}

/// <summary>Uma luta que já aconteceu, contada pelo lado de um atleta.</summary>
public class Historico
{
    public int LutaId { get; set; }
    public int CampeonatoId { get; set; }
    public string Campeonato { get; set; } = "";
    public DateTime? Previsto { get; set; }
    public string Categoria { get; set; } = "";
    public string Faixa { get; set; } = "";
    public int Fase { get; set; }
    public string Metodo { get; set; } = "";
    public bool Venceu { get; set; }
    public int? AdversarioId { get; set; }
    public string? Adversario { get; set; }
    public int Pontos { get; set; }
    public int PontosDele { get; set; }
}

public class Medalha
{
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public string Faixa { get; set; } = "";
    public string Tipo { get; set; } = "";
    public int AtletaId { get; set; }
    public string Atleta { get; set; } = "";
    public string Academia { get; set; } = "";
}

public class LinhaRanking
{
    public string Academia { get; set; } = "";
    public int Ouro { get; set; }
    public int Prata { get; set; }
    public int Bronze { get; set; }
    public int Pontos { get; set; }
}
