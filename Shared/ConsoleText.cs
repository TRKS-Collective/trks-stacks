using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Common;

namespace TrksStacks.Shared;

/// <summary>
/// A coloured text for the server console, with sections and the TRKS logo in a frame. It is written past the logger, because that puts date
/// and type in front and has no colours. The log file gets the same text without colours.
/// Use the characters in Symbols freely, consoles that cannot show them get simple ones.
/// </summary>
public class ConsoleText
{
    // The 16 console colours have no orange, dark yellow is the closest one.
    public const ConsoleColor Orange = ConsoleColor.DarkYellow, Violet = ConsoleColor.Magenta, Cyan = ConsoleColor.Cyan;
    public const ConsoleColor Main = ConsoleColor.White, Quiet = ConsoleColor.Gray;
    public const ConsoleColor Good = ConsoleColor.Green, Warning = ConsoleColor.Yellow, Bad = ConsoleColor.Red;

    public const string Check = "✓", Dot = "·";
    private const string SectionMark = "◆";

    /// <summary>Between the borders of the frame. Rules are as wide as the whole frame.</summary>
    private const int FrameWidth = 70;

    private const string FullLogo =
        """
        ████████╗██████╗ ██╗  ██╗███████╗
        ╚══██╔══╝██╔══██╗██║ ██╔╝██╔════╝
           ██║   ██████╔╝█████╔╝ ███████╗
           ██║   ██╔══██╗██╔═██╗ ╚════██║
           ██║   ██║  ██║██║  ██╗███████║
           ╚═╝   ╚═╝  ╚═╝╚═╝  ╚═╝╚══════╝
        """;

    // The same for consoles that cannot show the characters above.
    private const string PlainLogo =
        """
         _____ ____  _  ______
        |_   _|  _ \| |/ / ___|
          | | | |_) | ' /\___ \
          | | |  _ <| . \ ___) |
          |_| |_| \_\_|\_\____/
        """;

    // Every special character that this class or its callers use, and what plain consoles show.
    private static readonly Dictionary<char, char> Symbols = new()
    {
        ['╔'] = '+', ['╗'] = '+', ['╚'] = '+', ['╝'] = '+', ['═'] = '=', ['║'] = '|', ['─'] = '-', ['█'] = '#',
        ['◆'] = '#', ['✓'] = '+', ['•'] = '|', ['·'] = '-'
    };

    private static readonly ConsoleColor[] LogoColors = [ConsoleColor.Yellow, Violet, Cyan];

    private enum Kind { Text, Framed, FrameTop, FrameBottom, Rule, DoubleRule }

    private sealed record TextLine(Kind Kind, List<(string Text, ConsoleColor? Color)> Parts);

    private readonly List<TextLine> lines = new();
    private bool hasBanner;

    public ConsoleText Line() => AddLine(Kind.Text);

    /// <summary>Adds to the last line.</summary>
    public ConsoleText Add(string text, ConsoleColor? color = null)
    {
        lines[^1].Parts.Add((text, color));
        return this;
    }

    /// <summary>The logo in its frame goes above all lines.</summary>
    public ConsoleText Banner()
    {
        hasBanner = true;
        return this;
    }

    /// <summary>An empty line if something is above, the heading and a rule below.</summary>
    public ConsoleText Section(string heading) => (hasBanner || lines.Count > 0 ? Line() : this).Line().Add($" {SectionMark} {heading}", Orange).Rule();

    public ConsoleText Rule(bool isDouble = false) => AddLine(isDouble ? Kind.DoubleRule : Kind.Rule);

    /// <summary>A line with two texts at the left and right end of the rules.</summary>
    public ConsoleText Ends(string left, ConsoleColor leftColor, string right, ConsoleColor rightColor)
        => Line().Add($"   {left}".PadRight(Math.Max(left.Length + 5, FrameWidth + 3 - right.Length)), leftColor).Add(right, rightColor);

    /// <param name="logo">"full", "plain" or "off". Anything else takes the full logo if the console can show it.</param>
    public void Print(ILogger logger, string? logo)
    {
        // This type goes into server-main.log, but not into the console.
        logger.StoryEvent("{0}", "TRKS-Collective\n" + string.Join('\n', Build(logo, logo == "plain", int.MaxValue).Select(line => string.Concat(line.Select(part => part.Text)))));

        Encoding? original = null;
        try
        {
            bool isPlain = logo == "plain" || !CanShowSymbols() && !TryUseUtf8(force: logo == "full", out original) && logo != "full";
            Write(Build(logo, isPlain, WindowWidth()));
        }
        catch (Exception e)
        {
            // For example a service without a console. The text is in the log file.
            logger.VerboseDebug("Could not write to the console: {0}", e.Message);
        }
        finally
        {
            if (original != null) Console.OutputEncoding = original;
        }
    }

