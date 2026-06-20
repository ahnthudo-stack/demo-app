using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class ExamSessionPage : ContentPage
{
    private readonly ExamApi _api;

    private StartExamResponseDto? _session;
    private int _index;
    private readonly Dictionary<int, int> _answers = new();
    private readonly ObservableCollection<ExamAnswerVm> _answerItems = new();

    private CancellationTokenSource? _timerCts;
    private CancellationTokenSource? _shimmerCts;

    public ExamSessionPage(ExamApi api)
    {
        _api = api;
        InitializeComponent();
        AnswersList.ItemsSource = _answerItems;
    }

    public void Load(StartExamResponseDto session)
    {
        StartShimmer();
        _session = session;
        _index = 0;
        _answers.Clear();
        LoadingOverlay.IsVisible = true;
        Render();
        StopShimmer();
        LoadingOverlay.IsVisible = false;
        StartTimer();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timerCts?.Cancel();
        _shimmerCts?.Cancel();
    }

    private void Render()
    {
        if (_session == null || _session.Questions.Count == 0)
            return;

        var q = _session.Questions[_index];
        StatusLabel.Text = $"Câu {_index + 1}/{_session.Questions.Count}";
        QuestionLabel.Text = q.Content;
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

        _answerItems.Clear();
        foreach (var a in q.Answers)
            _answerItems.Add(new ExamAnswerVm(a));

        if (_answers.TryGetValue(q.Id, out var selectedId))
        {
            var selected = _answerItems.FirstOrDefault(x => x.Id == selectedId);
            AnswersList.SelectedItem = selected;
        }
        else
        {
            AnswersList.SelectedItem = null;
        }
    }

    private void StartTimer()
    {
        _timerCts?.Cancel();
        _timerCts = new CancellationTokenSource();

        if (_session?.DurationMinutes is not int minutes || minutes <= 0 || _session.StartedAt == default)
        {
            TimerLabel.Text = "--:--";
            return;
        }

        var end = _session.StartedAt.ToUniversalTime().AddMinutes(minutes);
        var ct = _timerCts.Token;

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                var remain = end - DateTime.UtcNow;
                if (remain < TimeSpan.Zero) remain = TimeSpan.Zero;
                MainThread.BeginInvokeOnMainThread(() => TimerLabel.Text = $"{(int)remain.TotalMinutes:00}:{remain.Seconds:00}");

                if (remain == TimeSpan.Zero)
                    break;

                await Task.Delay(1000, ct);
            }
        }, ct);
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

    private void OnAnswerSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_session == null) return;
        if (e.CurrentSelection.FirstOrDefault() is not ExamAnswerVm selected) return;

        var q = _session.Questions[_index];
        _answers[q.Id] = selected.Id;
    }

    private async void OnQuestionImageTapped(object? sender, TappedEventArgs e)
    {
        if (!QuestionImage.IsVisible || QuestionImage.Source == null || _session == null || _session.Questions.Count <= _index)
            return;

        var media = MediaUrlResolver.ToAbsolute(_session.Questions[_index].MediaUrl);
        if (string.IsNullOrWhiteSpace(media))
            return;

        await Navigation.PushModalAsync(new NavigationPage(new ImagePreviewPage(media)));
    }

    private void OnPrevClicked(object sender, EventArgs e)
    {
        if (_session == null) return;
        if (_index <= 0) return;
        _index--;
        Render();
    }

    private void OnNextClicked(object sender, EventArgs e)
    {
        if (_session == null) return;
        if (_index >= _session.Questions.Count - 1) return;
        _index++;
        Render();
    }

    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        if (_session == null) return;

        var ok = await DisplayAlert("Nộp bài", "Bạn chắc chắn muốn nộp bài?", "Nộp", "Hủy");
        if (!ok) return;

        try
        {
            var resp = await _api.SubmitAsync(new SubmitExamRequestDto
            {
                SessionId = _session.SessionId,
                SubmitToken = _session.SubmitToken,
                UserAnswers = new Dictionary<int, int>(_answers)
            });

            var page = App.Services.GetRequiredService<ExamResultDetailPage>();
            page.LoadFromSubmit(_session, resp);
            await Navigation.PushAsync(page);
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Nộp bài thất bại.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Nộp bài thất bại: {ex.Message}", "OK");
        }
    }

    private sealed class ExamAnswerVm
    {
        public int Id { get; }
        public string Content { get; }

        public ExamAnswerVm(ExamAnswerDto dto)
        {
            Id = dto.Id;
            Content = dto.Content;
        }
    }
}

