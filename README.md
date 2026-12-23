# Jiu-Jitsu System

[![Testes](https://github.com/SaitoRenan/JiuJitsuSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/SaitoRenan/JiuJitsuSystem/actions/workflows/ci.yml)

A web system that runs a Brazilian Jiu-Jitsu championship: registration, weight categories, brackets, results and podium. Built with C#, ASP.NET Core and MySQL.

It started as a console application, which is still here in [`console/`](console).

![Bracket of the Peso Leve, blue belt category](docs/chave.png)

| Podium and academy ranking | Athletes |
| --- | --- |
| ![Podium](docs/podio.png) | ![Athletes](docs/atletas.png) |

![The same system on a phone](docs/celular.png)

## What it does

- **Athletes and academies:** create, edit, delete, search and export to CSV. The weight category comes from the athlete's weight.
- **Championships:** enroll athletes. Weight, belt and category are saved as they were on that day, so old championships never change.
- **Brackets:** one per category and belt. Any number of athletes works, and byes go straight to the next round. Teammates are placed as far apart as possible.
- **Results:** submission, points, advantages, decision or walkover. The winner moves to the next fight, and a result can be undone while the next fight has not happened.
- **Podium:** medals per category and academy ranking (gold 9, silver 3, bronze 1).
- **Access:** anyone can view. Only the administrator can change data.

## Tech stack

| Part | Technology |
| --- | --- |
| Back end | C#, .NET 10, ASP.NET Core Web API |
| Database | MySQL, with handwritten SQL through Dapper |
| Front end | HTML, CSS and JavaScript modules, no framework |
| Tests | xUnit: bracket rules, plus the whole API running against a real database |
| Automation | GitHub Actions tests every push on MySQL and TiDB, and checks the Docker image |

## Project structure

```text
web/
├── Banco/         tables, first data and database connection
├── Models/        classes that mirror the tables, and what the API receives
├── Repositories/  all the SQL
├── Services/      rules: brackets, results, passwords
├── Controllers/   API addresses
└── wwwroot/       the screens
testes/            automated tests
console/           the original console version
docs/              screenshots and the guide (Portuguese)
```

## Run locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and MySQL.

```bash
# Only once: save your MySQL password outside the project
dotnet user-secrets set "ConnectionStrings:Banco" "Server=localhost;User=root;Password=YOUR_PASSWORD;Database=jiujitsu" --project web

dotnet run --project web
```

Open http://localhost:5080. The database, the tables and the sample data are created on the first run. To edit, sign in with `admin` / `faixa-preta` (this password only exists on your computer, not on a hosted site).

Run the tests:

```bash
# Windows PowerShell: $env:TESTE_BANCO="Server=localhost;User=root;Password=YOUR_PASSWORD"
export TESTE_BANCO="Server=localhost;User=root;Password=YOUR_PASSWORD"
dotnet test testes
```

## Deploy

The `Dockerfile` works on any host that runs containers, and [`render.yaml`](render.yaml) is ready for Render. Two settings are required:

| Variable | Value |
| --- | --- |
| `ConnectionStrings__Banco` | `Server=...;Port=...;User=...;Password=...;Database=jiujitsu;SslMode=VerifyFull` |
| `Admin__Senha` | the administrator password |

## Guide

[docs/guia.md](docs/guia.md) explains, in Portuguese, how the console version became this one.

## License

The font Archivo is under the SIL Open Font License ([details](web/wwwroot/fontes/LICENCA.txt)).
