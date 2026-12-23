using System.ComponentModel.DataAnnotations;

namespace JiuJitsuSystem.Models;

// O que a tela manda para a API. As anotações conferem os dados antes de o Controller rodar.

public record AcademiaPedido(
    [Required(ErrorMessage = "Escreva o nome da academia."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva o nome do professor."), StringLength(80, ErrorMessage = "O nome do professor passa de 80 letras.")] string Professor);

public record AtletaPedido(
    [Required(ErrorMessage = "Escreva o nome do atleta."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    DateOnly Nascimento,
    [Range(20, 300, ErrorMessage = "O peso precisa ficar entre 20 e 300 kg.")] decimal Peso,
    [Required(ErrorMessage = "Escolha a faixa."), RegularExpression("Branca|Azul|Roxa|Marrom|Preta", ErrorMessage = "Escolha uma faixa da lista.")] string Faixa,
    int AcademiaId);

public record CampeonatoPedido(
    [Required(ErrorMessage = "Escreva o nome do campeonato."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva a cidade."), StringLength(80, ErrorMessage = "A cidade passa de 80 letras.")] string Cidade,
    DateOnly Data);

public record InscricaoPedido([Required(ErrorMessage = "Escolha pelo menos um atleta."), MinLength(1, ErrorMessage = "Escolha pelo menos um atleta."), MaxLength(500, ErrorMessage = "Inscreva até 500 por vez.")] int[] AtletaIds);

public record ResultadoPedido(
    int VencedorId,
    [Required(ErrorMessage = "Escolha como a luta terminou."), RegularExpression("Finalização|Pontos|Vantagens|Decisão|WO", ErrorMessage = "Escolha como a luta terminou.")] string Metodo,
    [Range(0, 99, ErrorMessage = "Os pontos vão de 0 a 99.")] int? Pontos1,
    [Range(0, 99, ErrorMessage = "Os pontos vão de 0 a 99.")] int? Pontos2);

public record EntrarPedido(
    [Required(ErrorMessage = "Escreva o usuário."), StringLength(40, ErrorMessage = "Usuário ou senha errados.")] string Usuario,
    [Required(ErrorMessage = "Escreva a senha."), StringLength(200, ErrorMessage = "Usuário ou senha errados.")] string Senha);
