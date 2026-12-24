namespace Buform;

public interface ITextFormItem : IFormItem
{
    string? Label { get; }

    string? FormattedValue { get; }
}
