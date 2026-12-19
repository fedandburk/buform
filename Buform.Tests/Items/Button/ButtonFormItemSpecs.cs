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
