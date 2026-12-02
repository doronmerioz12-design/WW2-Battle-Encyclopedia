# <img src="assets/ww2-encyclopedia-icon.jpg" alt="WW2 Battle Encyclopedia Icon" width="48" height="48" align="absmiddle" /> WW2 Battle Encyclopedia

An interactive C# / .NET console encyclopedia for exploring World War II battles, military operations, and key commanders—powered by live Wikipedia API parsing and backed by a local SQLite cache.

> **About This Project**  
> I am a student at **The Hebrew University of Jerusalem**. I built this project after independently learning **C#** and the **.NET** ecosystem to put modern language features, clean software architecture, classic design patterns, database persistence, and automated unit testing into practice in a real-world application.

---

## Key Features

- **Live Wikipedia Integration** — Searches and parses English Wikipedia articles using the MediaWiki Action API (`list=search`, `prop=revisions`, automatic redirect following) and fetches commander biographical summaries in parallel via the Wikipedia REST Summary API.
- **Smart Alias & Multi-Candidate Resolution** — Recognizes historical codenames and nicknames (such as `Case Blue` / `Fall Blau`, `D-Day` / `Overlord`, `Barbarossa`, `Case Yellow`, `Case White`, `Market Garden`, `Pearl Harbor`, `Dunkirk`, `Torch`, `Bagration`) and falls back across ranked search candidates when queries are ambiguous.
- **Custom Wikitext Sanitizer** — Extracts balanced nested template blocks (`{{...}}`), preserves numeric thousand separators (e.g., `180,000`), converts Wikipedia date and unit templates, expands military casualty abbreviations (`KIA`, `WIA`, `MIA`, `POW`), and strips references, footnotes, and raw markup.
- **Local SQLite Cache (Cache-Aside)** — Persists fetched battles and commanders in a local `ww2_battles.db` SQLite database via Entity Framework Core so repeated lookups are instantaneous.
- **Interactive Console UI** — Displays word-wrapped, colorized asterisk boxes for belligerents, dates, force strength, front/location, casualties, outcome, commanders & leaders, and next major battle navigation, plus a `list` command for browsing cached battles.
- **Dual Test Execution** — Run the full automated test suite either via standard xUnit (`dotnet test`) or via a standalone console test runner executable that renders colorized asterisk-boxed test reports.

---

## Tech Stack & Tools

| Category | Technology / Tool |
| --- | --- |
| **Language & Runtime** | C# on `.NET 11` (`net11.0`), nullable reference types, immutable `record` types, `async`/`await`, `Task.WhenAll`, `CancellationToken`, `IAsyncDisposable` |
| **Database & ORM** | SQLite + Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite 11.0.0`) |
| **APIs & Serialization** | `HttpClient`, `System.Text.Json`, MediaWiki Action API & Wikipedia REST v1 Summary API |
| **Testing & Mocking** | `xUnit 2.9.3`, `Moq 4.21.0`, custom in-memory `HttpMessageHandler` stub, `coverlet.collector` |
| **Documentation** | Full English XML documentation comments (`///`) verified with `GenerateDocumentationFile=true` (0 warnings) |

---

## Software Architecture & Design Patterns

This project was intentionally structured to apply classic object-oriented design patterns and clean architectural boundaries:

### 1. Strategy Pattern — Wikitext Infobox Parsing
- **Files:** `services/Parsing/IBattleParserStrategy.cs`, `MilitaryInfoboxParserStrategy.cs`, `OperationOrCampaignParserStrategy.cs`
- **How it works:** Wikipedia articles use different infobox templates and parameter names depending on whether an entry describes a pitched battle (`{{Infobox military conflict}}`) or a strategic operation/campaign (`{{Infobox military operation}}` with fields like `executed`, `theater`, `units1`, `losses1`, `leaders1`). `WikipediaBattleClient` holds a sequence of `IBattleParserStrategy` implementations and dynamically selects the first strategy whose `CanParse(wikiText)` succeeds, making it trivial to add new article parsers without modifying the client.

### 2. Decorator Pattern — Test Report Rendering
- **Files:** `WW2 Battle Encyclopedia.Test/TestReportDecorators.cs`, `AllBattlesTestSuite.cs`
- **How it works:** Test execution results implement `ITestReportComponent` (`PlainTestResult`). Visual enhancements are layered dynamically at runtime through `TestReportDecorator` subclasses:
  - `AsteriskBoxDecorator` wraps the report in a horizontal asterisk (`*`) frame.
  - `ConsoleColorDecorator` applies foreground/background console colors and restores the original colors safely in a `finally` block.

### 3. Repository Pattern — Data Access Abstraction
- **Files:** `data/IBattleRepository.cs`, `SqliteBattleRepository.cs`, `BattleDbContext.cs`
- **How it works:** All Entity Framework Core and SQLite operations are encapsulated behind `IBattleRepository`. The core application engine never depends directly on `DbContext`, allowing seamless substitution with `Moq` stubs in unit tests.

### 4. Cache-Aside Pattern — Local Database Caching
- **Files:** `engine/BattleEncyclopediaEngine.cs`
- **How it works:** `LoadBattleAsync` normalizes the user query and checks `IBattleRepository` first. On a **cache hit**, the local SQLite record is returned immediately with zero network calls. On a **cache miss**, `IWikipediaBattleClient` fetches and parses the battle from Wikipedia, and the engine writes the result back to SQLite before returning it.

