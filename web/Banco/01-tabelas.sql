-- Tabelas do sistema. Rodam sozinhas quando o programa liga; se já existem, nada muda.
-- COLLATE utf8mb4_unicode_ci: na busca, "lucas" acha "Lucas" e "joao" acha "João", em qualquer banco.

-- Quem entra no site. A senha nunca é guardada, só o hash.
CREATE TABLE IF NOT EXISTS usuarios (
    id         INT AUTO_INCREMENT PRIMARY KEY,
    login      VARCHAR(120) NOT NULL UNIQUE, -- o e-mail do atleta, ou um nome curto para admin e mesa
    nome       VARCHAR(80)  NOT NULL,
    senha_hash VARCHAR(200) NOT NULL,
    papel      ENUM ('admin', 'mesa', 'atleta') NOT NULL DEFAULT 'atleta'
) COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS academias (
    id        INT AUTO_INCREMENT PRIMARY KEY,
    nome      VARCHAR(80) NOT NULL UNIQUE,
    professor VARCHAR(80) NOT NULL
) COLLATE utf8mb4_unicode_ci;

-- Uma academia tem muitos atletas (1:N). Uma conta também: o pai inscreve os filhos, o professor inscreve os alunos.
CREATE TABLE IF NOT EXISTS atletas (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    nome        VARCHAR(80)   NOT NULL,
    sexo        ENUM ('Masculino', 'Feminino') NOT NULL,
    nascimento  DATE          NOT NULL,
    peso        DECIMAL(5, 2) NOT NULL,
    faixa       ENUM ('Branca', 'Cinza', 'Amarela', 'Laranja', 'Verde', 'Azul', 'Roxa', 'Marrom', 'Preta') NOT NULL,
    academia_id INT           NOT NULL,
    usuario_id  INT           NULL, -- a conta que cuida deste atleta
    telefone    VARCHAR(30)   NOT NULL DEFAULT '',
    responsavel VARCHAR(80)   NOT NULL DEFAULT '', -- obrigatório para menor de idade
    FOREIGN KEY (academia_id) REFERENCES academias (id),
    FOREIGN KEY (usuario_id) REFERENCES usuarios (id) ON DELETE SET NULL
) COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS campeonatos (
    id             INT AUTO_INCREMENT PRIMARY KEY,
    nome           VARCHAR(80)   NOT NULL,
    cidade         VARCHAR(80)   NOT NULL,
    local          VARCHAR(120)  NOT NULL DEFAULT '', -- o ginásio e o endereço
    descricao      TEXT          NOT NULL,            -- regras, premiação, o que levar
    contato        VARCHAR(30)   NOT NULL DEFAULT '', -- WhatsApp da organização
    inscricoes_ate DATE          NOT NULL,
    valor          DECIMAL(7, 2) NOT NULL DEFAULT 0,  -- por inscrição; zero é de graça
    chave_pix      VARCHAR(77)   NOT NULL DEFAULT '',
    recebedor      VARCHAR(25)   NOT NULL DEFAULT '', -- o nome que aparece no Pix
    publicado      BOOLEAN       NOT NULL DEFAULT FALSE
) COLLATE utf8mb4_unicode_ci;

-- Os dias do campeonato, cada um com a sua hora de começar e a quantidade de tatames.
CREATE TABLE IF NOT EXISTS dias (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    campeonato_id INT      NOT NULL,
    inicio        DATETIME NOT NULL,
    tatames       INT      NOT NULL,
    FOREIGN KEY (campeonato_id) REFERENCES campeonatos (id) ON DELETE CASCADE
) COLLATE utf8mb4_unicode_ci;

