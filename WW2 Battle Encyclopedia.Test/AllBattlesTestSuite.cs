using System.Reflection;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Provides both a standalone console test runner entry point (rendering colorized asterisk boxes via the Decorator pattern)
/// and an xUnit meta-test verifying that all test suites in the assembly are properly discoverable.
/// </summary>
public class AllBattlesTestSuite
{
    /// <summary>
    /// Console entry point that discovers and executes every <see cref="FactAttribute"/> and <see cref="TheoryAttribute"/>
    /// test method in this test assembly, rendering each result in a colorized asterisk box.
    /// </summary>
    /// <param name="args">Command-line arguments passed to the test runner executable.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous execution of the full test suite.</returns>
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var testClasses = DiscoverTestClasses();

        Console.WriteLine("=== WW2 Battle Encyclopedia - Console Test Runner ===\n");

        int testNumber = 1;
        int passedCount = 0;
        int failedCount = 0;

        foreach (Type testClass in testClasses)
        {
            var testMethods = testClass.GetMethods()
                .Where(m => m.GetCustomAttributes(typeof(FactAttribute), inherit: true).Any() ||
                            m.GetCustomAttributes(typeof(TheoryAttribute), inherit: true).Any())
                .OrderBy(m => m.Name);

            foreach (MethodInfo method in testMethods)
            {
                var inlineDataAttrs = method.GetCustomAttributes<InlineDataAttribute>().ToList();
                var parameterSets = inlineDataAttrs.Count > 0
                    ? inlineDataAttrs.Select(a => a.GetData(method)).SelectMany(x => x).ToList()
                    : new List<object?[]> { null! };

                foreach (object?[]? parameters in parameterSets)
                {
                    object? instance = Activator.CreateInstance(testClass);
                    string paramSuffix = parameters is { Length: > 0 }
                        ? $"({string.Join(", ", parameters.Select(p => p is null ? "null" : $"\"{p}\""))})"
                        : "";
                    string displayTitle = $"Test {testNumber}: {testClass.Name}.{method.Name}{paramSuffix}";

                    bool passed = false;
                    string statusText;

                    try
                    {
                        // Temporarily silence inner Console.WriteLine calls so only the runner's decorated boxes appear
                        var originalOut = Console.Out;
                        Console.SetOut(TextWriter.Null);
                        try
                        {
                            object? result = method.Invoke(instance, parameters);
                            if (result is Task task)
                                await task;
                        }
                        finally
                        {
                            Console.SetOut(originalOut);
                        }

                        passed = true;
                        passedCount++;
                        statusText = "PASSED";
                    }
                    catch (TargetInvocationException tie)
                    {
                        failedCount++;
                        statusText = $"FAILED: {tie.InnerException?.Message ?? tie.Message}";
                    }
                    catch (Exception ex)
                    {
                        failedCount++;
                        statusText = $"FAILED: {ex.Message}";
                    }

                    // Render colored rectangular asterisk box using the Decorator pattern
                    ITestReportComponent box = new PlainTestResult(
                        testName: displayTitle,
                        passed: passed,
                        details: $"* Result: {statusText}"
                    );
                    box = new AsteriskBoxDecorator(box, width: 88);
                    box = new ConsoleColorDecorator(box, passed ? ConsoleColor.Green : ConsoleColor.Red);
                    box.Render();
                    Console.WriteLine();

                    testNumber++;
                }
            }
        }

        // Render final summary box
        bool allPassed = failedCount == 0;
        ITestReportComponent summary = new PlainTestResult(
            testName: "FINAL TEST SUITE SUMMARY",
            passed: allPassed,
            details: $"* Total: {passedCount + failedCount} | Passed: {passedCount} | Failed: {failedCount}"
        );
        summary = new AsteriskBoxDecorator(summary, width: 88);
        summary = new ConsoleColorDecorator(summary, allPassed ? ConsoleColor.Cyan : ConsoleColor.Red);
        summary.Render();

        Environment.ExitCode = allPassed ? 0 : 1;

        if (!Console.IsInputRedirected)
        {
            Console.WriteLine("\nPress any key to close...");
            Console.ReadKey(intercept: true);
        }
    }

    /// <summary>
    /// Verifies via reflection that at least one xUnit test class containing <see cref="FactAttribute"/>
    /// or <see cref="TheoryAttribute"/> methods is discoverable in the test assembly.
    /// </summary>
    [Fact(DisplayName = "Verify All Test Suites Are Discoverable")]
    public void VerifySuiteDiscovery_AllTestsRegistered()
    {
        var testClasses = DiscoverTestClasses();
        Assert.NotEmpty(testClasses);
    }

    /// <summary>
    /// Discovers all non-abstract test classes (excluding <see cref="AllBattlesTestSuite"/> itself)
    /// that contain at least one xUnit test method, sorted alphabetically by class name.
    /// </summary>
    /// <returns>An ordered list of discovered test <see cref="Type"/> definitions.</returns>
    private static List<Type> DiscoverTestClasses()
    {
        return Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t != typeof(AllBattlesTestSuite))
            .Where(t => t.GetMethods().Any(m =>
                m.GetCustomAttributes(typeof(FactAttribute), inherit: true).Any() ||
                m.GetCustomAttributes(typeof(TheoryAttribute), inherit: true).Any()))
            .OrderBy(t => t.Name)
            .ToList();
    }
}