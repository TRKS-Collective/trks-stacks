using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksStacks.Feature;

/// <summary>Window to search and change stack sizes. Players without the permission can only look.</summary>
public class StackSizeDialog : GuiDialog
{
    private const double Width = 500;
    private const double ListHeight = 324;

    private readonly StackSizeFeature feature;
    private readonly Action<ChangeRequest> sendChange;
    private StackSizeConfig config = new();
    private string readOnlyReason = "";
    private bool? updateNotifications;
    private List<(CollectibleObject Item, ItemStack Stack, string Name)>? items;
    private List<StackSizeRow> allRows = new();
    private string search = "";
    private string code = "";
    private string size = "";

    public override string ToggleKeyCombinationCode { get; }

    public StackSizeDialog(ICoreClientAPI capi, StackSizeFeature feature, Action<ChangeRequest> sendChange, string hotkeyCode) : base(capi)
    {
        this.feature = feature;
        this.sendChange = sendChange;
        ToggleKeyCombinationCode = hotkeyCode;
    }

    /// <summary>Takes over new settings from the server, also while the window is open.</summary>
    /// <param name="newUpdateNotifications">Null hides the switch.</param>
    public void ShowSettings(StackSizeConfig newConfig, string newReadOnlyReason, bool? newUpdateNotifications)
    {
        config = newConfig;
        bool layoutChanged = readOnlyReason != newReadOnlyReason || updateNotifications.HasValue != newUpdateNotifications.HasValue;
        readOnlyReason = newReadOnlyReason;
        updateNotifications = newUpdateNotifications;
        if (!IsOpened()) return;

        if (layoutChanged) Compose();
        else if (CanEdit)
        {
            SingleComposer.GetTextInput("multiplier").SetValue(FormatMultiplier());
            ShowUpdateNotifications();
        }
        BuildRows();
        FilterRows();
        ShowCodeInfo();
    }

    public void ShowReply(ChangeReply reply)
    {
        if (!IsOpened() || !CanEdit) return;
        ShowStatus(Text(reply.TextKey, reply.AffectedCount), !reply.Success);
        if (!reply.Success) ShowUpdateNotifications(); // The click already moved the switch.
    }

    public override void OnGuiOpened()
    {
        Compose();
        BuildRows();
        FilterRows();
        ShowCodeInfo();
    }

    private static string Text(string key, params object[] args) => StackSizeClient.Text(key, args);

