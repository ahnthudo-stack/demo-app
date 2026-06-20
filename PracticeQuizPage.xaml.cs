using appBLXgiaothong.Api;

namespace appBLXgiaothong;

public partial class PracticeQuizPage : ContentPage
{
    private readonly PracticeApi _api;
    private CancellationTokenSource? _shimmerCts;
    private List<PracticeQuestionDto> _questions = new();
    private readonly HashSet<int> _attemptedWrongQuestionIds = new();
    private readonly HashSet<int> _fixedWrongQuestionIds = new();
    private int _index;
    private bool _answered;
    private bool _isWrongMode;
    private bool _completionShown;
    private string? _wrongModeTitle;
    private int? _sourceExamResultId;

    public PracticeQuizPage(PracticeApi api)
    {
        _api = api;
        InitializeComponent();
    }

    public async Task LoadCriticalAsync(string licenseType)
    {
        Title = "Câu điểm liệt";
        _isWrongMode = false;
        _attemptedWrongQuestionIds.Clear();
        _fixedWrongQuestionIds.Clear();
        _completionShown = false;
        _wrongModeTitle = null;
        _sourceExamResultId = null;
        await LoadWithSkeletonAsync(() => _api.GetCriticalAsync(licenseType));
    }

    public async Task LoadByCategoryAsync(int categoryId, string licenseType)
    {
        Title = $"Chương {categoryId}";
        _isWrongMode = false;
        _attemptedWrongQuestionIds.Clear();
        _fixedWrongQuestionIds.Clear();
        _completionShown = false;
        _wrongModeTitle = null;
        _sourceExamResultId = null;
        await LoadWithSkeletonAsync(() => _api.GetByCategoryAsync(categoryId, licenseType));
    }

    public async Task LoadWrongAsync()
    {
        Title = "Câu sai";
        _isWrongMode = true;
        _attemptedWrongQuestionIds.Clear();
        _fixedWrongQuestionIds.Clear();
        _completionShown = false;
        _wrongModeTitle = Title;
        _sourceExamResultId = null;
        await LoadWithSkeletonAsync(() => _api.GetWrongAsync());
    }

    public Task LoadWrongByExamResultAsync(ExamResultDetailDto result)
    {
        Title = $"Ôn sai: {result.ExamTitle ?? $"Bài #{result.Id}"}";
        _isWrongMode = true;
        _attemptedWrongQuestionIds.Clear();
        _fixedWrongQuestionIds.Clear();
        _completionShown = false;
        _wrongModeTitle = Title;
        _sourceExamResultId = result.Id;

        _questions = result.Details
            .Where(d => !d.IsCorrect)
            .Select(d => new PracticeQuestionDto
            {
                Id = d.QuestionId,
                Content = d.QuestionContent,
                Answers = d.Answers.Select(a => new PracticeAnswerDto
                {
                    Id = a.Id,
                    Content = a.Content,
                    IsCorrect = a.IsCorrect
                }).ToList()
            })
            .Where(q => q.Answers.Any(a => a.IsCorrect == true))
            .ToList();

        _index = 0;
        Render();
        return Task.CompletedTask;
    }

    private async Task LoadWithSkeletonAsync(Func<Task<List<PracticeQuestionDto>>> loadAction)
    {
        StartShimmer();
        try
        {
            LoadingOverlay.IsVisible = true;
            _questions = await loadAction();
            _index = 0;
            Render();
        }
        finally
        {
            StopShimmer();
            LoadingOverlay.IsVisible = false;
        }
    }