### 5. Dependency Injection & Composition Root
- **Files:** `Program.cs`
- **How it works:** All concrete infrastructure dependencies (`HttpClient`, `SqliteBattleRepository`, `WikipediaBattleClient`, and `BattleEncyclopediaEngine`) are constructed and wired once at the application entry point (`Program.Main`), while internal components depend only on abstractions (`IBattleRepository`, `IWikipediaBattleClient`, `IBattleParserStrategy`).

### 6. Clean Model Separation (DTOs, Domain Records, and Persistence Entities)
- **API DTOs:** `models/WikipediaDtos.cs` — maps raw MediaWiki JSON payloads via `[JsonPropertyName]`.
- **Intermediate Parse Model:** `ParsedBattleData` — decouples Wikitext extraction from commander REST enrichment.
- **Immutable Domain Models:** `models/BattleInfo.cs`, `models/CommanderProfile.cs` — read-only C# `record` types passed throughout the app.
- **Persistence Entities:** `data/BattleEntity.cs`, `data/CommanderEntity.cs` — EF Core tables for SQLite storage.

### 7. Extension Methods
- **Files:** `engine/BattleExtensions.cs`
- **How it works:** Provides fluent helper methods (`NormalizeQuery()` on `string` and `FormatAnswer(BattleQuestionOption)` on `BattleInfo`) to keep query normalization and display formatting concise and testable.

---

## Project Structure

```text
ConsoleApp1/
├── ConsoleApp1.slnx
├── README.md
├── assets/
│   └── ww2-encyclopedia-icon.jpg               # Project header icon for README.md
├── WW2 Battle Encyclopedia/
│   ├── Program.cs                              # Composition root & application entry point
│   ├── data/
│   │   ├── BattleDbContext.cs                  # EF Core SQLite DbContext
│   │   ├── BattleEntity.cs                     # SQLite Battles table entity
│   │   ├── CommanderEntity.cs                  # SQLite Commanders table entity
│   │   ├── IBattleRepository.cs                # Persistence abstraction
│   │   └── SqliteBattleRepository.cs           # EF Core repository implementation
│   ├── engine/
│   │   ├── BattleEncyclopediaEngine.cs         # Cache-Aside orchestration & interactive console loop
│   │   └── BattleExtensions.cs                 # Query normalization & answer formatting extensions
│   ├── models/
│   │   ├── BattleInfo.cs                       # Immutable battle domain record
│   │   ├── BattleQuestionOption.cs             # Interactive menu option enum
│   │   ├── CommanderProfile.cs                 # Immutable commander profile record
│   │   └── WikipediaDtos.cs                    # MediaWiki & REST JSON DTO records
│   └── services/
│       ├── IWikipediaBattleClient.cs           # Wikipedia client abstraction
│       ├── WikipediaBattleClient.cs            # Alias map, search fallback, redirects & parallel commander fetch
│       └── Parsing/
│           ├── IBattleParserStrategy.cs        # Strategy interface & ParsedBattleData record
│           ├── MilitaryInfoboxParserStrategy.cs
│           ├── OperationOrCampaignParserStrategy.cs
│           └── WikitextCleaner.cs              # Balanced template extractor & Wikitext sanitizer
└── WW2 Battle Encyclopedia.Test/
    ├── AllBattlesTestSuite.cs                  # Reflection-based console runner & suite discovery check
    ├── TestReportDecorators.cs                 # Decorator pattern for colored asterisk test boxes
    ├── BattleEncyclopediaEngineTests.cs        # Cache hit/miss & normalization tests (Moq)
    ├── BattleExtensionsTests.cs                # Query normalization & answer formatting tests
    ├── MilitaryInfoboxParserStrategyTests.cs   # Standard, Case Blue & multi-phase infobox tests
    ├── OperationOrCampaignParserStrategyTests.cs
    ├── WikipediaBattleClientTests.cs           # Alias & fallback tests with StubHttpMessageHandler
    └── WikitextCleanerTests.cs                 # Nested template, date, number & KIA/WIA/MIA/POW tests
```

---

## Getting Started

### Prerequisites
- [.NET 11 SDK](https://dotnet.microsoft.com/) (or compatible SDK matching `TargetFramework` in the `.csproj` files)
- Internet access for fetching uncached battles from Wikipedia (cached battles work locally from `ww2_battles.db`)

### Build the Solution
```bash
dotnet build "ConsoleApp1.slnx"
```

### Run the Application
```bash
dotnet run --project "WW2 Battle Encyclopedia/WW2 Battle Encyclopedia.csproj"
```

Example session:
```text
=== WW2 Battle Encyclopedia ===

Enter a WW2 battle name (or type 'list' for cached battles, 'exit' to quit):
> case blue
Searching...

--- Case Blue ---
1. Belligerents
2. Date
3. Strength
4. Front / Location
5. Casualties
6. Result
7. Commanders & Leaders
8. Next Major Battle
9. Back to Search
Select an option (1-9): 2

************************************
* Date: 28 June – 24 November 1942 *
************************************
```

### Run the Automated Test Suite

Run via standard **xUnit** (`30` tests across `7` test classes):
```bash
dotnet test "WW2 Battle Encyclopedia.Test/WW2 Battle Encyclopedia.Test.csproj"
```

Or run the **standalone console test runner** with colorized Decorator-pattern asterisk boxes:
```bash
dotnet run --project "WW2 Battle Encyclopedia.Test/WW2 Battle Encyclopedia.Test.csproj"
```

---

## Author

Developed as an independent self-study C# / .NET project by a student at **The Hebrew University of Jerusalem**.
