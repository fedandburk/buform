using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using AwesomeAssertions;
using NSubstitute;
using Xunit;

namespace Buform.Tests;

public static class FormRowListSpecs
{
    public static class Enumeration
    {
        public sealed class TwoGroups : Context
        {
            [Fact]
            public void ListsHeaderItemsAndFooterOfEachGroup()
            {
                Rows.Should()
                    .Equal(
                        (FormRowType.Header, FirstGroup),
                        (FormRowType.Item, FirstItem),
                        (FormRowType.Item, SecondItem),
                        (FormRowType.Footer, FirstGroup),
                        (FormRowType.Header, SecondGroup),
                        (FormRowType.Item, ThirdItem),
                        (FormRowType.Footer, SecondGroup)
                    );
            }

            [Fact]
            public void GivesEachItemRowItsPositionInItsGroup()
            {
                Sut.Where(row => row.Type == FormRowType.Item)
                    .Select(row => (row.ItemIndex, row.GroupItemCount))
                    .Should()
                    .Equal((0, 2), (1, 2), (0, 1));
            }
        }

        public sealed class ItemHiddenInFirstGroup : Context
        {
            public ItemHiddenInFirstGroup()
            {
                FirstItem.IsVisible = false;
            }

            [Fact]
            public void CountsOnlyVisibleItemsOfTheGroup()
            {
                Sut.Where(row => row.Type == FormRowType.Item)
                    .Select(row => (row.ItemIndex, row.GroupItemCount))
                    .Should()
                    .Equal((0, 1), (0, 1));
            }
        }

        public sealed class FirstGroupHidden : Context
        {
            public FirstGroupHidden()
            {
                FirstGroup.IsVisible = false;
            }

            [Fact]
            public void ListsOnlyRowsOfVisibleGroups()
            {
                Rows.Should()
                    .Equal(
                        (FormRowType.Header, SecondGroup),
                        (FormRowType.Item, ThirdItem),
                        (FormRowType.Footer, SecondGroup)
                    );
            }
        }
    }

    public static class CollectionChanged
    {
        public sealed class ItemAddedToSecondGroup : Context
        {
            public ItemAddedToSecondGroup()
            {
                SecondGroup.Add(new TextFormItem<string>(Added));
            }

            [Fact]
            public void RaisesAddAtRowIndex()
            {
                NewChanges.Should().Equal((NotifyCollectionChangedAction.Add, 6, 1));
            }
        }

        public sealed class ItemHiddenInFirstGroup : Context
        {
            public ItemHiddenInFirstGroup()
            {
                FirstItem.IsVisible = false;
            }

            [Fact]
            public void RaisesRemoveAtRowIndex()
            {
                OldChanges.Should().Equal((NotifyCollectionChangedAction.Remove, 1, 1));
            }
        }

        public sealed class ItemMovedInFirstGroup : Context
        {
            public ItemMovedInFirstGroup()
            {
                FirstGroup.Move(1, 0);
            }

            [Fact]
            public void RaisesMoveBetweenRowIndices()
            {
                Changes
                    .Select(change =>
                        (change.Action, change.OldStartingIndex, change.NewStartingIndex)
                    )
                    .Should()
                    .Equal((NotifyCollectionChangedAction.Move, 2, 1));
            }
        }

        public sealed class GroupAdded : Context
        {
            public GroupAdded()
            {
                Form.Add(new LabeledFormGroup { new TextFormItem<string>(Added) });
            }

            [Fact]
            public void RaisesAddOfGroupRows()
            {
                NewChanges.Should().Equal((NotifyCollectionChangedAction.Add, 7, 3));
            }
        }

        public sealed class GroupRemoved : Context
        {
            public GroupRemoved()
            {
                Form.Remove(FirstGroup);
            }

            [Fact]
            public void RaisesRemoveOfGroupRows()
            {
                OldChanges.Should().Equal((NotifyCollectionChangedAction.Remove, 0, 4));
            }
        }

        public sealed class GroupHidden : Context
        {
            public GroupHidden()
            {
                FirstGroup.IsVisible = false;
            }

            [Fact]
            public void RaisesRemoveOfGroupRows()
            {
                OldChanges.Should().Equal((NotifyCollectionChangedAction.Remove, 0, 4));
            }
        }

        public sealed class GroupShown : Context
        {
            public GroupShown()
            {
                SecondGroup.IsVisible = false;

                Changes.Clear();

                SecondGroup.IsVisible = true;
            }

