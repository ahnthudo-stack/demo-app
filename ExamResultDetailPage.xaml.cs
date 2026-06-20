using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class ExamResultDetailPage : ContentPage
{
    private readonly ExamHistoryApi _historyApi;
    private readonly ObservableCollection<ResultDetailVm> _items = new();
    private readonly List<ResultDetailVm> _allItems = new();
    private List<ResultDetailVm> _wrongItems = new();
    private ExamResultDetailDto? _redoSourceResult;
    private int _wrongNavIndex = -1;

    public ExamResultDetailPage(ExamHistoryApi historyApi)
    {
        _historyApi = historyApi;
        InitializeComponent();
        DetailList.ItemsSource = _items;
    }

    public void LoadFromSubmit(StartExamResponseDto session, SubmitExamResponseDto submit)
    {
        HeaderLabel.Text = session.Title;
        MetaLabel.Text = $"{(submit.IsPassed ? "ĐẠT" : "TRƯỢT")} • Điểm {submit.Score}/{submit.TotalQuestions}" +
                         (submit.FailedByCritical ? " • Trượt do điểm liệt" : "");

        _allItems.Clear();
        foreach (var d in submit.Details)
        {
            var q = session.Questions.FirstOrDefault(x => x.Id == d.QuestionId);
            var questionContent = q?.Content ?? $"Câu {d.QuestionId}";
            var correctAnswer = q?.Answers.FirstOrDefault(a => a.Id == d.CorrectAnswerId)?.Content;
            _allItems.Add(new ResultDetailVm(d.QuestionId, questionContent, d.IsCorrect, correctAnswer, d.Explanation));
        }

        _redoSourceResult = new ExamResultDetailDto
        {
            Id = submit.ExamResultId,
            ExamTitle = session.Title,
            Score = submit.Score,
            IsPassed = submit.IsPassed,
            FailedByCritical = submit.FailedByCritical,
            Details = submit.Details.Select(d =>
            {
                var q = session.Questions.FirstOrDefault(x => x.Id == d.QuestionId);
                return new ExamResultQuestionDetailDto
                {
                    QuestionId = d.QuestionId,
                    QuestionContent = q?.Content ?? $"Câu {d.QuestionId}",
                    IsCorrect = d.IsCorrect,
                    Explanation = d.Explanation,
                    Answers = (q?.Answers ?? [])
                        .Select(a => new ExamResultAnswerDto
                        {
                            Id = a.Id,
                            Content = a.Content,
                            IsCorrect = d.CorrectAnswerId.HasValue && a.Id == d.CorrectAnswerId.Value
                        }).ToList()
                };
            }).ToList()
        };

        ApplyFilter();
    }

    public async Task LoadFromHistoryAsync(int resultId)
    {
        var result = await _historyApi.GetResultAsync(resultId);
        _redoSourceResult = result;
        HeaderLabel.Text = result.ExamTitle ?? $"Kết quả #{result.Id}";
        MetaLabel.Text = $"{(result.IsPassed == true ? "ĐẠT" : "TRƯỢT")} • Điểm {result.Score ?? 0}" +
                         (result.FailedByCritical == true ? " • Trượt do điểm liệt" : "");

        _allItems.Clear();
        foreach (var d in result.Details)
        {
            var correctAnswer = d.Answers.FirstOrDefault(a => a.IsCorrect == true)?.Content;
            _allItems.Add(new ResultDetailVm(d.QuestionId, d.QuestionContent, d.IsCorrect, correctAnswer, d.Explanation));
        }

        ApplyFilter();
    }

    private void OnWrongOnlyToggled(object? sender, ToggledEventArgs e)
    {
        ApplyFilter();
    }

    private void OnPrevWrongClicked(object? sender, EventArgs e)
    {
        if (_wrongItems.Count == 0)
            return;

        _wrongNavIndex = _wrongNavIndex <= 0 ? _wrongItems.Count - 1 : _wrongNavIndex - 1;
        ScrollToWrongIndex();
    }

    private void OnNextWrongClicked(object? sender, EventArgs e)
    {
        if (_wrongItems.Count == 0)
            return;

        _wrongNavIndex = _wrongNavIndex >= _wrongItems.Count - 1 ? 0 : _wrongNavIndex + 1;
        ScrollToWrongIndex();
    }

    private void ScrollToWrongIndex()
    {
        if (_wrongItems.Count == 0 || _wrongNavIndex < 0 || _wrongNavIndex >= _wrongItems.Count)
            return;

        var target = _wrongItems[_wrongNavIndex];
        DetailList.ScrollTo(target, position: ScrollToPosition.Center, animate: true);
        WrongNavStatusLabel.Text = $"{_wrongNavIndex + 1}/{_wrongItems.Count} câu sai";
    }

    private void ApplyFilter()
    {
        var wrongOnly = WrongOnlySwitch.IsToggled;
        _wrongItems = _allItems.Where(x => !x.IsCorrect).ToList();
        var source = wrongOnly ? _wrongItems : _allItems;

        _items.Clear();
        foreach (var item in source)
            _items.Add(item);

        WrongNavPanel.IsVisible = wrongOnly && _wrongItems.Count > 0;
        RedoWrongButton.IsVisible = _wrongItems.Count > 0;
        WrongSummaryLabel.Text = _wrongItems.Count == 0
            ? "Bạn đã làm đúng toàn bộ câu hỏi trong bài thi này."
            : $"Bạn sai {_wrongItems.Count}/{_allItems.Count} câu. Nên làm lại phần câu sai để nhớ lâu hơn.";
        _wrongNavIndex = _wrongItems.Count > 0 ? 0 : -1;
        WrongNavStatusLabel.Text = _wrongItems.Count > 0 ? $"1/{_wrongItems.Count} câu sai" : "0/0 câu sai";

        if (_wrongNavIndex >= 0)
            MainThread.BeginInvokeOnMainThread(ScrollToWrongIndex);
    }

    private async void OnRedoWrongClicked(object sender, EventArgs e)
    {
        try
        {
            if (_redoSourceResult == null)
            {
                await DisplayAlert("Không thể mở ôn sai", "Không tìm thấy dữ liệu câu sai của bài thi này.", "OK");
                return;
            }
            var page = App.Services.GetRequiredService<PracticeQuizPage>();
            await page.LoadWrongByExamResultAsync(_redoSourceResult);
            await Navigation.PushAsync(page);
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Không thể mở luyện sai", ex.TryGetServerMessage() ?? "Vui lòng thử lại sau.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không thể mở luyện sai", ex.Message, "OK");
        }
    }

    private sealed class ResultDetailVm
    {
        public string QuestionIdText { get; }
        public string QuestionContent { get; }
        public string StatusText { get; }
        public Color StatusColor { get; }
        public string CorrectAnswerText { get; }
        public string Explanation { get; }
        public bool IsCorrect { get; }

        public ResultDetailVm(int questionId, string questionContent, bool isCorrect, string? correctAnswer, string? explanation)
        {
            QuestionIdText = $"Câu {questionId}";
            QuestionContent = questionContent;
            IsCorrect = isCorrect;
            StatusText = isCorrect ? "Đúng" : "Sai";
            StatusColor = isCorrect ? Colors.Green : Colors.Red;
            CorrectAnswerText = string.IsNullOrWhiteSpace(correctAnswer) ? "" : $"Đáp án đúng: {correctAnswer}";
            Explanation = string.IsNullOrWhiteSpace(explanation) ? "" : explanation;
        }
    }
}

