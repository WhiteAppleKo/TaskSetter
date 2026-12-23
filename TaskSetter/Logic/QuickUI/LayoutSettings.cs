using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <inheritdoc />
public class LayoutSettings : ILayoutSettings
{
    public LayoutSettings(QuickSlotLayoutData layout)
    {
        Layout = layout;
    }

    public QuickSlotLayoutData Layout { get; }

    public void SetLayout(E_SlotLayout layout) => Layout.Layout = layout;

    public void SetListCount(int count) => Layout.ListCount = count;

    public void SetGridSize(int columns, int rows)
    {
        Layout.GridColumns = columns;
        Layout.GridRows = rows;
    }
}