            [Fact]
            public void RaisesAddOfGroupRows()
            {
                NewChanges.Should().Equal((NotifyCollectionChangedAction.Add, 4, 3));
            }
        }

        public sealed class GroupShownAfterHiddenGroup : Context
        {
            public GroupShownAfterHiddenGroup()
            {
                FirstGroup.IsVisible = false;
                SecondGroup.IsVisible = false;

                Changes.Clear();

                SecondGroup.IsVisible = true;
            }

            [Fact]
            public void RaisesAddAtFirstRow()
            {
                NewChanges.Should().Equal((NotifyCollectionChangedAction.Add, 0, 3));
            }
        }

        public sealed class ItemAddedToRemovedGroup : Context
        {
            public ItemAddedToRemovedGroup()
            {
                Form.Remove(FirstGroup);

                Changes.Clear();

                FirstGroup.Add(new TextFormItem<string>(Added));
            }

            [Fact]
            public void RaisesNothing()
            {
                Changes.Should().BeEmpty();
            }
        }

        public sealed class ItemAddedToHiddenGroup : Context
        {
            public ItemAddedToHiddenGroup()
            {
                FirstGroup.IsVisible = false;

                Changes.Clear();

                FirstGroup.Add(new TextFormItem<string>(Added));
            }

            [Fact]
            public void RaisesNothing()
            {
                Changes.Should().BeEmpty();
            }
        }
    }

    public static class CanSelectItemChanged
    {
        public sealed class SelectCommandCanExecuteChanged : ListGroupContext
        {
            public SelectCommandCanExecuteChanged()
            {
                Command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesCanSelectItemChanged()
            {
                CanSelectItemChanges.Should().ContainSingle().Which.Should().BeSameAs(Sut);
            }
        }

        public sealed class SelectCommandCanExecuteChangedInAddedGroup : ListGroupContext
        {
            public SelectCommandCanExecuteChangedInAddedGroup()
            {
                var command = Substitute.For<ICommand>();

                Form.Add(CreateListGroup(command));

                command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesCanSelectItemChanged()
            {
                CanSelectItemChanges.Should().ContainSingle().Which.Should().BeSameAs(Sut);
            }
        }

        public sealed class SelectCommandReplaced : ListGroupContext
        {
            public SelectCommandReplaced()
            {
                ListGroup.SelectCommand = Substitute.For<ICommand>();
            }

            [Fact]
            public void RaisesCanSelectItemChanged()
            {
                CanSelectItemChanges.Should().ContainSingle().Which.Should().BeSameAs(Sut);
            }
        }

        public sealed class SelectCommandReplacedWithAllPropertiesChanged : ListGroupContext
        {
            public SelectCommandReplacedWithAllPropertiesChanged()
            {
                var group = Substitute.For<IListFormGroup>();
                var command = Substitute.For<ICommand>();

                group.IsVisible.Returns(true);

                Form.Add(group);

                group.SelectCommand.Returns(command);

                group.PropertyChanged += Raise.Event<PropertyChangedEventHandler>(
                    group,
                    new PropertyChangedEventArgs(string.Empty)
                );
            }

            [Fact]
            public void RaisesCanSelectItemChanged()
            {
                CanSelectItemChanges.Should().ContainSingle().Which.Should().BeSameAs(Sut);
            }
        }

        public sealed class SelectCommandSetAgain : ListGroupContext
        {
            public SelectCommandSetAgain()
            {
                ListGroup.SelectCommand = Command;
            }

            [Fact]
            public void RaisesNothing()
            {
                CanSelectItemChanges.Should().BeEmpty();
            }
        }

        public sealed class ReplacedSelectCommandCanExecuteChanged : ListGroupContext
        {
            public ReplacedSelectCommandCanExecuteChanged()
            {
                ListGroup.SelectCommand = Substitute.For<ICommand>();

                CanSelectItemChanges.Clear();

                Command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesNothing()
            {
                CanSelectItemChanges.Should().BeEmpty();
            }
        }

        public sealed class NewSelectCommandCanExecuteChanged : ListGroupContext
        {
            public NewSelectCommandCanExecuteChanged()
            {
                var command = Substitute.For<ICommand>();

                ListGroup.SelectCommand = command;

                CanSelectItemChanges.Clear();

                command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesCanSelectItemChanged()
            {
                CanSelectItemChanges.Should().ContainSingle().Which.Should().BeSameAs(Sut);
            }
        }

