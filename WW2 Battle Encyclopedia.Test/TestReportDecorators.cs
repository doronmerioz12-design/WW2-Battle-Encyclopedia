namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Defines the component contract for rendering test execution reports using the Decorator design pattern.
/// </summary>
public interface ITestReportComponent
{
    /// <summary>
    /// Renders the test report content to the console output.
    /// </summary>
    void Render();
}

/// <summary>
/// Concrete component that holds and renders a plain-text test title, pass/fail status, and detail summary.
/// </summary>
public class PlainTestResult : ITestReportComponent
{
    private readonly string _testName;
    private readonly bool _passed;
    private readonly string _details;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlainTestResult"/> class.
    /// </summary>
    /// <param name="testName">The display name of the executed test.</param>
    /// <param name="passed"><see langword="true"/> if the test passed; otherwise, <see langword="false"/>.</param>
    /// <param name="details">A human-readable English summary describing the test result or verified behavior.</param>
    public PlainTestResult(string testName, bool passed, string details)
    {
        _testName = testName;
        _passed = passed;
        _details = details;
    }

    /// <summary>
    /// Writes the formatted status tag, test name, and detail lines to standard console output.
    /// </summary>
    public void Render()
    {
        string status = _passed ? "PASS" : "FAIL";
        Console.WriteLine($"[{status}] {_testName}");
        Console.WriteLine(_details);
    }
}

/// <summary>
/// Base decorator that wraps an <see cref="ITestReportComponent"/> and delegates rendering to it,
/// enabling composable visual enhancements such as borders and console colors.
/// </summary>
public abstract class TestReportDecorator : ITestReportComponent
{
    /// <summary>
    /// Gets the wrapped inner <see cref="ITestReportComponent"/> instance.
    /// </summary>
    protected readonly ITestReportComponent Inner;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestReportDecorator"/> class wrapping the specified component.
    /// </summary>
    /// <param name="inner">The inner report component to decorate.</param>
    protected TestReportDecorator(ITestReportComponent inner)
    {
        Inner = inner;
    }

    /// <summary>
    /// Delegates rendering to the wrapped <see cref="Inner"/> component.
    /// </summary>
    public virtual void Render() => Inner.Render();
}

/// <summary>
/// Concrete decorator that frames the inner test report with top and bottom borders made of asterisks (<c>*</c>).
/// </summary>
public class AsteriskBoxDecorator : TestReportDecorator
{
    private readonly int _width;

    /// <summary>
    /// Initializes a new instance of the <see cref="AsteriskBoxDecorator"/> class.
    /// </summary>
    /// <param name="inner">The inner report component to enclose in an asterisk border.</param>
    /// <param name="width">The border width in characters (clamped to a minimum of 40).</param>
    public AsteriskBoxDecorator(ITestReportComponent inner, int width = 76) : base(inner)
    {
        _width = Math.Max(40, width);
    }

    /// <summary>
    /// Prints a horizontal asterisk border above and below the rendered inner component.
    /// </summary>
    public override void Render()
    {
        string border = new('*', _width);
        Console.WriteLine(border);
        base.Render();
        Console.WriteLine(border);
    }
}

/// <summary>
/// Concrete decorator that applies a foreground and optional background <see cref="ConsoleColor"/>
/// while rendering the inner test report, restoring the previous console colors afterward.
/// </summary>
public class ConsoleColorDecorator : TestReportDecorator
{
    private readonly ConsoleColor _foreground;
    private readonly ConsoleColor? _background;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConsoleColorDecorator"/> class.
    /// </summary>
    /// <param name="inner">The inner report component to colorize.</param>
    /// <param name="foreground">The console foreground color applied during rendering.</param>
    /// <param name="background">An optional console background color applied during rendering.</param>
    public ConsoleColorDecorator(
        ITestReportComponent inner,
        ConsoleColor foreground,
        ConsoleColor? background = null) : base(inner)
    {
        _foreground = foreground;
        _background = background;
    }

    /// <summary>
    /// Applies the configured console colors, renders the inner report, and guarantees color restoration.
    /// </summary>
    public override void Render()
    {
        ConsoleColor prevFg = Console.ForegroundColor;
        ConsoleColor prevBg = Console.BackgroundColor;

        try
        {
            Console.ForegroundColor = _foreground;
            if (_background.HasValue)
                Console.BackgroundColor = _background.Value;

            base.Render();
        }
        finally
        {
            Console.ForegroundColor = prevFg;
            Console.BackgroundColor = prevBg;
        }
    }
}