# Do console para a web

Este guia mostra como a versão de console virou um site, e como fazer o mesmo na Concessionária, na Locadora e no Sistema Escolar.

## 1. A ideia

No console, um programa só fazia tudo. Na web, são três partes que conversam:

```text
Tela (navegador)  →  API em C# (servidor)  →  Banco MySQL
   wwwroot/            Controllers/              Banco/
                       Services/
                       Repositories/
```

A tela nunca fala com o banco. Ela pede para a API, e a API confere tudo antes de gravar.

## 2. O que virou o quê

| No console | Na web | O que mudou |
| --- | --- | --- |
| `Models/Atleta.cs` | `Models/Modelos.cs` | Em vez de guardar o objeto `Academia`, guarda o `AcademiaId`, como na tabela |
| `GenericRepository` (uma `List` na memória) | `Repositories/` | Agora é SQL. Os dados continuam lá depois de fechar o programa |
| `GenericController` | `Controllers/` | Cada método tem um endereço, como `GET /api/atletas` |
| `GenericView` (`Console.WriteLine`) | `wwwroot/` | A tela virou HTML e JavaScript |
| `GenericService` (CSV) | `Services/Planilha.cs` | O arquivo é baixado pelo navegador |
| Chaves montadas no `Program.cs` | `Services/ChaveamentoService.cs` | A regra ficou separada, então dá para testar sozinha |

## 3. Por onde começar a ler

Leia as academias primeiro. É a parte mais simples e tem todas as peças:

1. `web/Banco/01-tabelas.sql`: a tabela `academias`.
2. `web/Models/Modelos.cs`: a classe `Academia`. E `Pedidos.cs`: o que a tela manda.
3. `web/Repositories/AcademiaRepository.cs`: o SQL.
4. `web/Controllers/AcademiasController.cs`: os endereços.
5. `web/wwwroot/js/academias.js`: a tela.

Depois leia os atletas, que têm `JOIN`. Deixe as chaves por último. A seção 8 mostra o caminho de um campeonato inteiro.

**Um exercício:** siga o que acontece quando você clica em **Salvar** em uma academia nova.

```text
academias.js         criar('academias', dados)
api.js               fetch POST /api/academias
AcademiasController  Criar(pedido)
AcademiaRepository   INSERT INTO academias ...
```

## 4. A receita para repetir

Faça uma tabela inteira, do banco até a tela, antes de começar a próxima. Assim você sempre tem algo funcionando. Cada passo é um commit.

**Passo 1. Guarde a versão antiga.** Com `git mv`, o histórico não se perde.

```bash
mkdir console
git mv *.cs *.csproj *.sln README.md console/
git commit -m "Move a versão de console para a pasta console"
```

**Passo 2. Crie o projeto web.**

```bash
dotnet new webapi --use-controllers -o web
dotnet add web package Dapper
dotnet add web package MySqlConnector
```

**Passo 3. Desenhe as tabelas** e teste no MySQL antes de escrever C#.

**Passo 4. Faça o Model, o Repository e o Controller** da tabela mais simples. Para testar sem tela, abra `http://localhost:PORTA/api/carros` no navegador.

A conexão com o banco é lida de `ConnectionStrings:Banco`. No seu computador, guarde assim (só uma vez):

```bash
dotnet user-secrets init --project web
dotnet user-secrets set "ConnectionStrings:Banco" "Server=localhost;User=root;Password=SUA_SENHA;Database=concessionaria" --project web
```

**Passo 5. Faça a tela** dessa tabela na pasta `web/wwwroot`. Para o servidor entregar o HTML, ponha no `Program.cs`, antes do `app.MapControllers()`:

```csharp
app.UseDefaultFiles();
app.UseStaticFiles();
```

Pode copiar daqui o `js/api.js` e o `js/util.js`.

**Passo 6. Repita** para as outras tabelas. Login, testes e hospedagem ficam para o fim.

## 5. Exemplo com a Concessionária

A tabela:

```sql
CREATE TABLE carros (
    id    INT AUTO_INCREMENT PRIMARY KEY,
    nome  VARCHAR(60)    NOT NULL,
    ano   INT            NOT NULL,
    placa VARCHAR(10)    NOT NULL UNIQUE,
    preco DECIMAL(10, 2) NOT NULL
);
```

O Model e o Repository:

```csharp
using Dapper;
using MySqlConnector;

public class Carro
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public int Ano { get; set; }
    public string Placa { get; set; } = "";
    public decimal Preco { get; set; }
}

public class CarroRepository(string conexao)
{
    public async Task<IEnumerable<Carro>> ListarAsync()
    {
        await using var con = new MySqlConnection(conexao);
        return await con.QueryAsync<Carro>("SELECT id, nome, ano, placa, preco FROM carros ORDER BY nome");
    }

    public async Task<int> CriarAsync(Carro c)
    {
        await using var con = new MySqlConnection(conexao);
        return await con.ExecuteScalarAsync<int>(
            "INSERT INTO carros (nome, ano, placa, preco) VALUES (@Nome, @Ano, @Placa, @Preco); SELECT LAST_INSERT_ID();", c);
    }
}
```

O Controller:

```csharp
using Microsoft.AspNetCore.Mvc;

[ApiController, Route("api/carros")]
public class CarrosController(CarroRepository carros) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await carros.ListarAsync());

    [HttpPost]
    public async Task<IActionResult> Criar(Carro carro)
    {
        var id = await carros.CriarAsync(carro);
        return Created($"/api/carros/{id}", new { id });
    }
}
```

