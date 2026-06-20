using System;
using System.Collections.ObjectModel;
using System.Linq;
using appBLXgiaothong.Models;
using appBLXgiaothong.Services;
using Microsoft.Maui.Controls;

namespace appBLXgiaothong;

public partial class CategoryPage : ContentPage
{
    private readonly QuestionService _qs = new QuestionService();
    private readonly ObservableCollection<Question> _questions = new();

    public CategoryPage(string category)
    {
        InitializeComponent();

        Title = category;

        // Set TitleLabel if generated field missing
        var titleLabel = FindByName("TitleLabel") as Label;
        if (titleLabel != null)
            titleLabel.Text = category;

        // Load and filter questions
        var items = _qs.GetAllQuestions()
                       .Where(q => string.Equals(q.Category, category, StringComparison.OrdinalIgnoreCase))
                       .ToList();

        foreach (var q in items)
            _questions.Add(q);

        // Try to set ItemsSource on QuestionsList (fallback if generated field not present)
        var questionsCollection = FindByName("QuestionsList") as CollectionView;
        if (questionsCollection != null)
        {
            questionsCollection.ItemsSource = _questions;
            // Ensure event handler is wired (in case XAML didn't wire it)
            questionsCollection.SelectionChanged -= OnQuestionSelected;
            questionsCollection.SelectionChanged += OnQuestionSelected;
        }
    }

    private async void OnQuestionSelected(object sender, SelectionChangedEventArgs e)
    {
        var selected = e.CurrentSelection.FirstOrDefault() as Question;
        if (selected == null)
            return;

        var options = selected.Options?.ToArray() ?? Array.Empty<string>();
        if (options.Length == 0)
        {
            await DisplayAlert("Thông báo", "Câu hỏi không có đáp án mẫu.", "OK");
            if (sender is CollectionView cv) cv.SelectedItem = null;
            return;
        }

        string chosen = await DisplayActionSheet(selected.Content, "Hủy", null, options);
        if (string.IsNullOrEmpty(chosen) || chosen == "Hủy")
        {
            if (sender is CollectionView cv2) cv2.SelectedItem = null;
            return;
        }

        var chosenIndex = Array.IndexOf(options, chosen);
        var correctIndex = selected.CorrectAnswerIndex;

        if (chosenIndex == correctIndex)
            await DisplayAlert("Kết quả", "Đúng!\n\n" + (string.IsNullOrWhiteSpace(selected.Explanation) ? "" : $"Giải thích: {selected.Explanation}"), "OK");
        else
        {
            string correctText = correctIndex >= 0 && correctIndex < options.Length ? options[correctIndex] : "(Không xác định)";
            await DisplayAlert("Kết quả", $"Sai. Đáp án đúng: {correctText}\n\n{(string.IsNullOrWhiteSpace(selected.Explanation) ? "" : $"Giải thích: {selected.Explanation}")}", "OK");
        }

        if (sender is CollectionView cv3) cv3.SelectedItem = null;
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}