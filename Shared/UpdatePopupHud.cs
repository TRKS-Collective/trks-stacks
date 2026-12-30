using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksStacks.Shared;

/// <summary>The update popup in the lower right corner. It takes neither the keyboard nor the mouse and closes by itself.</summary>
public class UpdatePopupHud : HudElement
{
    private const int VisibleMs = 60_000;
    private const double Width = 450, Padding = 12;

    // Colours of the TRKS logo.
    private const string Orange = "ff9d1c", Violet = "8b3ff0", Cyan = "22c8ff";

    private readonly Action onSeen;
    private long timer;
    private bool isTest;

    /// <param name="onSeen">Runs when the popup closes, by the player or by itself. Not after a test.</param>
    public UpdatePopupHud(ICoreClientAPI capi, Action onSeen) : base(capi)
    {
        this.onSeen = onSeen;
    }

    public override bool Focusable => false;

    public override bool ShouldReceiveKeyboardEvents() => false;

    /// <summary>Shows these updates, also in place of older ones.</summary>
    public void Show(List<AvailableUpdate> updates, bool test)
    {
        isTest = test;
        Compose(updates);
        capi.Event.UnregisterCallback(timer);
        timer = capi.Event.RegisterCallback(_ => TryClose(), VisibleMs);
        TryOpen(withFocus: false);
    }

    public override void OnGuiClosed()
    {
        base.OnGuiClosed();
        capi.Event.UnregisterCallback(timer);
        if (!isTest) onSeen();
    }

    private static string Text(string key, params object[] args) => PlayerText.In(Lang.CurrentLocale, "popup-" + key, args);

    private void Compose(List<AvailableUpdate> updates)
    {
        const double buttonWidth = 100, buttonHeight = 26, inner = Width - 2 * Padding;
        string content = string.Join("\r\n", updates.Select(Describe));
        var font = CairoFont.WhiteSmallText();

        const double listY = Padding + 34;
        double listHeight = HeightOf(content, font, inner);
        double bottom = listY + listHeight + 10;
        double height = bottom + buttonHeight + Padding;
        var window = ElementBounds.Fixed(EnumDialogArea.RightBottom, -GuiStyle.DialogToScreenPadding, -GuiStyle.DialogToScreenPadding - 60, Width, height);

        SingleComposer?.Dispose();
        SingleComposer = capi.Gui.CreateCompo("trks-updatepopup", window)
            .AddGameOverlay(ElementBounds.Fixed(0, 0, Width, height), GuiStyle.DialogStrongBgColor)
            .AddRichtext(Colored(Orange, $"<strong>{(isTest ? DebugCommand.Mark : "")}{Text(updates.Count == 1 ? "title" : "title-many")}</strong>"), CairoFont.WhiteSmallishText(), ElementBounds.Fixed(Padding, Padding, inner, 26))
            .AddRichtext(content, font, ElementBounds.Fixed(Padding, listY, inner, listHeight))
            .AddStaticText(Text("mouse", MouseKey()), CairoFont.WhiteDetailText(), ElementBounds.Fixed(Padding, bottom + 5, inner - buttonWidth - 8, buttonHeight))
            .AddSmallButton(Text("close"), TryClose, ElementBounds.Fixed(Width - Padding - buttonWidth, bottom, buttonWidth, buttonHeight))
            .Compose(focusFirstElement: false);
    }

    private double HeightOf(string content, CairoFont font, double width)
    {
        var bounds = ElementBounds.Fixed(0, 0, width, 10);
        bounds.ParentBounds = ElementBounds.Empty;
        using var text = new GuiElementRichtext(capi, VtmlUtil.Richtextify(capi, content, font), bounds);
        text.CalcHeightAndPositions();
        return text.TotalHeight / RuntimeEnv.GUIScale + 4;
    }

    // The game holds the mouse while you play, and this key sets it free.
    private string MouseKey() => capi.Input.GetHotKeyByCode("togglemousecontrol")?.CurrentMapping?.ToString() ?? "Alt";

    // The game drops a space that stands alone between two tags, so spaces are always inside of one.
    private static string Describe(AvailableUpdate update)
        => $"{Colored(Violet, "<strong>»</strong>")} {update.Name}{Colored(Cyan, $" v{update.Installed} → v{update.Newest}")}"
            + Link(update.GitHubDownload, "GitHub") + Link(update.ModDbLink, "ModDB");

    private static string Link(string address, string text) => address == "" ? "" : $"{Colored(Violet, " (")}<a href=\"{address}\">{text}</a>{Colored(Violet, ")")}";

    private static string Colored(string color, string text) => $"<font color=\"#{color}\">{text}</font>";
}
