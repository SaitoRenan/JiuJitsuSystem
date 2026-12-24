# Jiu-Jitsu System

[![Testes](https://github.com/SaitoRenan/JiuJitsuSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/SaitoRenan/JiuJitsuSystem/actions/workflows/ci.yml)

A web system that runs a Brazilian Jiu-Jitsu championship from start to finish: athletes sign up and pay online, the organizer builds the event, the scoring table runs each mat, and the public follows the fights live. Built with C#, ASP.NET Core and MySQL.

**[Open the live demo](https://jiujitsu-system.onrender.com)**. It runs on a free plan, so the first visit can take about a minute. Click **Entrar** and choose who you want to be: **Atleta**, **Mesa do tatame** (scoring table) or **Organização** (organizer). Everything goes back to the sample data when the demo restarts, so feel free to change anything.

![Home page with the current championship](docs/inicio.png)

| The athlete signs up | The organizer follows a checklist |
| --- | --- |
| ![Registration](docs/inscricao.png) | ![Organizer checklist](docs/organizar.png) |

| The scoring table runs the mat | The bracket fills itself in |
| --- | --- |
| ![Scoreboard and clock](docs/mesa.png) | ![Bracket](docs/chave.png) |

![An athlete's next fight, on a phone](docs/celular.png)

## What it does

**For the athlete**

- Create an account and register yourself, your children or your students.
- The system shows only the categories that match the athlete's age, sex, belt and weight, and suggests the right one.
- Pay with a Pix code and follow the confirmation. Fix the category until the deadline.
- See the next fight: mat, expected time, opponent and how many fights are left before it.

**For the organizer**

- Create a championship as a draft, with venue, days, mats, deadline, price and rules, and publish it when it is ready.
- Create all the categories at once from the rulebook table (4 to 56+ years, nine belts, weight limits and fight time), then edit any of them.
- Confirm payments, move or remove athletes, merge categories that have only one person, and export to a spreadsheet.
- Draw the brackets. Teammates are placed as far apart as possible, and every fight gets a mat, an order and an expected time, with rest between fights.

**For the scoring table**

- Weigh-in: whoever is over the limit is disqualified and the opponent wins by walkover.
- Scoreboard with clock, points, advantages and penalties. It suggests the winner, and the winner moves to the next fight.
- Undo a result or move a fight to another mat.

**For everyone**

- Live scores, brackets to share or print, podium, academy ranking and each athlete's record.
- Phone number, weight and date of birth are never sent to the public.

## Versions

| Version | Where | What it is |
| --- | --- | --- |
| Console | [`console/`](console) | The original college project |
| 1 | [`versao-1`](https://github.com/SaitoRenan/JiuJitsuSystem/tree/versao-1) branch | First web version: only the administrator registers athletes |
| 2 | this branch | The whole championship, with accounts for athletes and staff |

If you already ran version 1 on your computer, version 2 keeps the old tables in the database with `v1_` at the start of their names.

## Tech stack

| Part | Technology |
| --- | --- |
| Back end | C#, .NET 10, ASP.NET Core Web API |
| Database | MySQL, with handwritten SQL through Dapper |
| Front end | HTML, CSS and JavaScript modules, no framework |
| Tests | xUnit: bracket and schedule rules, plus the whole API running against a real database |
| Automation | GitHub Actions tests every push on MySQL and TiDB, and checks the Docker image |

## Project structure

```text
web/
├── Banco/         tables, first data and database connection
├── Models/        classes that mirror the tables, and what the API receives
├── Repositories/  all the SQL
├── Services/      rules: registration, brackets, schedule, results, accounts
├── Controllers/   API addresses
└── wwwroot/       the screens
testes/            automated tests
demo/              image of the online demo: the site and the database together
console/           the original console version
docs/              screenshots and the guide (Portuguese)
```

## Run locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and MySQL.

```bash
dotnet run --project web
```

Open http://localhost:5080. The first time, the page asks for your MySQL password and saves it in .NET user secrets, outside the project. Then it creates the database, the tables and the sample data. To organize, sign in with `admin` / `faixa-preta` (this password only exists on your computer, not on a hosted site).

Run the tests:

```bash
# Windows PowerShell: $env:TESTE_BANCO="Server=localhost;User=root;Password=YOUR_PASSWORD"
export TESTE_BANCO="Server=localhost;User=root;Password=YOUR_PASSWORD"
dotnet test testes
```

## Deploy

The online demo uses [`demo/Dockerfile`](demo/Dockerfile), which brings its own database and loses changes when it restarts.

For real use, the `Dockerfile` in the root works on any host that runs containers, and [`render.yaml`](render.yaml) is ready for Render. Two settings are required:

| Variable | Value |
| --- | --- |
| `ConnectionStrings__Banco` | `Server=...;Port=...;User=...;Password=...;Database=jiujitsu;SslMode=VerifyFull` |
| `Admin__Senha` | the administrator password |

## Guide

[docs/guia.md](docs/guia.md) explains, in Portuguese, how the console version became this one.

## License

The font Archivo is under the SIL Open Font License ([details](web/wwwroot/fontes/LICENCA.txt)).
