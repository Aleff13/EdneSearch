# EdneSearch

API de busca de endereços brasileiros por CEP, logradouro, bairro ou município, construída com **.NET 8** e **Lucene.Net**.

Os dados vêm do DNE (Diretório Nacional de Endereços) dos Correios, carregados via [`edne-correios-loader`](https://github.com/cauethenorio/edne-correios-loader).

---

## Pré-requisitos

| Ferramenta | Versão mínima |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0 |
| [uv](https://docs.astral.sh/uv/getting-started/installation/) | qualquer |

O `uv` é necessário apenas para baixar os dados via `uvx`. Se preferir instalar o `edne-correios-loader` de outra forma, pule essa dependência.

---

## Configuração inicial

### Opção 1 — PowerShell (Windows)

```powershell
# Fluxo completo: baixar dados → indexar → iniciar API
.\setup.ps1

# Dados já baixados, só indexar e iniciar
.\setup.ps1 -SkipDownload

# Índice já construído, só iniciar a API
.\setup.ps1 -SkipDownload -SkipImport

# Indexar sem iniciar a API
.\setup.ps1 -SkipRun
```

### Opção 2 — Makefile (Git Bash / WSL / Linux / Mac)

```bash
# Fluxo completo: baixar dados → indexar → iniciar API
make

# Etapas individuais
make db      # baixa os dados do DNE → dne.db
make import  # compila e indexa dne.db no Lucene
make run     # inicia a API (índice já deve existir)
```

---

## O que cada etapa faz

### 1. Download dos dados (`make db`)

```bash
uvx edne-correios-loader load --database-url sqlite:///dne.db
```

Baixa e processa os arquivos do DNE e salva os endereços em um banco SQLite (`dne.db`) na tabela `cep_unificado`.

### 2. Indexação (`make import`)

```bash
dotnet run --configuration Release -- import dne.db
```

Lê o `dne.db` e constrói o índice Lucene na pasta `lucene-index/`. Esse passo pode demorar alguns minutos dependendo do volume de dados.

### 3. API (`make run`)

```bash
dotnet run --configuration Release
```

Inicia a API em `http://localhost:5000` (ou conforme configurado pelo ASP.NET Core).

---

## Endpoints

### `GET /search`

Busca endereços por texto livre.

| Parâmetro | Tipo | Obrigatório | Descrição |
|---|---|---|---|
| `q` | string | sim | Texto de busca (mínimo 2 caracteres) |
| `uf` | string | não | Filtra por estado (ex: `SP`, `RJ`) |
| `size` | int | não | Quantidade de resultados (1–20, padrão: 5) |

**Exemplo:**

```bash
curl "http://localhost:5000/search?q=praca+da+se&uf=SP"
```

**Resposta:**

```json
[
  {
    "cep": "01001-001",
    "tipo_logradouro": "Praça",
    "logradouro": "da Sé",
    "bairro": "Sé",
    "municipio": "São Paulo",
    "uf": "SP",
    "score": 9.87
  }
]
```

### `GET /health`

Verifica se a API está no ar.

```bash
curl http://localhost:5000/health
# {"status":"ok"}
```

---

## Como a busca funciona

- **Analyzer português**: tokeniza, converte para minúsculas e remove acentos — `São Paulo` e `sao paulo` são equivalentes.
- **Busca fuzzy**: tolera erros de digitação automaticamente — tokens curtos (≤ 5 chars) aceitam 1 edição, tokens longos aceitam 2.
- **Múltiplos campos com pesos**: `full_address` (×5) > `logradouro` (×4) > `bairro` / `município` (×1).
- **CEP exato**: se o token for um CEP, é comparado diretamente sem análise.
- **Filtro por UF**: quando passado, o campo `uf` é obrigatório no resultado.

---

## Estrutura do projeto

```
EdneSearch/
├── Controllers/
│   └── SearchController.cs           # GET /search e GET /health
├── Models/
│   ├── AddressDocument.cs            # modelo interno (indexação)
│   └── AddressResponse.cs            # modelo de resposta JSON
├── Services/
│   ├── AddressImporter.cs            # lê o SQLite e alimenta o Lucene
│   ├── LuceneService.cs              # indexação e busca
│   └── PortugueseAddressAnalyzer.cs  # tokenizer sem acentos
├── Program.cs                        # entrypoint (modo import ou API)
├── appsettings.json                  # caminho do índice Lucene
├── setup.ps1                         # script PowerShell de setup
└── Makefile                          # atalhos de linha de comando
```

---

## Configuração

`appsettings.json`:

```json
{
  "Lucene": {
    "IndexPath": "lucene-index"
  }
}
```

Altere `IndexPath` para apontar para outro diretório, se necessário.
