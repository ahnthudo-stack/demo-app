using appBLXgiaothong.Api;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class SignsPage : ContentPage
{
    private readonly TrafficSignsApi _api;

    private readonly ObservableCollection<SignVm> _items = new();
    private List<SignCategoryDto> _categories = new();

    public SignsPage(TrafficSignsApi api)
    {
        _api = api;
        InitializeComponent();
        SignsList.ItemsSource = _items;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_categories.Count == 0)
        {
            await LoadCategoriesAsync();
            await LoadSignsAsync();
        }
    }

    private async Task LoadCategoriesAsync()
    {
        try
        {
            _categories = await _api.GetCategoriesAsync();
            CategoryPicker.ItemsSource = new List<string> { "Tất cả" }.Concat(_categories.Select(c => c.Name)).ToList();
            CategoryPicker.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không tải được loại biển báo: {ex.Message}", "OK");
        }
    }

    private async Task LoadSignsAsync()
    {
        try
        {
            var selectedIndex = CategoryPicker.SelectedIndex;
            int? categoryId = null;
            if (selectedIndex > 0 && selectedIndex - 1 < _categories.Count)
                categoryId = _categories[selectedIndex - 1].Id;

            var keyword = KeywordEntry.Text;
            var signs = await _api.GetSignsAsync(categoryId, keyword);

            _items.Clear();
            foreach (var s in signs)
                _items.Add(new SignVm(s));

            ResultMetaLabel.Text = $"Tìm thấy {_items.Count} biển báo";
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không tải được danh sách biển báo.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không tải được danh sách biển báo: {ex.Message}", "OK");
        }
    }

    private async void OnSearchClicked(object sender, EventArgs e) => await LoadSignsAsync();
    private async void OnSearchCompleted(object sender, EventArgs e) => await LoadSignsAsync();

    private async void OnCategoryChanged(object sender, EventArgs e) => await LoadSignsAsync();

    private async void OnSignImageTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not string imageSource || string.IsNullOrWhiteSpace(imageSource))
            return;
        await Navigation.PushModalAsync(new NavigationPage(new ImagePreviewPage(imageSource)));
    }

    private sealed class SignVm
    {
        public string DisplayTitle { get; }
        public string CategoryName { get; }
        public string ShortDescription { get; }
        public string? ImageSource { get; }
        public bool HasImage => !string.IsNullOrWhiteSpace(ImageSource);

        public SignVm(TrafficSignDto dto)
        {
            DisplayTitle = string.Join(" - ", new[] { dto.Code, dto.Name }.Where(x => !string.IsNullOrWhiteSpace(x)));
            CategoryName = dto.Category?.Name ?? "";
            ShortDescription = (dto.Description ?? "").Replace("\r", " ").Replace("\n", " ");
            ImageSource = MediaUrlResolver.ToAbsolute(dto.ImageUrl);
        }
    }
}

