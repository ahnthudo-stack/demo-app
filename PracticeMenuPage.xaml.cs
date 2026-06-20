using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;

namespace appBLXgiaothong;

public partial class PracticeMenuPage : ContentPage
{
    private readonly string[] _licenseTypes = ["B1", "B2", "C", "D", "E", "F"];

    public PracticeMenuPage()
    {
        InitializeComponent();
        LicensePicker.ItemsSource = _licenseTypes.ToList();
        LicensePicker.SelectedIndex = Array.IndexOf(_licenseTypes, "B2") >= 0 ? Array.IndexOf(_licenseTypes, "B2") : 0;
    }

    private string GetLicense()
    {
        var idx = LicensePicker.SelectedIndex;
        if (idx < 0 || idx >= _licenseTypes.Length) return "B2";
        return _licenseTypes[idx];
    }

    private async Task OpenCategoryAsync(int categoryId)
    {
        var page = App.Services.GetRequiredService<PracticeQuizPage>();
        await page.LoadByCategoryAsync(categoryId, GetLicense());
        await Navigation.PushAsync(page);
    }

    private async void OnTheoryQuestionsClicked(object sender, EventArgs e)
    {
        var options = new Dictionary<string, int>
        {
            ["1 - Quy tắc chung"] = 1,
            ["2 - Nghiệp vụ vận tải"] = 2,
            ["3 - Văn hoá, đạo đức"] = 3,
            ["4 - Kỹ thuật lái xe"] = 4,
            ["5 - Cấu tạo & sửa chữa"] = 5
        };

        var choice = await DisplayActionSheet("Chọn chương lý thuyết", "Hủy", null, options.Keys.ToArray());
        if (choice == "Hủy" || string.IsNullOrWhiteSpace(choice)) return;

        await OpenCategoryAsync(options[choice]);
    }

    private async void OnCriticalClicked(object sender, EventArgs e)
    {
        var page = App.Services.GetRequiredService<PracticeQuizPage>();
        await page.LoadCriticalAsync(GetLicense());
        await Navigation.PushAsync(page);
    }

    private async void OnWrongClicked(object sender, EventArgs e)
    {
        var page = App.Services.GetRequiredService<PracticeQuizPage>();
        await page.LoadWrongAsync();
        await Navigation.PushAsync(page);
    }
}

