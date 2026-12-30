using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Common;

namespace TrksStacks.Shared;

/// <summary>
/// A coloured text with the TRKS logo for the server console. It is written past the logger, because that puts date and type in front and
/// has no colours. The log file gets the same text without colours.
/// </summary>
public class ConsoleText
{
    private const string FullLogo =
        """
        ████████╗██████╗ ██╗  ██╗███████╗
        ╚══██╔══╝██╔══██╗██║ ██╔╝██╔════╝
           ██║   ██████╔╝█████╔╝ ███████╗
           ██║   ██╔══██╗██╔═██╗ ╚════██║
           ██║   ██║  ██║██║  ██╗███████║
           ╚═╝   ╚═╝  ╚═╝╚═╝  ╚═╝╚══════╝

           C O L L E C T I V E
           ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
           DEVELOPMENT  •  MODDING  •  CREATION
        """;

    // The same for consoles that cannot show the characters above.
    private const string PlainLogo =
        """
         _____ ____  _  ______
        |_   _|  _ \| |/ / ___|
          | | | |_) | ' /\___ \
          | | |  _ <| . \ ___) |
          |_| |_| \_\_|\_\____/

           C O L L E C T I V E
           -----------------------------
           DEVELOPMENT  |  MODDING  |  CREATION
        """;

    private static readonly ConsoleColor[] LogoColors = [ConsoleColor.Yellow, ConsoleColor.Magenta, ConsoleColor.Cyan];

    private readonly List<List<(string Text, ConsoleColor? Color)>> lines = new();

    public ConsoleText Line()
    {
        lines.Add(new());
        return this;
    }

    /// <summary>Adds to the last line.</summary>
    public ConsoleText Add(string text, ConsoleColor? color = null)
    {
        lines[^1].Add((text, color));
        return this;
    }

    /// <param name="logo">"full", "plain" or "off". Anything else takes the full logo if the console can show it.</param>
    public void Print(ILogger logger, string? logo)
    {
        // This type goes into server-main.log, but not into the console.
        logger.StoryEvent("{0}", "TRKS-Collective\n" + Plain(logo switch { "off" => "", "plain" => PlainLogo, _ => FullLogo }));

        Encoding? original = null;
        try
        {
            if (logo is not ("off" or "plain") && !CanShow(FullLogo) && !TryUseUtf8(force: logo == "full", out original) && logo != "full") logo = "plain";
            Write(logo switch { "off" => "", "plain" => PlainLogo, _ => FullLogo });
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

    private static bool CanShow(string text)
    {
        var encoding = Console.OutputEncoding;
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

    private void Write(string logo)
    {
        // The console is locked by this object, so no line of another thread gets in between.
        lock (Console.Out)
        {
            try
            {
                Console.WriteLine();
                string[] logoLines = SplitLines(logo);
                int letters = Array.IndexOf(logoLines, "");
                for (int i = 0; i < logoLines.Length; i++)
                {
                    // The letters go through the colours of the logo from top to bottom.
                    Write(logoLines[i], i < letters ? LogoColors[i * LogoColors.Length / letters] : i == letters + 1 ? ConsoleColor.White : ConsoleColor.Gray);
                    Console.WriteLine();
                }
                if (logo != "") Console.WriteLine();
                foreach (var line in lines)
                {
                    foreach (var (text, color) in line) Write(text, color);
                    Console.WriteLine();
                }
                Console.WriteLine();
            }
            finally
            {
                Console.ResetColor();
            }
        }
    }

    private static void Write(string text, ConsoleColor? color)
    {
        if (color == null) Console.ResetColor();
        else Console.ForegroundColor = color.Value;
        Console.Write(text);
    }

    private string Plain(string logo) => string.Join('\n', SplitLines(logo).Append("").Concat(lines.Select(line => string.Concat(line.Select(part => part.Text)))));

    private static string[] SplitLines(string text) => text == "" ? [] : text.ReplaceLineEndings("\n").Split('\n');
}
