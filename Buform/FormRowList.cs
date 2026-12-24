using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;

namespace Buform;

internal sealed class FormRowList : IReadOnlyList<FormRow>, INotifyCollectionChanged, IDisposable
{
    private const int GroupRowCount = 2;

    private readonly Form _form;
    private readonly List<IFormGroup> _groups;
    private readonly Dictionary<IListFormGroup, ICommand> _selectCommands;
    private readonly EventHandler _selectCommandCanExecuteChangedHandler;

    public FormRowList(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);

        _form = form;

        _groups = [];
        _selectCommands = [];
        _selectCommandCanExecuteChangedHandler = OnSelectCommandCanExecuteChanged;

        Synchronize();

        INotifyCollectionChanged visibleGroups = _form.VisibleGroups;

        visibleGroups.CollectionChanged += OnGroupsChanged;
    }

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public event EventHandler? CanSelectItemChanged;

    public int Count => _groups.Sum(group => group.Count + GroupRowCount);

    public FormRow this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);

            var rowIndex = index;

            foreach (var group in _groups)
            {
                if (rowIndex == 0)
                {
                    return FormRow.Header(group);
                }

                rowIndex--;

                if (rowIndex < group.Count)
                {
                    return FormRow.ForItem(group, group[rowIndex], rowIndex);
                }

                rowIndex -= group.Count;

                if (rowIndex == 0)
                {
                    return FormRow.Footer(group);
                }

                rowIndex--;
            }

            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    public IEnumerator<FormRow> GetEnumerator()
    {
        foreach (var group in _groups)
        {
            foreach (var row in CreateRows(group))
            {
                yield return row;
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void Dispose()
    {
        INotifyCollectionChanged visibleGroups = _form.VisibleGroups;

        visibleGroups.CollectionChanged -= OnGroupsChanged;

        foreach (var group in _groups)
        {
            Unsubscribe(group);
        }

        _groups.Clear();
    }

    private static List<FormRow> CreateRows(IFormGroup group)
    {
        return
        [
            FormRow.Header(group),
            .. group.Select((item, index) => FormRow.ForItem(group, item, index)),
            FormRow.Footer(group),
        ];
    }

    private static List<FormRow> CreateRows(IFormGroup group, IList? items, int startIndex)
    {
        return items
            ?.Cast<IFormItem>()
            .Select((item, index) => FormRow.ForItem(group, item, startIndex + index))
            .ToList()
            ?? [];
    }

    private int GetOffset(int groupIndex)
    {
        return _groups.Take(groupIndex).Sum(group => group.Count + GroupRowCount);
    }

    private void Synchronize()
    {
        foreach (var group in _groups)
        {
            Unsubscribe(group);
        }

        _groups.Clear();
        _groups.AddRange(_form.VisibleGroups);

        foreach (var group in _groups)
        {
            Subscribe(group);
        }
    }

    private void OnGroupsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
            {
                var groups = e.NewItems!.Cast<IFormGroup>().ToList();
                var offset = GetOffset(e.NewStartingIndex);

                _groups.InsertRange(e.NewStartingIndex, groups);

                foreach (var group in groups)
                {
                    Subscribe(group);
                }

                var rows = groups.SelectMany(CreateRows).ToList();

                Raise(new NotifyCollectionChangedEventArgs(e.Action, rows, offset));

                break;
            }
            case NotifyCollectionChangedAction.Remove:
            {
                var groups = e.OldItems!.Cast<IFormGroup>().ToList();
                var offset = GetOffset(e.OldStartingIndex);
                var rows = groups.SelectMany(CreateRows).ToList();

                foreach (var group in groups)
                {
                    Unsubscribe(group);
                }

                _groups.RemoveRange(e.OldStartingIndex, groups.Count);

                Raise(new NotifyCollectionChangedEventArgs(e.Action, rows, offset));

                break;
            }
            default:
            {
                Synchronize();

                Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

                break;
            }
        }
    }

    private void OnGroupItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (sender is not IFormGroup group)
        {
            return;
        }

        var offset = GetOffset(_groups.IndexOf(group)) + 1;

        var args = e.Action switch
        {
            NotifyCollectionChangedAction.Add => new NotifyCollectionChangedEventArgs(
                e.Action,
                CreateRows(group, e.NewItems, e.NewStartingIndex),
                e.NewStartingIndex + offset
            ),
            NotifyCollectionChangedAction.Remove => new NotifyCollectionChangedEventArgs(
                e.Action,
                CreateRows(group, e.OldItems, e.OldStartingIndex),
                e.OldStartingIndex + offset
            ),
            NotifyCollectionChangedAction.Replace => new NotifyCollectionChangedEventArgs(
                e.Action,
                CreateRows(group, e.NewItems, e.NewStartingIndex),
                CreateRows(group, e.OldItems, e.NewStartingIndex),
                e.NewStartingIndex + offset
            ),
            NotifyCollectionChangedAction.Move => new NotifyCollectionChangedEventArgs(
                e.Action,
                CreateRows(group, e.NewItems, e.NewStartingIndex),
                e.NewStartingIndex + offset,
                e.OldStartingIndex + offset
            ),
            _ => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset),
        };

        Raise(args);
    }

    private void OnListGroupPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            !string.IsNullOrEmpty(e.PropertyName)
            && e.PropertyName != nameof(IListFormGroup.SelectCommand)
        )
        {
            return;
        }

        if (sender is not IListFormGroup listGroup)
        {
            return;
        }

        var subscribedSelectCommand = _selectCommands.GetValueOrDefault(listGroup);

        if (ReferenceEquals(listGroup.SelectCommand, subscribedSelectCommand))
        {
            return;
        }

        UnsubscribeFromSelectCommand(listGroup);

        SubscribeToSelectCommand(listGroup);

        RaiseCanSelectItemChanged();
    }

    private void OnSelectCommandCanExecuteChanged(object? sender, EventArgs e)
    {
        RaiseCanSelectItemChanged();
    }

    private void Raise(NotifyCollectionChangedEventArgs args)
    {
        CollectionChanged?.Invoke(this, args);
    }

    private void RaiseCanSelectItemChanged()
    {
        CanSelectItemChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Subscribe(IFormGroup group)
    {
        group.CollectionChanged += OnGroupItemsChanged;

        if (group is IListFormGroup listGroup)
        {
            listGroup.PropertyChanged += OnListGroupPropertyChanged;

            SubscribeToSelectCommand(listGroup);
        }
    }

    private void SubscribeToSelectCommand(IListFormGroup listGroup)
    {
        var selectCommand = listGroup.SelectCommand;

        if (selectCommand == null)
        {
            return;
        }

        selectCommand.CanExecuteChanged += _selectCommandCanExecuteChangedHandler;

        _selectCommands[listGroup] = selectCommand;
    }

    private void Unsubscribe(IFormGroup group)
    {
        group.CollectionChanged -= OnGroupItemsChanged;

        if (group is IListFormGroup listGroup)
        {
            listGroup.PropertyChanged -= OnListGroupPropertyChanged;

            UnsubscribeFromSelectCommand(listGroup);
        }
    }

    private void UnsubscribeFromSelectCommand(IListFormGroup listGroup)
    {
        if (!_selectCommands.Remove(listGroup, out var selectCommand))
        {
            return;
        }

        selectCommand.CanExecuteChanged -= _selectCommandCanExecuteChangedHandler;
    }
}
