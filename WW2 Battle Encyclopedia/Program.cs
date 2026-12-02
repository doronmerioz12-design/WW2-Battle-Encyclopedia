using ww2_book_project;
using ww2_book_project.data;
using ww2_book_project.services;

namespace ww2_book_project;


/// <summary>
/// Serves as the application entry point and composition root for the WW2 Battle Encyclopedia.
/// </summary>
public static class Program
{
    
    /// <summary>
    /// Initializes infrastructure dependencies (HTTP client, SQLite repository, and Wikipedia client),
    /// ensures the local database schema exists, and starts the interactive console loop.
    /// </summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    /// <returns>A <see cref="Task"/> representing the lifetime of the interactive console session.</returns>
    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        using var httpClient = new HttpClient();
        await using var repository = new SqliteBattleRepository();
        await repository.InitializeAsync(cts.Token);
        
        

        IWikipediaBattleClient wikiClient = new WikipediaBattleClient(httpClient);
        var engine = new BattleEncyclopediaEngine(repository, wikiClient);

        await engine.RunInteractiveLoopAsync(cts.Token);
    }
    
    
}