    private ConsoleText AddLine(Kind kind)
    {
        lines.Add(new(kind, new()));
        return this;
    }

    private static bool CanShowSymbols()
    {
        var encoding = Console.OutputEncoding;
        string text = string.Concat(Symbols.Keys);
        return encoding.GetString(encoding.GetBytes(text)) == text;
    }

    /// <summary>
    /// Windows consoles can show the logo, but usually not in the encoding they start with. Text that is already there stays as it is.
    /// Output that goes into another program is left alone, because only that program knows which encoding it expects.
    /// </summary>
    private static bool TryUseUtf8(bool force, out Encoding? original)
    {
        original = null;
        if (!OperatingSystem.IsWindows() || Console.IsOutputRedirected && !force) return false;

        var before = Console.OutputEncoding;
        Console.OutputEncoding = new UTF8Encoding(false);
        original = before;
        return true;
    }

    /// <summary>Hosting panels and services often do not say how wide they are. Then there is no limit.</summary>
    private static int WindowWidth()
    {
        try
        {
            return Console.IsOutputRedirected || Console.WindowWidth <= 0 ? int.MaxValue : Console.WindowWidth;
        }
        catch (Exception)
        {
            return int.MaxValue;
        }
    }

    private static List<TextLine> BannerLines(string logo)
    {
        var banner = new List<TextLine>();
        void Add(string text, ConsoleColor color) => banner.Add(new(Kind.Framed, [(text == "" ? "" : "   " + text, color)]));

        string[] letters = logo.ReplaceLineEndings("\n").Split('\n');
        banner.Add(new(Kind.FrameTop, []));
        Add("", Quiet);
        // The letters go through the colours of the logo from top to bottom.
        for (int i = 0; i < letters.Length; i++) Add(letters[i], LogoColors[i * LogoColors.Length / letters.Length]);
        Add("", Quiet);
        Add("C O L L E C T I V E", Main);
        Add("DEVELOPMENT  •  MODDING  •  CREATION", Quiet);
        Add("", Quiet);
        Add("VINTAGE STORY  /  SERVER MOD ECOSYSTEM", Quiet);
        banner.Add(new(Kind.FrameBottom, []));
        return banner;
    }

    /// <summary>All lines as they appear. A window that is too narrow for the frame gets the logo without it and shorter rules.</summary>
    private IEnumerable<List<(string Text, ConsoleColor? Color)>> Build(string? logo, bool isPlain, int width)
    {
        var all = hasBanner && logo != "off" ? BannerLines(isPlain ? PlainLogo : FullLogo).Concat(lines) : lines;

        // Some consoles start a new line when the last column is used.
        bool hasFrame = width > FrameWidth + 3;
        int ruleWidth = Math.Min(FrameWidth + 2, Math.Max(width - 2, 1));
        foreach (var (kind, parts) in all)
        {
            if (kind is Kind.FrameTop or Kind.FrameBottom && !hasFrame) continue;
            List<(string Text, ConsoleColor? Color)> line = kind switch
            {
                Kind.FrameTop => [($" ╔{new string('═', FrameWidth)}╗", Orange)],
                Kind.FrameBottom => [($" ╚{new string('═', FrameWidth)}╝", Orange)],
                Kind.Framed when hasFrame => [(" ║", Orange), .. parts, (new string(' ', FrameWidth - parts.Sum(part => part.Text.Length)) + "║", Orange)],
                Kind.Rule => [(" " + new string('─', ruleWidth), Quiet)],
                Kind.DoubleRule => [(" " + new string('═', ruleWidth), Orange)],
                _ => parts
            };
            yield return isPlain ? line.Select(part => (string.Concat(part.Text.Select(letter => Symbols.GetValueOrDefault(letter, letter))), part.Color)).ToList() : line;
        }
    }

    private static void Blank()
    {
        Console.ResetColor();
        Console.Write(' ');
    }

    private static void Write(IEnumerable<List<(string Text, ConsoleColor? Color)>> lines)
    {
        // The console is locked by this object, so no line of another thread gets in between.
        lock (Console.Out)
        {
            try
            {
                Blank();
                Console.WriteLine();
                foreach (var line in lines)
                {
                    // Some hosting panels leave out lines without any character.
                    if (line.Count == 0) Blank();
                    foreach (var (text, color) in line)
                    {
                        if (color == null) Console.ResetColor();
                        else Console.ForegroundColor = color.Value;
                        Console.Write(text);
                    }
                    Console.WriteLine();
                }
                Blank();
                Console.WriteLine();
            }
            finally
            {
                Console.ResetColor();
            }
        }
    }
}
