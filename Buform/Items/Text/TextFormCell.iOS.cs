using ObjCRuntime;

namespace Buform;

public abstract class TextFormCell<TItem> : FormCell<TItem>
    where TItem : class, ITextFormItem
{
    protected TextFormCell()
    {
        /* Required constructor */
    }

    protected TextFormCell(NativeHandle handle)
        : base(handle)
    {
        /* Required constructor */
    }

    public override void UpdateConfiguration(UICellConfigurationState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        base.UpdateConfiguration(state);

        if (Item == null)
        {
            return;
        }

        var hasLabel = !string.IsNullOrEmpty(Item.Label);

        var configuration = UIListContentConfiguration.ValueCellConfiguration;
        configuration.Text = hasLabel ? Item.Label : Item.FormattedValue;
        configuration.SecondaryText = hasLabel ? Item.FormattedValue : null;

        state.Disabled = Item.IsReadOnly;

        ContentConfiguration = configuration.GetUpdatedConfiguration(state);
    }

    protected override void Initialize()
    {
        SelectionStyle = UITableViewCellSelectionStyle.Default;
        AutomaticallyUpdatesContentConfiguration = false;
    }

    protected override void OnItemSet()
    {
        SetNeedsUpdateConfiguration();
    }

    protected override void OnItemPropertyChanged(string? propertyName)
    {
        switch (propertyName)
        {
            case nameof(Item.IsReadOnly):
            case nameof(Item.Label):
            case nameof(Item.FormattedValue):
            case null:
                SetNeedsUpdateConfiguration();
                break;
        }
    }
}

[Register(nameof(TextFormCell))]
public sealed class TextFormCell : TextFormCell<ITextFormItem>
{
    public TextFormCell()
    {
        /* Required constructor */
    }

    public TextFormCell(NativeHandle handle)
        : base(handle)
    {
        /* Required constructor */
    }
}
