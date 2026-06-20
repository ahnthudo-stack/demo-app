using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class ExamHistoryPage : ContentPage
{
    private readonly ExamHistoryApi _api;
    private readonly ObservableCollection<HistoryVm> _items = new();
    private readonly List<HistoryVm> _allItems = new();
    private HistoryFilter _filter = HistoryFilter.All;

    public ExamHistoryPage(ExamHistoryApi api)
    {
        _api = api;
        InitializeComponent();
        HistoryList.ItemsSource = _items;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            SetLoading(true);
            var list = await _api.GetMyHistoryAsync();
            _allItems.Clear();
            foreach (var x in list)
                _allItems.Add(new HistoryVm(x));

            ApplyFilter();
            UpdateStats();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không tải được lịch sử.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không tải được lịch sử: {ex.Message}", "OK");
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not HistoryVm vm)
            return;
        if (sender is CollectionView cv) cv.SelectedItem = null;

        await OpenDetailAsync(vm.ResultId);
    }

    private async Task OpenDetailAsync(int resultId)
    {
        var page = App.Services.GetRequiredService<ExamResultDetailPage>();
        await page.LoadFromHistoryAsync(resultId);
        await Navigation.PushAsync(page);
    }

    private async void OnViewDetailClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: HistoryVm vm })
            return;

        await OpenDetailAsync(vm.ResultId);
    }

    private async void OnRedoWrongFromHistoryClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: HistoryVm vm })
            return;

        try
        {
            var result = await _api.GetResultAsync(vm.ResultId);
            var page = App.Services.GetRequiredService<PracticeQuizPage>();
            await page.LoadWrongByExamResultAsync(result);
            await Navigation.PushAsync(page);
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Không thể mở ôn sai", ex.TryGetServerMessage() ?? "Vui lòng thử lại sau.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không thể mở ôn sai", ex.Message, "OK");
        }
    }

    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        HistoryList.IsVisible = !isLoading;
        EmptyLabel.IsVisible = false;
    }

    private void ApplyFilter()
    {
        IEnumerable<HistoryVm> source = _filter switch
        {
            HistoryFilter.Passed => _allItems.Where(x => x.IsPassed),
            HistoryFilter.Failed => _allItems.Where(x => !x.IsPassed),
            _ => _allItems
        };

        _items.Clear();
        foreach (var item in source)
            _items.Add(item);

        EmptyLabel.IsVisible = _items.Count == 0;
        SummaryLabel.Text = _filter switch
        {
            HistoryFilter.Passed => $"Đang hiển thị {_items.Count} lần thi Đậu",
            HistoryFilter.Failed => $"Đang hiển thị {_items.Count} lần thi Rớt",
            _ => $"Đang hiển thị toàn bộ {_items.Count} lần thi"
        };

        AllFilterButton.Style = _filter == HistoryFilter.All
            ? (Style)Resources["SecondaryButton"]
            : (Style)Resources["OutlineButton"];
        PassedFilterButton.Style = _filter == HistoryFilter.Passed
            ? (Style)Resources["SecondaryButton"]
            : (Style)Resources["OutlineButton"];
        FailedFilterButton.Style = _filter == HistoryFilter.Failed
            ? (Style)Resources["SecondaryButton"]
            : (Style)Resources["OutlineButton"];
    }

    private void UpdateStats()
    {
        var total = _allItems.Count;
        var passed = _allItems.Count(x => x.IsPassed);
        var failed = total - passed;
        var passRate = total > 0 ? (passed * 100.0 / total) : 0;

        TotalCountLabel.Text = total.ToString();
        PassedCountLabel.Text = passed.ToString();
        FailedCountLabel.Text = failed.ToString();
        SummaryLabel.Text = $"{SummaryLabel.Text} • Tỷ lệ đậu: {passRate:0.#}%";
    }

    private void OnAllFilterClicked(object sender, EventArgs e)
    {
        _filter = HistoryFilter.All;
        ApplyFilter();
        UpdateStats();
    }

    private void OnPassedFilterClicked(object sender, EventArgs e)
    {
        _filter = HistoryFilter.Passed;
        ApplyFilter();
        UpdateStats();
    }

    private void OnFailedFilterClicked(object sender, EventArgs e)
    {
        _filter = HistoryFilter.Failed;
        ApplyFilter();
        UpdateStats();
    }

    private enum HistoryFilter
    {
        All,
        Passed,
        Failed
    }

    private sealed class HistoryVm
    {
        public int ResultId { get; }
        public bool IsPassed { get; }
        public string Title { get; }
        public string Status { get; }
        public Color StatusColor { get; }
        public string Meta { get; }

        public HistoryVm(ExamHistoryItemDto dto)
        {
            ResultId = dto.Id;
            IsPassed = dto.IsPassed == true;
            Title = dto.ExamTitle ?? $"Kết quả #{dto.Id}";
            var score = dto.Score ?? 0;
            var status = IsPassed ? "ĐẬU" : "RỚT";
            var critical = dto.FailedByCritical == true ? " • Liệt" : "";
            var when = (dto.FinishedAt ?? dto.StartedAt).ToLocalTime().ToString("g");
            Status = status + critical;
            StatusColor = IsPassed ? Color.FromArgb("#2E7D32") : Color.FromArgb("#C62828");
            Meta = $"Điểm: {score} • {when}";
        }
    }
}

