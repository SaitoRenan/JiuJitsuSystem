using System.ComponentModel.DataAnnotations;

namespace JiuJitsuSystem.Models;

// O que a tela manda para a API. As anotações conferem os dados antes de o Controller rodar.

public record EntrarPedido(
    [Required(ErrorMessage = "Escreva o e-mail."), StringLength(120, ErrorMessage = "E-mail ou senha errados.")] string Login,
    [Required(ErrorMessage = "Escreva a senha."), StringLength(200, ErrorMessage = "E-mail ou senha errados.")] string Senha);

public record ContaPedido(
    [Required(ErrorMessage = "Escreva o seu nome."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva o seu e-mail."), EmailAddress(ErrorMessage = "Esse e-mail não parece certo."), StringLength(120, ErrorMessage = "O e-mail passa de 120 letras.")] string Email,
    [Required(ErrorMessage = "Escolha uma senha."), StringLength(200, MinimumLength = 8, ErrorMessage = "A senha precisa de pelo menos 8 letras ou números.")] string Senha);

public record TrocarSenhaPedido(
    [Required(ErrorMessage = "Escreva a senha atual.")] string Atual,
    [Required(ErrorMessage = "Escolha a senha nova."), StringLength(200, MinimumLength = 8, ErrorMessage = "A senha precisa de pelo menos 8 letras ou números.")] string Nova);

public record UsuarioPedido(
    [Required(ErrorMessage = "Escreva o nome."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva o usuário."), StringLength(120, MinimumLength = 3, ErrorMessage = "O usuário precisa ter de 3 a 120 letras.")] string Login,
    [Required(ErrorMessage = "Escolha uma senha."), StringLength(200, MinimumLength = 8, ErrorMessage = "A senha precisa de pelo menos 8 letras ou números.")] string Senha,
    [RegularExpression("admin|mesa", ErrorMessage = "Escolha entre administrador e mesa.")] string Papel);

public record SenhaPedido(
    [Required(ErrorMessage = "Escolha a senha nova."), StringLength(200, MinimumLength = 8, ErrorMessage = "A senha precisa de pelo menos 8 letras ou números.")] string Senha);

public record AcademiaPedido(
    [Required(ErrorMessage = "Escreva o nome da academia."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva o nome do professor."), StringLength(80, ErrorMessage = "O nome do professor passa de 80 letras.")] string Professor);

public record AtletaPedido(
    [Required(ErrorMessage = "Escreva o nome do atleta."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escolha entre masculino e feminino."), RegularExpression("Masculino|Feminino", ErrorMessage = "Escolha entre masculino e feminino.")] string Sexo,
    DateOnly Nascimento,
    [Range(10, 300, ErrorMessage = "O peso precisa ficar entre 10 e 300 kg.")] decimal Peso,
    [Required(ErrorMessage = "Escolha a faixa."), RegularExpression("Branca|Cinza|Amarela|Laranja|Verde|Azul|Roxa|Marrom|Preta", ErrorMessage = "Escolha uma faixa da lista.")] string Faixa,
    int AcademiaId,
    [StringLength(30, ErrorMessage = "O telefone passa de 30 números.")] string? Telefone,
    [StringLength(80, ErrorMessage = "O nome do responsável passa de 80 letras.")] string? Responsavel);

public record CampeonatoPedido(
    [Required(ErrorMessage = "Escreva o nome do campeonato."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva a cidade."), StringLength(80, ErrorMessage = "A cidade passa de 80 letras.")] string Cidade,
    [StringLength(120, ErrorMessage = "O local passa de 120 letras.")] string? Local,
    [StringLength(5000, ErrorMessage = "As informações passam de 5000 letras.")] string? Descricao,
    [StringLength(30, ErrorMessage = "O WhatsApp passa de 30 números.")] string? Contato,
    DateOnly InscricoesAte,
    [Range(0, 9999, ErrorMessage = "O valor vai de 0 a 9999 reais.")] decimal Valor,
    [StringLength(77, ErrorMessage = "A chave Pix passa de 77 letras.")] string? ChavePix,
    [StringLength(25, ErrorMessage = "O nome no Pix passa de 25 letras.")] string? Recebedor);

public record DiaPedido(DateTime Inicio, [Range(1, 20, ErrorMessage = "Cada dia pode ter de 1 a 20 tatames.")] int Tatames);

public record DiasPedido([MinLength(1, ErrorMessage = "O campeonato precisa de pelo menos um dia."), MaxLength(10, ErrorMessage = "O campeonato pode ter até 10 dias.")] DiaPedido[] Dias);

public record GerarCategoriasPedido(
    [MinLength(1, ErrorMessage = "Escolha pelo menos uma idade.")] string[] Classes,
    [MinLength(1, ErrorMessage = "Escolha masculino, feminino ou os dois.")] string[] Sexos,
    [MinLength(1, ErrorMessage = "Escolha pelo menos uma faixa.")] string[] Faixas,
    bool Absoluto);

public record CategoriaPedido(
    [Required(ErrorMessage = "Escreva o nome da categoria."), StringLength(80, ErrorMessage = "O nome passa de 80 letras.")] string Nome,
    [Required(ErrorMessage = "Escreva a idade, como Adulto."), StringLength(40, ErrorMessage = "A idade passa de 40 letras.")] string Classe,
    [Required(ErrorMessage = "Escolha entre masculino e feminino."), RegularExpression("Masculino|Feminino", ErrorMessage = "Escolha entre masculino e feminino.")] string Sexo,
    [Required(ErrorMessage = "Escolha a faixa."), RegularExpression("Branca|Cinza|Amarela|Laranja|Verde|Azul|Roxa|Marrom|Preta", ErrorMessage = "Escolha uma faixa da lista.")] string Faixa,
    [Range(4, 99, ErrorMessage = "A idade vai de 4 a 99 anos.")] int IdadeMin,
    [Range(4, 99, ErrorMessage = "A idade vai de 4 a 99 anos.")] int? IdadeMax,
    [Range(10, 300, ErrorMessage = "O peso máximo vai de 10 a 300 kg.")] decimal? PesoMax,
    bool Absoluto,
    [Range(1, 20, ErrorMessage = "A luta vai de 1 a 20 minutos.")] int Minutos);

public record DiaDaClassePedido([Required(ErrorMessage = "Escolha as categorias.")] string Classe, [Required(ErrorMessage = "Escolha as categorias.")] string Sexo, int DiaId);

public record JuntarPedido(int DestinoId);

public record TatamePedido([Range(1, 20, ErrorMessage = "Escolha um tatame da lista.")] int Tatame);

public record InscricaoPedido(int AtletaId, [MinLength(1, ErrorMessage = "Escolha a categoria."), MaxLength(2, ErrorMessage = "Escolha uma categoria de peso e, se quiser, o absoluto.")] int[] CategoriaIds);

public record MudarCategoriaPedido(int CategoriaId);

public record PagamentoPedido(bool Confirmado);

public record PesagemPedido([Range(10, 300, ErrorMessage = "O peso precisa ficar entre 10 e 300 kg.")] decimal? Peso);

public record Placar(
    [Range(0, 99, ErrorMessage = "Os pontos vão de 0 a 99.")] int Pontos1, [Range(0, 99, ErrorMessage = "Os pontos vão de 0 a 99.")] int Pontos2,
    [Range(0, 99, ErrorMessage = "As vantagens vão de 0 a 99.")] int Vantagens1, [Range(0, 99, ErrorMessage = "As vantagens vão de 0 a 99.")] int Vantagens2,
    [Range(0, 4, ErrorMessage = "As punições vão de 0 a 4.")] int Punicoes1, [Range(0, 4, ErrorMessage = "As punições vão de 0 a 4.")] int Punicoes2);

public record ResultadoPedido(
    int VencedorId,
    [Required(ErrorMessage = "Escolha como a luta terminou."), RegularExpression("Finalização|Pontos|Vantagens|Punições|Decisão|Desclassificação|WO", ErrorMessage = "Escolha como a luta terminou.")] string Metodo,
    Placar? Placar);
