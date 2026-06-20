using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class ExamListPage : ContentPage
{
    private readonly ExamApi _api;
    private readonly ObservableCollection<ExamListVm> _items = new();

    private readonly string[] _licenseTypes = ["B1", "B2", "C", "D", "E", "F"];

    public ExamListPage(ExamApi api)
    {
        _api = api;
        InitializeComponent();

        LicensePicker.ItemsSource = _licenseTypes.ToList();
        LicensePicker.SelectedIndex = Array.IndexOf(_licenseTypes, "B2") >= 0 ? Array.IndexOf(_licenseTypes, "B2") : 0;

        ExamList.ItemsSource = _items;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var license = GetSelectedLicenseType();
        try
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            EmptyLabel.IsVisible = false;

            var list = await _api.GetExamListAsync(license);
            _items.Clear();
            foreach (var x in list)
            {
                _items.Add(new ExamListVm(x));
            }

            EmptyLabel.IsVisible = _items.Count == 0;
            if (_items.Count == 0)
                EmptyLabel.Text = $"Chưa có bộ đề cho hạng {license}. Hãy chạy lại backend để seed đề cho hạng này.";
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không tải được danh sách đề.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không tải được danh sách đề: {ex.Message}", "OK");
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }

    private string GetSelectedLicenseType()
    {
        var idx = LicensePicker.SelectedIndex;
        if (idx < 0 || idx >= _licenseTypes.Length) return "B2";
        return _licenseTypes[idx];
    }

    private async void OnLicenseChanged(object sender, EventArgs e) => await LoadAsync();

    private async void OnExamSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ExamListVm selected)
            return;

        if (sender is CollectionView cv) cv.SelectedItem = null;

        var shuffle = true;
        try
        {
            var start = await _api.StartAsync(selected.Id, shuffleAnswers: shuffle);
            var page = App.Services.GetRequiredService<ExamSessionPage>();
            page.Load(start);
            await Navigation.PushAsync(page);
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không thể bắt đầu phiên thi.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không thể bắt đầu phiên thi: {ex.Message}", "OK");
        }
    }

    private async void OnHistoryClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(App.Services.GetRequiredService<ExamHistoryPage>());

    private sealed class ExamListVm
    {
        public int Id { get; }
        public string Title { get; }
        public string Meta { get; }

        public ExamListVm(ExamListItemDto dto)
        {
            Id = dto.Id;
            Title = dto.Title;
            var total = dto.TotalQuestions ?? 0;
            var dur = dto.DurationMinutes ?? 0;
            var pass = dto.PassScore ?? 0;
            Meta = $"Câu: {total} • Thời gian: {dur} phút • Đạt: {pass}";
        }
    }
}

