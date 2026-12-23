using AwesomeAssertions;
using Xunit;

namespace Buform.Tests;

public static class TextFormItemSpecs
{
    public static class PropertyChanged
    {
        public sealed class LabelChanged : Context
        {
            public LabelChanged()
            {
                Sut.Label = Label;
            }

            [Fact]
            public void RaisesLabelChanged()
            {
                PropertyChanges.Should().Equal(nameof(Sut.Label));
            }
        }
    }

    public abstract class Context
    {
        protected const string Label = "Label";

        private const string Value = "Value";

        protected Context()
        {
            PropertyChanges = [];
            Sut = new TextFormItem<string>(Value);

            Sut.PropertyChanged += (_, args) => PropertyChanges.Add(args.PropertyName);
        }

        protected List<string?> PropertyChanges { get; }

        protected TextFormItem<string> Sut { get; }
    }
}
