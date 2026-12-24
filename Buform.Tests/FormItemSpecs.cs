using AwesomeAssertions;
using NSubstitute;
using Xunit;

namespace Buform.Tests;

public static class FormItemSpecs
{
    public static class Value
    {
        public sealed class TargetPropertyRead : Context
        {
            private readonly string? _value;

            public TargetPropertyRead()
            {
                _value = Sut.Value;
            }

            [Fact]
            public void ReturnsTargetProperty()
            {
                _value.Should().Be(First);
            }
        }

        public sealed class ValueWritten : Context
        {
            public ValueWritten()
            {
                Sut.Value = Changed;
            }

            [Fact]
            public void WritesTargetProperty()
            {
                Target.Name.Should().Be(Changed);
            }
        }
    }

    public static class ValueOfValueConstructedItem
    {
        public sealed class ValueWritten
        {
            private const string Initial = "initial";
            private const string Changed = "changed";

            private readonly TextFormItem<string?> _sut;
            private readonly List<string?> _propertyChanges;

            public ValueWritten()
            {
                var target = new Model();

                _sut = new TextFormItem<string?>(Initial);

                _ = new Form(target) { new LabeledFormGroup { _sut } };

                _propertyChanges = [];

                _sut.PropertyChanged += (_, args) => _propertyChanges.Add(args.PropertyName);

                _sut.Value = Changed;
            }

            [Fact]
            public void ReturnsWrittenValue()
            {
                _sut.Value.Should().Be(Changed);
            }

            [Fact]
            public void RaisesValueChange()
            {
                _propertyChanges.Should().Contain(nameof(TextFormItem<string?>.Value));
            }
        }
    }

    public static class IsReadOnly
    {
        public sealed class ReadOnlyItemAddedToForm : Context
        {
            private readonly TextFormItem<string?> _item;

            public ReadOnlyItemAddedToForm()
            {
                _item = new TextFormItem<string?>(First) { IsReadOnly = true };

                Group.Add(_item);
            }

            [Fact]
            public void StaysReadOnly()
            {
                _item.IsReadOnly.Should().BeTrue();
            }
        }

        public sealed class AddedToReadOnlyForm : Context
        {
            private readonly List<string?> _propertyChanges;

            public AddedToReadOnlyForm()
            {
                Form.IsReadOnly = true;

                var item = new TextFormItem<string?>(First);

                _propertyChanges = RecordPropertyChanges(item);

                Group.Add(item);
            }

            [Fact]
            public void RaisesIsReadOnlyChange()
            {
                _propertyChanges.Should().Contain(nameof(IFormItem.IsReadOnly));
            }
        }

        public sealed class ReadOnlyModeOfFormEnded : Context
        {
            private readonly TextFormItem<string?> _readOnlyItem;

            public ReadOnlyModeOfFormEnded()
            {
                _readOnlyItem = new TextFormItem<string?>(First);

                Group.Add(_readOnlyItem);

                _readOnlyItem.IsReadOnly = true;

                Form.IsReadOnly = true;
                Form.IsReadOnly = false;
            }

            [Fact]
            public void KeepsReadOnlyItemReadOnly()
            {
                _readOnlyItem.IsReadOnly.Should().BeTrue();
            }

            [Fact]
            public void MakesEditableItemEditable()
            {
                Sut.IsReadOnly.Should().BeFalse();
            }
        }

        public sealed class SetToFalseInReadOnlyForm : Context
        {
            public SetToFalseInReadOnlyForm()
            {
                Form.IsReadOnly = true;

                Sut.IsReadOnly = false;
            }

            [Fact]
            public void StaysReadOnly()
            {
                Sut.IsReadOnly.Should().BeTrue();
            }
        }

        public sealed class ReadOnlyModeOfFormStartedWithHiddenGroup : Context
        {
            private readonly List<string?> _propertyChanges;

            public ReadOnlyModeOfFormStartedWithHiddenGroup()
            {
                Group.IsVisible = false;

                _propertyChanges = RecordPropertyChanges(Sut);

                Form.IsReadOnly = true;
            }

            [Fact]
            public void RaisesIsReadOnlyChange()
            {
                _propertyChanges.Should().Equal(nameof(IFormItem.IsReadOnly));
            }
        }

        public sealed class ReadOnlyModeOfFormStartedAfterDispose : Context
        {
            private readonly List<string?> _propertyChanges;

            public ReadOnlyModeOfFormStartedAfterDispose()
            {
                Sut.Dispose();

                _propertyChanges = RecordPropertyChanges(Sut);

                Form.IsReadOnly = true;
            }

            [Fact]
            public void RaisesNoChange()
            {
                _propertyChanges.Should().BeEmpty();
            }

            [Fact]
            public void StaysEditable()
            {
                Sut.IsReadOnly.Should().BeFalse();
            }
        }

        public sealed class ReadOnlyModeOfOldFormStartedAfterMove : Context
        {
            private readonly List<string?> _propertyChanges;

            public ReadOnlyModeOfOldFormStartedAfterMove()
            {
                Form.Remove(Group);

                _ = new Form(Target) { Group };

                _propertyChanges = RecordPropertyChanges(Sut);

                Form.IsReadOnly = true;
            }

            [Fact]
            public void RaisesNoChange()
            {
                _propertyChanges.Should().BeEmpty();
            }
        }
    }

    public static class ValueChangedCallback
    {
        public sealed class ItemRemovedByValueChangedHandler : Context
        {
            private readonly Action<Form, string?> _callback;

            public ItemRemovedByValueChangedHandler()
            {
                _callback = Substitute.For<Action<Form, string?>>();

                Sut.ValueChangedCallback = _callback;
                Sut.ValueChanged += (_, _) => Group.Remove(Sut);

                Target.Name = Changed;
            }

            [Fact]
            public void SkipsCallback()
            {
                _callback.DidNotReceiveWithAnyArgs().Invoke(default!, default);
            }
        }
    }

    public static class Initialize
    {
        public sealed class TargetOfOtherType
        {
            private readonly Exception? _exception;

            public TargetOfOtherType()
            {
                var model = new Model();
                var item = new TextFormItem<string?>(() => model.Name);

                _exception = Record.Exception(() =>
                    new Form(new object()) { new LabeledFormGroup { item } }
                );
            }

            [Fact]
            public void Throws()
            {
                _exception.Should().BeOfType<ArgumentException>();
            }
        }
    }

    public abstract class Context
    {
        protected const string First = "first";
        protected const string Changed = "changed";

        protected Context()
        {
            Target = new Model { Name = First };

            Sut = new TextFormItem<string?>(() => Target.Name);
            Group = new LabeledFormGroup { Sut };
            Form = new Form(Target) { Group };
        }

        protected Model Target { get; }

        protected TextFormItem<string?> Sut { get; }

        protected LabeledFormGroup Group { get; }

        protected Form Form { get; }

        protected static List<string?> RecordPropertyChanges(IFormItem item)
        {
            ArgumentNullException.ThrowIfNull(item);

            var propertyChanges = new List<string?>();

            item.PropertyChanged += (_, args) => propertyChanges.Add(args.PropertyName);

            return propertyChanges;
        }
    }
}
