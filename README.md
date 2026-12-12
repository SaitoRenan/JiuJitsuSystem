# JiuJitsuSystem

A C# console application for organizing Brazilian Jiu-Jitsu competition data. The project models athletes, academies, weight categories and match brackets, then displays the generated information and exports selected records to CSV files.

## Features

- Represents athletes, academies, weight categories and brackets using C# classes.
- Includes sample data for 48 athletes across four academies.
- Assigns athletes to weight categories based on their registered weight.
- Groups athletes by category and belt rank to generate match pairings.
- Handles bracket byes when a group does not have a power-of-two number of athletes.
- Uses generic repository, controller, service and view classes to organize registration, display and CSV export operations.
- Exports academy, athlete and category lists to CSV files.

## Tech stack

- C#
- .NET 10
- .NET console application
- Object-oriented programming
- Generics and LINQ
- CSV file export

## Project structure

```text
JiuJitsuSystem/
├── Controll/
│   └── GenericController.cs
├── Models/
│   ├── Academia.cs
│   ├── Atleta.cs
│   ├── Categoria.cs
│   └── Chaves.cs
├── Repository/
│   └── GenericRepository.cs
├── Service/
│   └── GenericService.cs
├── View/
│   ├── AtletaView.cs
│   └── GenericView.cs
├── Program.cs
├── ProvaCampJiu.csproj
└── ProvaCampJiu.sln
```

## Run locally

1. Install the .NET 10 SDK.
2. Clone this repository.
3. Open `ProvaCampJiu.sln` in JetBrains Rider or another compatible IDE.
4. Build and run the console application.

You can also run it from a terminal in the project directory:

```bash
dotnet run
```

## Output

When the application runs, it displays the generated match pairings and exports the following CSV files to the application's working directory:

- `academias.csv`
- `atletas.csv`
- `categorias.csv`

## Current scope and limitations

- The application currently uses sample data initialized in `Program.cs`.
- Repository data is stored in memory; there is no database or persistent data layer.
- The project is a console application, not a web application or REST API.
- Bracket generation and category assignment are educational implementations and should be reviewed and validated before being used in a real competition.
- The project does not currently include an automated test suite.

## Future improvements

- Add interactive athlete and academy registration.
- Persist data using a relational database.
- Improve validation for athlete data and category boundaries.
- Expand bracket progression to support multiple competition rounds and recorded results.
- Add automated unit tests.

## Author

Renan Saito

GitHub: [@SaitoRenan](https://github.com/SaitoRenan)