    private void Compose()
    {
        double y = GuiStyle.TitleBarHeight + 8;
        ElementBounds Row(double x, double width, double height, double offset = 0) => ElementBounds.Fixed(x, y + offset, width, height);

        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        var window = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
        var small = CairoFont.WhiteDetailText();
        var normal = CairoFont.WhiteSmallText();
        var input = CairoFont.WhiteSmallishText();

        SingleComposer?.Dispose();
        var composer = capi.Gui.CreateCompo("trksstacks", window)
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(Text("title"), () => TryClose())
            .BeginChildElements(background);

        if (CanEdit)
        {
            composer
                .AddStaticText(Text("multiplier"), normal, Row(0, 250, 25, 6))
                .AddTextInput(Row(255, 95, 30), _ => { }, input, "multiplier")
                .AddSmallButton(Text("apply"), OnApplyMultiplier, Row(365, 135, 30));
            y += 42;
        }

        composer.AddTextInput(Row(0, Width, 30), OnSearch, input, "search");
        y += 38;

        var listBounds = Row(0, Width - 26, ListHeight);
        composer
            .AddInset(listBounds.FlatCopy(), 3)
            .AddInteractiveElement(new StackSizeList(capi, listBounds, OnRowSelected) { SelectedCode = code }, "list")
            .AddVerticalScrollbar(offset => List.ScrollOffset = offset, Row(Width - 20, 20, ListHeight), "scrollbar");
        y += ListHeight + 10;

        if (CanEdit)
        {
            composer
                .AddStaticText(Text("code"), small, Row(0, 380, 18))
                .AddStaticText(Text("size"), small, Row(395, 105, 18))
                .AddTextInput(Row(0, 380, 30, 20), OnCodeChanged, input, "code")
                .AddNumberInput(Row(395, 105, 30, 20), text => size = text, input, "size")
                .AddDynamicText("", small, Row(0, Width, 36, 58), "info")
                .AddSmallButton(Text("remove"), OnRemove, Row(0, 240, 30, 98))
                .AddSmallButton(Text("save"), OnSave, Row(260, 240, 30, 98))
                .AddDynamicText("", normal, Row(0, Width, 40, 138), "status");
            if (updateNotifications != null)
            {
                composer
                    .AddSwitch(OnUpdateNotifications, Row(0, 24, 24, 184), "updates", 24, 4)
                    .AddStaticText(Text("updates"), normal, Row(34, Width - 34, 25, 186));
            }
        }
        else
        {
            composer.AddStaticText(Text(readOnlyReason), small, Row(0, Width, 36));
        }

        SingleComposer = composer.EndChildElements().Compose(focusFirstElement: false);
        SingleComposer.FocusElement(SingleComposer.GetTextInput("search").TabIndex);
        SingleComposer.GetTextInput("search").SetPlaceHolderText(Text("search"));
        SingleComposer.GetTextInput("search").SetValue(search);
        if (!CanEdit) return;

        SingleComposer.GetTextInput("multiplier").SetValue(FormatMultiplier());
        SingleComposer.GetNumberInput("size").IntMode = true;
        SetEditFields(code, size);
        ShowUpdateNotifications();
    }

    private bool CanEdit => readOnlyReason == "";

    private StackSizeList List => (StackSizeList)SingleComposer.GetElement("list");

    /// <summary>Own values first, because groups appear nowhere else, then all items by name.</summary>
    private void BuildRows()
    {
        items ??= LoadItems();
        allRows = new List<StackSizeRow>();
        var shown = new HashSet<string>();

        foreach (var (ownCode, ownSize) in config.StackSizes)
        {
            string fullCode = string.IsNullOrWhiteSpace(ownCode) ? ownCode : new AssetLocation(ownCode.Trim()).ToString();
            shown.Add(fullCode);
            var matches = feature.FindChangeable(fullCode);
            var icon = items.Find(item => matches.Contains(item.Item));
            string name = StackSizeFeature.IsGroup(fullCode) ? Text("group", fullCode, matches.Count) : icon.Name ?? fullCode;
            allRows.Add(new StackSizeRow(fullCode, name, icon.Stack, ownSize, true));
        }

        foreach (var (item, stack, name) in items)
        {
            string itemCode = item.Code.ToString();
            if (!shown.Contains(itemCode)) allRows.Add(new StackSizeRow(itemCode, name, stack, item.MaxStackSize, feature.HasOwnValue(item)));
        }
    }

