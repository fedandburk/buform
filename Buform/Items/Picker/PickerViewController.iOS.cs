// ReSharper disable ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
// ReSharper disable NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract

using System.ComponentModel;
using CoreFoundation;

namespace Buform;

public class PickerViewController<TItem> : UITableViewController
    where TItem : class, IOptionsPickerFormItem
{
    private const int CloseDelayMilliseconds = 300;

    private readonly CGSize _minimumPopUpSize = new(240, 320);

    private bool _isDismissing;

    public PickerViewController(UITableViewStyle style, TItem item)
        : base(style)
    {
        ArgumentNullException.ThrowIfNull(item);

        Item = item;

        Item.PropertyChanged += OnPropertyChanged;
    }

    public override CGSize PreferredContentSize
    {
        get => base.PreferredContentSize;
        set
        {
            base.PreferredContentSize = value;

            if (NavigationController?.PopoverPresentationController == null)
            {
                return;
            }

            NavigationController.PreferredContentSize = PreferredContentSize;
        }
    }

    protected TItem? Item { get; private set; }

    protected virtual bool IsMultipleChoice => Item is IMultiValuePickerFormItem;

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();

        Title = Item?.Label;

        Item?.FilterQuery = null;

        if (NavigationController?.PopoverPresentationController != null)
        {
            SetLeftBarButtonCloseItem();
        }

        if (Item?.IsClearable ?? false)
        {
            SetRightBarButtonClearItem();
        }

        NavigationItem.SearchController = new UISearchController()
        {
            HidesNavigationBarDuringPresentation = false,
        };

        NavigationItem.SearchController.SearchBar.TextChanged += OnSearchTextChanged;
        NavigationItem.SearchController.SearchBar.CancelButtonClicked +=
            OnSearchCancelButtonClicked;
    }

    public override nint RowsInSection(UITableView tableView, nint section)
    {
        return Item?.Options.Count ?? 0;
    }

    public override nint NumberOfSections(UITableView tableView)
    {
        return 1;
    }

    public override UITableViewCell GetCell(UITableView tableView, NSIndexPath indexPath)
    {
        return TableView.DequeueReusableCell(nameof(UITableViewCell))
            ?? new UITableViewCell(UITableViewCellStyle.Default, nameof(UITableViewCell));
    }

    public override void WillDisplay(
        UITableView tableView,
        UITableViewCell cell,
        NSIndexPath indexPath
    )
    {
        var item = Item?.Options[indexPath.Row];

        if (item == null)
        {
            return;
        }

        if (Item == null)
        {
            return;
        }

        var configuration = cell.DefaultContentConfiguration;
        configuration.Text = item.FormattedValue;

        cell.ContentConfiguration = configuration;

        cell.Accessory = Item.IsPicked(item)
            ? UITableViewCellAccessory.Checkmark
            : UITableViewCellAccessory.None;
    }

    public override void RowSelected(UITableView tableView, NSIndexPath indexPath)
    {
        var item = Item?.Options[indexPath.Row];

        if (item == null)
        {
            return;
        }

        Item?.Pick(item);

        if (IsMultipleChoice)
        {
            return;
        }

        CloseAfterDelay();
    }

    public override string TitleForFooter(UITableView tableView, nint section)
    {
        return Item?.Message ?? string.Empty;
    }

    public override void ViewDidLayoutSubviews()
    {
        base.ViewDidLayoutSubviews();

        if (NavigationController?.PopoverPresentationController != null)
        {
            PreferredContentSize =
                TableView.ContentSize.Height < _minimumPopUpSize.Height
                    ? _minimumPopUpSize
                    : TableView.ContentSize;
        }
    }

    protected virtual void SetLeftBarButtonCloseItem()
    {
        NavigationItem.LeftBarButtonItem = new UIBarButtonItem(
            UIBarButtonSystemItem.Close,
            (_, _) => Close()
        );
    }

    protected virtual void SetRightBarButtonClearItem()
    {
        NavigationItem.RightBarButtonItem = new UIBarButtonItem(
            FormTexts.Clear,
            UIBarButtonItemStyle.Plain,
            (_, _) => Clear()
        );
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            var item = Item;
            item?.PropertyChanged -= OnPropertyChanged;

            Item = null;

            NavigationItem.SearchController!.SearchBar.TextChanged -= OnSearchTextChanged;
            NavigationItem.SearchController!.SearchBar.CancelButtonClicked -=
                OnSearchCancelButtonClicked;
        }

        base.Dispose(disposing);
    }

    private void Clear()
    {
        if (IsMultipleChoice)
        {
            Item?.Value = null;

            return;
        }

        Item?.Pick(null);

        CloseAfterDelay();
    }

    private void CloseAfterDelay()
    {
        var delay = TimeSpan.FromMilliseconds(CloseDelayMilliseconds);
        var closeTime = new DispatchTime(DispatchTime.Now, delay);

        DispatchQueue.MainQueue.DispatchAfter(closeTime, Close);
    }

    private void Close()
    {
        var navigationController = NavigationController;

        if (navigationController == null || navigationController.TopViewController != this)
        {
            return;
        }

        if (IsCovered(navigationController))
        {
            return;
        }

        var rootViewController = navigationController.ViewControllers?.FirstOrDefault();

        if (rootViewController == this)
        {
            Dismiss(navigationController);

            return;
        }

        navigationController.PopViewController(true);
    }

    private bool IsCovered(UINavigationController navigationController)
    {
        var searchController = NavigationItem.SearchController;
        var presentedViewController = navigationController.PresentedViewController;

        if (presentedViewController != null && presentedViewController != searchController)
        {
            return true;
        }

        return searchController?.PresentedViewController != null;
    }

    private void Dismiss(UINavigationController navigationController)
    {
        var presentingViewController = navigationController.PresentingViewController;

        if (presentingViewController == null)
        {
            return;
        }

        if (_isDismissing || navigationController.IsBeingDismissed)
        {
            return;
        }

        _isDismissing = true;

        presentingViewController.DismissViewController(true, () => _isDismissing = false);
    }

    private async void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(100)).ConfigureAwait(false);

        InvokeOnMainThread(() => TableView.ReloadData());
    }

    private void OnSearchTextChanged(object? sender, UISearchBarTextChangedEventArgs e)
    {
        if (Item is null)
        {
            return;
        }

        Item.FilterQuery = e.SearchText;
    }

    private void OnSearchCancelButtonClicked(object? sender, EventArgs e)
    {
        if (Item is null)
        {
            return;
        }

        Item.FilterQuery = null;
    }
}