        public sealed class SelectCommandCanExecuteChangedInRemovedGroup : ListGroupContext
        {
            public SelectCommandCanExecuteChangedInRemovedGroup()
            {
                Form.Remove(ListGroup);

                Command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesNothing()
            {
                CanSelectItemChanges.Should().BeEmpty();
            }
        }

        public sealed class SelectCommandReplacedInRemovedGroup : ListGroupContext
        {
            public SelectCommandReplacedInRemovedGroup()
            {
                var command = Substitute.For<ICommand>();

                Form.Remove(ListGroup);

                ListGroup.SelectCommand = command;

                command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesNothing()
            {
                CanSelectItemChanges.Should().BeEmpty();
            }
        }
    }

    public static class Dispose
    {
        public sealed class SelectCommandCanExecuteChangedAfterDispose : ListGroupContext
        {
            public SelectCommandCanExecuteChangedAfterDispose()
            {
                Sut.Dispose();

                Command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesNothing()
            {
                CanSelectItemChanges.Should().BeEmpty();
            }
        }

        public sealed class SelectCommandReplacedAfterDispose : ListGroupContext
        {
            public SelectCommandReplacedAfterDispose()
            {
                var command = Substitute.For<ICommand>();

                Sut.Dispose();

                ListGroup.SelectCommand = command;

                command.CanExecuteChanged += Raise.Event();
            }

            [Fact]
            public void RaisesNothing()
            {
                CanSelectItemChanges.Should().BeEmpty();
            }
        }

        public sealed class Disposed : Context
        {
            public Disposed()
            {
                Sut.Dispose();

                SecondGroup.Add(new TextFormItem<string>(Added));
                Form.Add(new LabeledFormGroup());
            }

            [Fact]
            public void RaisesNothing()
            {
                Changes.Should().BeEmpty();
            }
        }
    }

    public abstract class Context
    {
        protected const string First = "first";
        protected const string Second = "second";
        protected const string Third = "third";
        protected const string Added = "added";

        protected Context()
        {
            FirstItem = new TextFormItem<string>(First);
            SecondItem = new TextFormItem<string>(Second);
            ThirdItem = new TextFormItem<string>(Third);

            FirstGroup = new LabeledFormGroup { FirstItem, SecondItem };
            SecondGroup = new LabeledFormGroup { ThirdItem };

            Form = new Form(new Model()) { FirstGroup, SecondGroup };

            Sut = new FormRowList(Form);

            Changes = [];

            Sut.CollectionChanged += (_, args) => Changes.Add(args);
        }

        internal FormRowList Sut { get; }

        internal IReadOnlyList<(FormRowType, IDisposable)> Rows =>
            Sut.Select(row => (row.Type, row.Data)).ToList();

        protected TextFormItem<string> FirstItem { get; }

        protected TextFormItem<string> SecondItem { get; }

        protected TextFormItem<string> ThirdItem { get; }

        protected LabeledFormGroup FirstGroup { get; }

        protected LabeledFormGroup SecondGroup { get; }

        protected Form Form { get; }

        protected List<NotifyCollectionChangedEventArgs> Changes { get; }

        protected IReadOnlyList<(NotifyCollectionChangedAction, int, int)> NewChanges =>
            Changes
                .Select(change =>
                    (change.Action, change.NewStartingIndex, change.NewItems?.Count ?? 0)
                )
                .ToList();

        protected IReadOnlyList<(NotifyCollectionChangedAction, int, int)> OldChanges =>
            Changes
                .Select(change =>
                    (change.Action, change.OldStartingIndex, change.OldItems?.Count ?? 0)
                )
                .ToList();
    }

    public abstract class ListGroupContext
    {
        protected ListGroupContext()
        {
            Command = Substitute.For<ICommand>();
            ListGroup = CreateListGroup(Command);

            Form = new Form(new Model()) { ListGroup };

            Sut = new FormRowList(Form);

            CanSelectItemChanges = [];

            Sut.CanSelectItemChanged += (sender, _) => CanSelectItemChanges.Add(sender);
        }

        internal FormRowList Sut { get; }

        protected ICommand Command { get; }

        protected ListFormGroup<string, TextFormItem<string>> ListGroup { get; }

        protected Form Form { get; }

        protected List<object?> CanSelectItemChanges { get; }

        protected static ListFormGroup<string, TextFormItem<string>> CreateListGroup(
            ICommand command
        )
        {
            return new ListFormGroup<string, TextFormItem<string>>(
                value => new TextFormItem<string>(value)
            )
            {
                SelectCommand = command,
            };
        }
    }
}