    /// <summary>Everything players can find in the creative inventory, so technical block variants stay out.</summary>
    private List<(CollectibleObject, ItemStack, string)> LoadItems()
    {
        var result = new List<(CollectibleObject Item, ItemStack Stack, string Name)>();
        foreach (var item in capi.World.Collectibles)
        {
            if (item?.Code == null || feature.IsProtected(item)) continue;
            var variant = item.CreativeInventoryStacks?.FirstOrDefault()?.Stacks?.FirstOrDefault()?.ResolvedItemstack;
            if (variant == null && item.CreativeInventoryTabs is not { Length: > 0 }) continue;

            var stack = variant?.Clone() ?? new ItemStack(item);
            stack.StackSize = 1;
            string name;
            try
            {
                name = stack.GetName();
            }
            catch (Exception)
            {
                name = item.Code.ToString(); // Some items cannot name themselves without extra data.
            }
            result.Add((item, stack, name));
        }
        // Variants often share one name, so the code shows which one it is.
        var sharedNames = result.GroupBy(entry => entry.Name).Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
        return result
            .Select(entry => sharedNames.Contains(entry.Name) ? (entry.Item, entry.Stack, $"{entry.Name} ({entry.Item.Code.Path})") : entry)
            .OrderBy(entry => entry.Item3, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private void FilterRows()
    {
        var words = search.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List.SetRows(allRows.Where(row => words.All(row.SearchText.Contains)).ToList());
        SingleComposer.GetScrollbar("scrollbar").SetHeights((float)List.Bounds.InnerHeight, Math.Max(1, List.TotalHeight));
    }

    private void OnSearch(string text)
    {
        if (text == search) return;
        search = text;
        SingleComposer.GetScrollbar("scrollbar").CurrentYPosition = 0;
        FilterRows();
    }

    private void OnRowSelected(StackSizeRow row)
    {
        if (!CanEdit) return;
        SetEditFields(row.Code, row.Size.ToString(GlobalConstants.DefaultCultureInfo));
        ShowStatus("", false);
    }

    private void SetEditFields(string newCode, string newSize)
    {
        SingleComposer.GetNumberInput("size").SetValue(newSize);
        SingleComposer.GetTextInput("code").SetValue(newCode);
    }

    private void OnCodeChanged(string text)
    {
        code = text.Trim();
        List.SelectedCode = code;
        ShowCodeInfo();
    }

    /// <summary>Tells before saving what the entered code would change.</summary>
    private void ShowCodeInfo()
    {
        if (!CanEdit || SingleComposer.GetDynamicText("info") is not { } info) return;
        if (code.Length == 0)
        {
            info.SetNewText(Text("info-empty"));
            return;
        }

        var matches = feature.FindChangeable(code);
        info.SetNewText(matches.Count switch
        {
            0 => Text("error-nomatch"),
            1 => Text("info-one", feature.OriginalSize(matches[0]), matches[0].MaxStackSize),
            _ => Text("info-many", matches.Count)
        });
    }

    private void ShowStatus(string text, bool isError)
    {
        var status = SingleComposer.GetDynamicText("status");
        status.Font.Color = isError ? GuiStyle.ErrorTextColor : GuiStyle.SuccessTextColor;
        status.SetNewText(text, forceRedraw: true);
    }

    private void ShowUpdateNotifications()
    {
        if (updateNotifications != null) SingleComposer.GetSwitch("updates").SetValue(updateNotifications.Value);
    }

    private void OnUpdateNotifications(bool enabled) => sendChange(new ChangeRequest { Change = StackSizeChange.SetUpdateNotifications, Enabled = enabled });

    private bool OnApplyMultiplier()
    {
        string text = SingleComposer.GetTextInput("multiplier").GetText().Trim().Replace(',', '.');
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double multiplier) && StackSizeFeature.IsValidMultiplier(multiplier))
        {
            sendChange(new ChangeRequest { Change = StackSizeChange.SetMultiplier, Multiplier = multiplier });
        }
        else ShowStatus(Text("error-multiplier"), true);
        return true;
    }

    private bool OnSave()
    {
        if (code.Length == 0) ShowStatus(Text("error-code"), true);
        else if (!int.TryParse(size, out int newSize) || !StackSizeFeature.IsValidSize(newSize)) ShowStatus(Text("error-size"), true);
        else sendChange(new ChangeRequest { Change = StackSizeChange.SetSize, Code = code, Size = newSize });
        return true;
    }

    private bool OnRemove()
    {
        if (code.Length == 0) ShowStatus(Text("error-code"), true);
        else sendChange(new ChangeRequest { Change = StackSizeChange.RemoveSize, Code = code });
        return true;
    }

    private string FormatMultiplier() => config.Multiplier.ToString(CultureInfo.InvariantCulture);
}
