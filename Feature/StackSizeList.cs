using System;
using System.Collections.Generic;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksStacks.Feature;

/// <summary>One line in the list: an item, or an own value for a group.</summary>
/// <param name="Code">Item code, or the code of the own value.</param>
/// <param name="Icon">Null if nothing in the game uses the code.</param>
public sealed record StackSizeRow(string Code, string Name, ItemStack? Icon, int Size, bool IsOwnValue)
{
    public string SearchText { get; } = (Name + " " + Code).ToLowerInvariant();
}

/// <summary>Scrollable list. Draws only the visible lines, because there can be thousands of items.</summary>
public class StackSizeList : GuiElement
{
    public const int RowHeight = 36;

    private static readonly double[] OwnValueColor = { 1, 0.616, 0.11, 1 };

    private readonly Action<StackSizeRow> onSelected;
    private readonly Dictionary<StackSizeRow, LoadedTexture> texts = new();
    private readonly DummySlot iconSlot = new();
    private LoadedTexture highlight;
    private List<StackSizeRow> rows = new();
    private bool mouseDown;

    /// <summary>Scroll position in pixels, set by the scrollbar.</summary>
    public float ScrollOffset { get; set; }

    public string? SelectedCode { get; set; }

    public override double DrawOrder => 0;

    public StackSizeList(ICoreClientAPI capi, ElementBounds bounds, Action<StackSizeRow> onSelected) : base(capi, bounds)
    {
        this.onSelected = onSelected;
        highlight = new LoadedTexture(capi);
    }

    public float TotalHeight => (float)(rows.Count * scaled(RowHeight));

    public void SetRows(List<StackSizeRow> newRows)
    {
        rows = newRows;
        ClearTexts();
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surface)
    {
        Bounds.CalcWorldBounds();
        ClearTexts();
        using var image = new ImageSurface(Format.Argb32, 1, 1);
        using var context = genContext(image);
        context.SetSourceRGBA(1, 1, 1, 0.12);
        context.Paint();
        generateTexture(image, ref highlight);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        double rowHeight = scaled(RowHeight);
        int first = Math.Max(0, (int)(ScrollOffset / rowHeight));
        int last = Math.Min(rows.Count - 1, (int)((ScrollOffset + Bounds.InnerHeight) / rowHeight));
        int hovered = RowAt(api.Input.MouseX, api.Input.MouseY);
        if (texts.Count > 300) ClearTexts();

        api.Render.PushScissor(Bounds);
        for (int i = first; i <= last; i++)
        {
            var row = rows[i];
            double y = Bounds.renderY + i * rowHeight - ScrollOffset;

            if (i == hovered || row.Code == SelectedCode)
            {
                api.Render.Render2DTexture(highlight.TextureId, (float)Bounds.renderX, (float)y, (float)Bounds.InnerWidth, (float)rowHeight);
            }
            if (!texts.TryGetValue(row, out var text)) texts[row] = text = DrawText(row);
            api.Render.Render2DTexturePremultipliedAlpha(text.TextureId, (int)Bounds.renderX, (int)y, text.Width, text.Height);

            if (row.Icon != null)
            {
                iconSlot.Itemstack = row.Icon;
                api.Render.RenderItemstackToGui(iconSlot, Bounds.renderX + scaled(20), y + rowHeight / 2, 100, (float)scaled(18), ColorWhite, deltaTime, showStackSize: false);
            }
        }
        api.Render.PopScissor();
    }

    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
        mouseDown = true;
        args.Handled = true;
    }

    public override void OnMouseUp(ICoreClientAPI api, MouseEvent args)
    {
        int clicked = mouseDown ? RowAt(args.X, args.Y) : -1;
        mouseDown = false;
        if (clicked < 0) return;

        api.Gui.PlaySound("menubutton_press");
        args.Handled = true;
        onSelected(rows[clicked]);
    }

    public override void Dispose()
    {
        base.Dispose();
        ClearTexts();
        highlight.Dispose();
    }

    private const int ColorWhite = -1;

    private int RowAt(int x, int y)
    {
        if (!Bounds.PointInside(x, y)) return -1;
        int row = (int)((y - Bounds.absY + ScrollOffset) / scaled(RowHeight));
        return row < rows.Count ? row : -1;
    }

    private LoadedTexture DrawText(StackSizeRow row)
    {
        int width = (int)Bounds.InnerWidth;
        int height = (int)scaled(RowHeight);
        using var image = new ImageSurface(Format.Argb32, width, height);
        using var context = genContext(image);
        var font = CairoFont.WhiteSmallText();
        if (row.IsOwnValue) font.Color = OwnValueColor;
        font.SetupContext(context);

        string size = row.Size.ToString(GlobalConstants.DefaultCultureInfo);
        double sizeWidth = context.TextExtents(size).XAdvance;
        double nameWidth = width - sizeWidth - scaled(62);
        string name = row.Name;
        while (name.Length > 1 && context.TextExtents(name).XAdvance > nameWidth) name = name[..^2].TrimEnd() + "…";

        double baseline = (height + context.FontExtents.Ascent - context.FontExtents.Descent) / 2;
        context.MoveTo(scaled(42), baseline);
        context.ShowText(name);
        context.MoveTo(width - sizeWidth - scaled(10), baseline);
        context.ShowText(size);

        var texture = new LoadedTexture(api);
        generateTexture(image, ref texture);
        return texture;
    }

    private void ClearTexts()
    {
        foreach (var text in texts.Values) text.Dispose();
        texts.Clear();
    }
}