    private void StartShimmer()
    {
        _shimmerCts?.Cancel();
        _shimmerCts = new CancellationTokenSource();
        var ct = _shimmerCts.Token;
        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await Task.WhenAll(
                        AnimateShimmerAsync(ShimmerBar1, 220),
                        AnimateShimmerAsync(ShimmerBar2, 190),
                        AnimateShimmerAsync(ShimmerBar3, 210)
                    );
                });
            }
        }, ct);
    }

    private void StopShimmer()
    {
        _shimmerCts?.Cancel();
    }

    private static Task AnimateShimmerAsync(VisualElement bar, double laneWidth)
    {
        var travel = Math.Max(0, laneWidth - bar.WidthRequest);
        bar.TranslationX = -bar.WidthRequest;
        return bar.TranslateTo(travel, 0, 700, Easing.SinInOut);
    }

    private async void OnQuestionImageTapped(object? sender, TappedEventArgs e)
    {
        if (!QuestionImage.IsVisible || QuestionImage.Source == null)
            return;

        var q = _questions.Count > _index ? _questions[_index] : null;
        var media = MediaUrlResolver.ToAbsolute(q?.MediaUrl);
        if (string.IsNullOrWhiteSpace(media))
            return;

        await Navigation.PushModalAsync(new NavigationPage(new ImagePreviewPage(media)));
    }

    private void Render()
    {
        if (_questions.Count == 0)
        {
            StatusLabel.Text = "Không có câu hỏi";
            QuestionLabel.Text = "Không tìm thấy dữ liệu.";
            AnswersContainer.Children.Clear();
            QuestionImage.IsVisible = false;
            ExplanationLabel.Text = "";
            return;
        }

        var q = _questions[_index];
        StatusLabel.Text = $"Câu {_index + 1}/{_questions.Count}";
        UpdateWrongProgress();
        QuestionLabel.Text = q.Content;
        ExplanationLabel.Text = "";
        _answered = false;

        var media = MediaUrlResolver.ToAbsolute(q.MediaUrl);
        if (!string.IsNullOrWhiteSpace(media))
        {
            QuestionImage.Source = ImageSource.FromUri(new Uri(media));
            QuestionImage.IsVisible = true;
        }
        else
        {
            QuestionImage.Source = null;
            QuestionImage.IsVisible = false;
        }

        AnswersContainer.Children.Clear();
        foreach (var a in q.Answers)
        {
            var btn = new Button
            {
                Text = a.Content,
                BackgroundColor = Colors.White,
                TextColor = Colors.Black,
                BorderColor = Color.FromArgb("#DDDDDD"),
                BorderWidth = 1,
                CornerRadius = 10,
                Padding = 12
            };
            btn.Clicked += OnAnswerButtonClicked;
            btn.BindingContext = a;
            AnswersContainer.Children.Add(btn);
        }
    }

    private async void OnAnswerButtonClicked(object? sender, EventArgs e)
    {
        if (_answered || sender is not Button btn || btn.BindingContext is not PracticeAnswerDto selected)
            return;

        var q = _questions[_index];
        var correct = q.Answers.FirstOrDefault(a => a.IsCorrect == true);
        if (correct == null)
        {
            await DisplayAlert("Thông báo", "Câu hỏi này không có đáp án đúng trong dữ liệu.", "OK");
            return;
        }

        var isCorrect = selected.Id == correct.Id;
        _answered = true;

        // Highlight all answers: correct=green, selected wrong=red.
        foreach (var child in AnswersContainer.Children.OfType<Button>())
        {
            if (child.BindingContext is not PracticeAnswerDto ans)
                continue;

            if (ans.IsCorrect == true)
            {
                child.BackgroundColor = Color.FromArgb("#E8F5E9");
                child.TextColor = Color.FromArgb("#1B5E20");
                child.BorderColor = Color.FromArgb("#43A047");
            }
            else if (ans.Id == selected.Id)
            {
                child.BackgroundColor = Color.FromArgb("#FFEBEE");
                child.TextColor = Color.FromArgb("#B71C1C");
                child.BorderColor = Color.FromArgb("#E53935");
            }

            child.IsEnabled = false;
        }

        ExplanationLabel.Text = isCorrect
            ? "Đúng. Đáp án bạn chọn là đáp án chuẩn."
            : "Sai. Đáp án màu xanh là đáp án đúng.";

        if (!isCorrect)
            await DisplayAlert("Kết quả", "Sai. Hãy xem lại đáp án đúng.", "OK");
        else
            await DisplayAlert("Kết quả", "Đúng.", "OK");

        if (_isWrongMode)
        {
            _attemptedWrongQuestionIds.Add(q.Id);
            if (isCorrect)
                _fixedWrongQuestionIds.Add(q.Id);
            UpdateWrongProgress();

            // When user has fixed all wrong questions in this session, show a one-time completion popup.
            if (!_completionShown && _questions.Count > 0 && _fixedWrongQuestionIds.Count >= _questions.Count)
            {
                _completionShown = true;
                await ShowWrongModeCompletedAsync();
            }
        }
    }

    private void OnPrevClicked(object sender, EventArgs e)
    {
        if (_questions.Count == 0) return;
        if (_index <= 0) return;
        _index--;
        Render();
    }

    private void OnNextClicked(object sender, EventArgs e)
    {
        if (_questions.Count == 0) return;
        if (_index >= _questions.Count - 1) return;
        _index++;
        Render();
    }

    private void UpdateWrongProgress()
    {
        if (!_isWrongMode)
        {
            WrongProgressLabel.IsVisible = false;
            WrongProgressLabel.Text = "";
            return;
        }

        var totalWrong = _questions.Count;
        var attempted = _attemptedWrongQuestionIds.Count;
        var fixedCount = _fixedWrongQuestionIds.Count;
        var remaining = Math.Max(0, totalWrong - fixedCount);

        WrongProgressLabel.IsVisible = true;
        WrongProgressLabel.Text = $"Tiến độ sửa sai gần đây: đã sửa đúng {fixedCount}/{totalWrong} câu • đã luyện {attempted} câu • còn {remaining} câu";
    }

    private async Task ShowWrongModeCompletedAsync()
    {
        var title = "Hoàn thành";
        var msg = string.IsNullOrWhiteSpace(_wrongModeTitle)
            ? "Bạn đã ôn đúng toàn bộ câu trong danh sách này."
            : $"Bạn đã ôn đúng toàn bộ câu trong \"{_wrongModeTitle}\".";

        var choice = await DisplayActionSheet(
            title,
            "Đóng",
            null,
            "Quay lại Lịch sử thi",
            "Làm lại lần nữa"
        );

        if (choice == "Quay lại Lịch sử thi")
        {
            await NavigateBackToExamHistoryAsync();
            return;
        }

        if (choice == "Làm lại lần nữa")
        {
            // Reset progress but keep the same question set.
            _attemptedWrongQuestionIds.Clear();
            _fixedWrongQuestionIds.Clear();
            _completionShown = false;
            _index = 0;
            Render();
        }
    }

    private async Task NavigateBackToExamHistoryAsync()
    {
        // Prefer popping back to an existing ExamHistoryPage if it's on the stack.
        var stack = Navigation.NavigationStack;
        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i] is ExamHistoryPage)
            {
                while (Navigation.NavigationStack.Count - 1 > i)
                    await Navigation.PopAsync();
                return;
            }
        }

        // Fallback: push a new history page.
        await Navigation.PushAsync(App.Services.GetRequiredService<ExamHistoryPage>());
    }
}