-- Cada campeonato tem as suas categorias. Uma categoria é uma chave: mesma idade, sexo, faixa e peso.
CREATE TABLE IF NOT EXISTS categorias (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    campeonato_id INT           NOT NULL,
    nome          VARCHAR(80)   NOT NULL,           -- "Adulto masculino, Leve"
    classe        VARCHAR(40)   NOT NULL,           -- "Adulto"
    sexo          ENUM ('Masculino', 'Feminino') NOT NULL,
    faixa         ENUM ('Branca', 'Cinza', 'Amarela', 'Laranja', 'Verde', 'Azul', 'Roxa', 'Marrom', 'Preta') NOT NULL,
    idade_min     INT           NOT NULL,
    idade_max     INT           NULL,               -- NULL: sem limite
    peso_max      DECIMAL(5, 2) NULL,               -- NULL: sem limite
    absoluto      BOOLEAN       NOT NULL DEFAULT FALSE,
    minutos       INT           NOT NULL,           -- tempo de luta
    dia_id        INT           NULL,
    UNIQUE (campeonato_id, nome, faixa),
    FOREIGN KEY (campeonato_id) REFERENCES campeonatos (id) ON DELETE CASCADE,
    FOREIGN KEY (dia_id) REFERENCES dias (id) ON DELETE SET NULL
) COLLATE utf8mb4_unicode_ci;

-- Um atleta vai a muitos campeonatos e um campeonato tem muitos atletas (N:N).
-- Peso e faixa ficam copiados aqui: se o atleta mudar depois, o campeonato antigo não muda.
CREATE TABLE IF NOT EXISTS inscricoes (
    id              INT AUTO_INCREMENT PRIMARY KEY,
    categoria_id    INT           NOT NULL,
    atleta_id       INT           NOT NULL,
    faixa           ENUM ('Branca', 'Cinza', 'Amarela', 'Laranja', 'Verde', 'Azul', 'Roxa', 'Marrom', 'Preta') NOT NULL,
    peso            DECIMAL(5, 2) NOT NULL,           -- o que ele informou
    pagamento       ENUM ('Pendente', 'Em análise', 'Confirmado') NOT NULL DEFAULT 'Pendente',
    pesagem         DECIMAL(5, 2) NULL,               -- o que a balança mostrou no dia
    desclassificado BOOLEAN       NOT NULL DEFAULT FALSE,
    UNIQUE (categoria_id, atleta_id),
    FOREIGN KEY (categoria_id) REFERENCES categorias (id) ON DELETE CASCADE,
    FOREIGN KEY (atleta_id) REFERENCES atletas (id)
) COLLATE utf8mb4_unicode_ci;

-- Cada linha é uma luta da chave. fase = quantas lutas tem a rodada: 1 é final, 2 é semifinal, 4 é quartas.
-- O vencedor da posição 0 e o da posição 1 se encontram na posição 0 da fase seguinte, e assim por diante.
CREATE TABLE IF NOT EXISTS lutas (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    campeonato_id INT NOT NULL,
    categoria_id  INT NOT NULL,
    fase          INT NOT NULL,
    posicao       INT NOT NULL,
    atleta1_id    INT NULL,
    atleta2_id    INT NULL,
    vencedor_id   INT NULL,
    metodo        ENUM ('Finalização', 'Pontos', 'Vantagens', 'Punições', 'Decisão', 'Desclassificação', 'WO', 'BYE') NULL,
    pontos1       INT NOT NULL DEFAULT 0,
    pontos2       INT NOT NULL DEFAULT 0,
    vantagens1    INT NOT NULL DEFAULT 0,
    vantagens2    INT NOT NULL DEFAULT 0,
    punicoes1     INT NOT NULL DEFAULT 0,
    punicoes2     INT NOT NULL DEFAULT 0,
    dia_id        INT NULL,          -- onde e quando: vem do cronograma
    tatame        INT NULL,
    ordem         INT NULL,          -- a vez dela naquele tatame
    previsto      DATETIME NULL,
    comecou       DATETIME NULL,
    UNIQUE (categoria_id, fase, posicao),
    FOREIGN KEY (campeonato_id) REFERENCES campeonatos (id) ON DELETE CASCADE,
    FOREIGN KEY (categoria_id) REFERENCES categorias (id) ON DELETE CASCADE,
    FOREIGN KEY (dia_id) REFERENCES dias (id) ON DELETE SET NULL,
    FOREIGN KEY (atleta1_id) REFERENCES atletas (id),
    FOREIGN KEY (atleta2_id) REFERENCES atletas (id),
    FOREIGN KEY (vencedor_id) REFERENCES atletas (id)
) COLLATE utf8mb4_unicode_ci;
