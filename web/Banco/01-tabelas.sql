-- Tabelas do sistema. Rodam sozinhas quando o programa liga; se já existem, nada muda.
-- COLLATE utf8mb4_unicode_ci: na busca, "lucas" acha "Lucas" e "joao" acha "João", em qualquer banco.

CREATE TABLE IF NOT EXISTS academias (
    id        INT AUTO_INCREMENT PRIMARY KEY,
    nome      VARCHAR(80) NOT NULL UNIQUE,
    professor VARCHAR(80) NOT NULL
) COLLATE utf8mb4_unicode_ci;

-- O atleta entra na categoria em que: peso > peso_min E peso <= peso_max
CREATE TABLE IF NOT EXISTS categorias (
    id       INT PRIMARY KEY,
    nome     VARCHAR(40)   NOT NULL UNIQUE,
    peso_min DECIMAL(5, 2) NOT NULL,
    peso_max DECIMAL(5, 2) NOT NULL
) COLLATE utf8mb4_unicode_ci;

-- Uma academia tem muitos atletas (1:N)
CREATE TABLE IF NOT EXISTS atletas (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    nome        VARCHAR(80)   NOT NULL,
    nascimento  DATE          NOT NULL,
    peso        DECIMAL(5, 2) NOT NULL,
    faixa       ENUM ('Branca', 'Azul', 'Roxa', 'Marrom', 'Preta') NOT NULL,
    academia_id INT           NOT NULL,
    CONSTRAINT fk_atleta_academia FOREIGN KEY (academia_id) REFERENCES academias (id)
) COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS campeonatos (
    id     INT AUTO_INCREMENT PRIMARY KEY,
    nome   VARCHAR(80) NOT NULL,
    cidade VARCHAR(80) NOT NULL,
    data   DATE        NOT NULL
) COLLATE utf8mb4_unicode_ci;

-- Um campeonato tem muitos atletas e um atleta vai a muitos campeonatos (N:N).
-- Peso, faixa e categoria ficam copiados aqui: se o atleta mudar depois, o campeonato antigo não muda.
CREATE TABLE IF NOT EXISTS inscricoes (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    campeonato_id INT           NOT NULL,
    atleta_id     INT           NOT NULL,
    categoria_id  INT           NOT NULL,
    faixa         ENUM ('Branca', 'Azul', 'Roxa', 'Marrom', 'Preta') NOT NULL,
    peso          DECIMAL(5, 2) NOT NULL,
    UNIQUE (campeonato_id, atleta_id),
    CONSTRAINT fk_inscricao_campeonato FOREIGN KEY (campeonato_id) REFERENCES campeonatos (id) ON DELETE CASCADE,
    CONSTRAINT fk_inscricao_atleta FOREIGN KEY (atleta_id) REFERENCES atletas (id),
    CONSTRAINT fk_inscricao_categoria FOREIGN KEY (categoria_id) REFERENCES categorias (id)
) COLLATE utf8mb4_unicode_ci;

-- Cada linha é uma luta da chave. fase = quantas lutas tem a rodada: 1 é final, 2 é semifinal, 4 é quartas.
-- O vencedor da posição 0 e o da posição 1 se encontram na posição 0 da fase seguinte, e assim por diante.
CREATE TABLE IF NOT EXISTS lutas (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    campeonato_id INT NOT NULL,
    categoria_id  INT NOT NULL,
    faixa         ENUM ('Branca', 'Azul', 'Roxa', 'Marrom', 'Preta') NOT NULL,
    fase          INT NOT NULL,
    posicao       INT NOT NULL,
    atleta1_id    INT NULL,
    atleta2_id    INT NULL,
    vencedor_id   INT NULL,
    metodo        ENUM ('Finalização', 'Pontos', 'Vantagens', 'Decisão', 'WO', 'BYE') NULL,
    pontos1       INT NULL,
    pontos2       INT NULL,
    UNIQUE (campeonato_id, categoria_id, faixa, fase, posicao),
    CONSTRAINT fk_luta_campeonato FOREIGN KEY (campeonato_id) REFERENCES campeonatos (id) ON DELETE CASCADE,
    CONSTRAINT fk_luta_categoria FOREIGN KEY (categoria_id) REFERENCES categorias (id),
    CONSTRAINT fk_luta_atleta1 FOREIGN KEY (atleta1_id) REFERENCES atletas (id),
    CONSTRAINT fk_luta_atleta2 FOREIGN KEY (atleta2_id) REFERENCES atletas (id),
    CONSTRAINT fk_luta_vencedor FOREIGN KEY (vencedor_id) REFERENCES atletas (id)
) COLLATE utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS usuarios (
    id         INT AUTO_INCREMENT PRIMARY KEY,
    usuario    VARCHAR(40)  NOT NULL UNIQUE,
    senha_hash VARCHAR(200) NOT NULL
) COLLATE utf8mb4_unicode_ci;
