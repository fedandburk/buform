using System.Windows.Input;
using AwesomeAssertions;
using Xunit;

namespace Buform.Tests;

public static class ButtonFormItemSpecs
{
    public static class IsReadOnly
    {
        public sealed class CanExecuteChangedAfterGarbageCollection : Context
        {
            public CanExecuteChangedAfterGarbageCollection()
            {
                GC.Collect();

                Command.RaiseCanExecuteChanged();
            }

            [Fact]
            public void RaisesIsReadOnlyChange()
            {
                PropertyChanges.Should().Contain(nameof(ButtonFormItem.IsReadOnly));
            }
        }

        public sealed class CanExecuteChangedOfNewCommandAfterGarbageCollection : Context
        {
            public CanExecuteChangedOfNewCommandAfterGarbageCollection()
            {
                var command = new WeakHandlerCommand();

                Sut.Value = command;

                PropertyChanges.Clear();

                GC.Collect();

                command.RaiseCanExecuteChanged();
            }

            [Fact]
            public void RaisesIsReadOnlyChange()
            {
                PropertyChanges.Should().Contain(nameof(ButtonFormItem.IsReadOnly));
            }
        }
    }

    public static class IsBusy
    {
        public sealed class Started : Context
        {
            public Started()
            {
                Sut.IsBusy = true;
            }

            [Fact]
            public void MakesItemReadOnly()
            {
                Sut.IsReadOnly.Should().BeTrue();
            }

            [Fact]
            public void RaisesIsBusyChange()
            {
                PropertyChanges
                    .Should()
                    .ContainSingle(name => name == nameof(ButtonFormItem.IsBusy));
            }

            [Fact]
            public void RaisesIsReadOnlyChange()
            {
                PropertyChanges
                    .Should()
                    .ContainSingle(name => name == nameof(ButtonFormItem.IsReadOnly));
            }
        }

        public sealed class Ended : Context
        {
            public Ended()
            {
                Sut.IsBusy = true;

                PropertyChanges.Clear();

                Sut.IsBusy = false;
            }

            [Fact]
            public void MakesItemEditable()
            {
                Sut.IsReadOnly.Should().BeFalse();
            }

            [Fact]
            public void RaisesIsBusyChange()
            {
                PropertyChanges
                    .Should()
                    .ContainSingle(name => name == nameof(ButtonFormItem.IsBusy));
            }

            [Fact]
            public void RaisesIsReadOnlyChange()
            {
                PropertyChanges
                    .Should()
                    .ContainSingle(name => name == nameof(ButtonFormItem.IsReadOnly));
            }
        }

        public sealed class EndedOnReadOnlyItem : Context
        {
            public EndedOnReadOnlyItem()
            {
                Sut.IsReadOnly = true;
                Sut.IsBusy = true;

                Sut.IsBusy = false;
            }

            [Fact]
            public void KeepsItemReadOnly()
            {
                Sut.IsReadOnly.Should().BeTrue();
            }
        }

        public sealed class SetToSameValue : Context
        {
            public SetToSameValue()
            {
                Sut.IsBusy = false;
            }

            [Fact]
            public void RaisesNoChange()
            {
                PropertyChanges.Should().BeEmpty();
            }
        }
    }

    public abstract class Context
    {
        protected Context()
        {
            PropertyChanges = [];
            Command = new WeakHandlerCommand();
            Sut = new ButtonFormItem(Command);

            Sut.PropertyChanged += (_, args) => PropertyChanges.Add(args.PropertyName);
        }

        protected List<string?> PropertyChanges { get; }

        protected WeakHandlerCommand Command { get; }

        protected ButtonFormItem Sut { get; }
    }

    public sealed class WeakHandlerCommand : ICommand
    {
        private readonly List<WeakReference<EventHandler>> _handlers;

        public WeakHandlerCommand()
        {
            _handlers = [];
        }

        public event EventHandler? CanExecuteChanged
        {
            add
            {
                ArgumentNullException.ThrowIfNull(value);

                _handlers.Add(new WeakReference<EventHandler>(value));
            }
            remove
            {
                ArgumentNullException.ThrowIfNull(value);

                _handlers.RemoveAll(reference =>
                    reference.TryGetTarget(out var handler) && handler == value
                );
            }
        }

        public bool CanExecute(object? parameter)
        {
            return true;
        }

        public void Execute(object? parameter)
        {
            /* Nothing to do */
        }

        public void RaiseCanExecuteChanged()
        {
            var references = _handlers.ToArray();

            foreach (var reference in references)
            {
                if (reference.TryGetTarget(out var handler))
                {
                    handler(this, EventArgs.Empty);
                }
            }
        }
    }
}