E no `Program.cs`, antes do `builder.Build()`:

```csharp
builder.Services.AddSingleton(new CarroRepository(builder.Configuration.GetConnectionString("Banco")!));
```

## 6. O que mudar em cada projeto

### Concessionária

Tabelas: `carros`, `clientes`, `vendas` (com `carro_id`, `cliente_id`, `data` e `preco`).

- O preço hoje é um texto (`"20.762 Reais"`). Use `decimal`: com texto não dá para somar nem ordenar.
- `DateTime.FromOADate(2017)` não é o ano de 2017. É o dia 2.017 contado desde 1899, que cai em 1905. Use `int` para o ano.
- `Pessoa : Adress` diz que uma pessoa **é** um endereço. Uma pessoa **tem** um endereço: ponha as colunas do endereço em `clientes`.
- **Regra para o Service:** um carro vendido não pode ser vendido de novo.

### Locadora

Tabelas: `filmes`, `clientes`, `atendentes`, `locacoes` (com `filme_id`, `cliente_id`, `atendente_id`, `data_locacao`, `data_prevista`, `data_devolucao` e `valor`).

- `data_devolucao` vazia (`NULL`) quer dizer que o filme ainda está com o cliente.
- `Cliente : Endereco` tem o mesmo problema da concessionária.
- Troque `double` por `decimal` no valor. O `double` erra centavos.
- **Regra para o Service:** um filme que está com alguém não pode ser alugado, e atraso cobra multa.

### Sistema Escolar

Tabelas: `cursos`, `professores`, `disciplinas` (com `professor_id`), `curso_disciplina`, `turmas` (com `curso_id`), `alunos`, `matriculas` (com `aluno_id`, `disciplina_id`, `turma_id` e `data`).

- Hoje um curso tem uma disciplina só. Na escola são muitas, por isso existe a tabela `curso_disciplina`: um N:N, igual a `inscricoes` aqui.
- **Regra para o Service:** o mesmo aluno não se matricula duas vezes na mesma disciplina (`UNIQUE` na tabela).

**Ordem sugerida:** Concessionária, Locadora, Escolar. Vai do mais simples ao que tem mais `JOIN`.

## 7. Cuidados

- **Senha nunca vai para o GitHub.** No computador, use `dotnet user-secrets`. Na hospedagem, use as variáveis de ambiente.
- **Nunca junte texto da pessoa no SQL.** Use sempre `@Nome`. Juntar texto permite SQL Injection.
- **Confira os dados no servidor,** mesmo que a tela já confira. Qualquer um pode chamar a API sem passar pela tela.
- **Na tela, passe os textos por `esc()`.** Sem isso, um nome com `<script>` vira código.

## 8. A versão 2: o campeonato inteiro

A versão 1 (guardada no branch `versao-1`) só tinha o administrador. A versão 2 tem três tipos de conta, e cada um faz a sua parte:

| Quem | O que faz | Telas |
| --- | --- | --- |
| Atleta | Cria a conta, se inscreve, paga e vê quando luta | `conta.js`, `inscrever.js` |
| Organização (`admin`) | Cria o campeonato, os dias e as categorias, confirma pagamento e sorteia | `organizar.js`, `categorias.js`, `inscricoes.js` |
| Mesa (`mesa`) | Pesa os atletas e marca o placar | `pesagem.js`, `mesa.js` |

O caminho de um campeonato, e onde está a regra de cada passo:

```text
1. Rascunho com dias e tatames     CampeonatoService.CriarAsync, SalvarDiasAsync
2. Categorias pelo regulamento     TabelaDeCategorias.Montar
3. Publicar                        CampeonatoService.PublicarAsync   (confere se falta algo)
4. Inscrição e pagamento           InscricaoService.InscreverAsync, AvisarPagamentoAsync
5. Sorteio das chaves              ChaveamentoService.Montar         (separa quem é da mesma academia)
6. Dia, tatame e hora              CronogramaService.Montar          (dá descanso entre as lutas)
7. Pesagem                         InscricaoService.PesarAsync
8. Resultado                       LutaService.RegistrarResultadoAsync
9. Pódio                           LutaRepository.PodioAsync         (só um SELECT)
```

**Ideias novas que valem a leitura:**

- **Quem pode o quê.** O `[Authorize(Roles = "admin")]` barra pelo tipo de conta. Mas isso não basta: um atleta não pode mexer na inscrição de outro atleta. Por isso o `InscricaoService` também confere o dono (`UsuarioId == quem.Id`).
- **Esconder o botão não protege.** A tela esconde o que a pessoa não pode usar, mas quem protege é o servidor. Os testes em `Cada_conta_so_faz_o_que_pode` provam isso.
- **Mandar só o necessário.** Existem duas classes de atleta: `AtletaPublico` (nome, faixa e academia) e `Atleta` (com telefone, peso e nascimento). O público só recebe a primeira.
- **Transação e trava.** Se alguém se inscreve no mesmo segundo do sorteio, o `FOR UPDATE` faz um esperar o outro.
- **Conta separada do banco.** `ChaveamentoService`, `CronogramaService` e `TabelaDeCategorias` só fazem conta. Por isso dá para testar cada um em milésimos de segundo.
