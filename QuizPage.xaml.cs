namespace appBLXgiaothong;

public partial class MainPage : ContentPage
{
    public class Question
    {
        public string Text { get; set; }
        public string Image { get; set; }
        public string[] Answers { get; set; }
        public int CorrectIndex { get; set; }
    }

    List<Question> questions = new List<Question> {
        new Question { Text = "Biển nào báo hiệu 'Giao nhau với đường ưu tiên'?", Image = "bien_1.png", Answers = new[] { "Biển 1", "Biển 2", "Biển 3", "Cả 3 biển" }, CorrectIndex = 2 },
        new Question { Text = "Biển nào chỉ dẫn 'Đường dành cho ô tô'?", Image = "bien_2.png", Answers = new[] { "Biển 1", "Biển 2", "Biển 3", "Không biển nào" }, CorrectIndex = 1 },
        new Question { Text = "Gặp biển nào người lái xe phải nhường đường cho người đi bộ?", Image = "bien_3.png", Answers = new[] { "Biển 1", "Biển 2", "Biển 3", "Biển 1 và 3" }, CorrectIndex = 0 }
    };

    int currentIndex = 0;

    public MainPage()
    {
        InitializeComponent();
        LoadQuestion();
    }

    void LoadQuestion()
    {
        var q = questions[currentIndex];
        lblStatus.Text = $"Câu hỏi {currentIndex + 1}/{questions.Count}";
        lblQuestion.Text = q.Text;
        imgSign.Source = string.IsNullOrEmpty(q.Image) ? "dotnet_bot.png" : q.Image;
        btnAns1.Text = q.Answers[0];
        btnAns2.Text = q.Answers[1];
        btnAns3.Text = q.Answers[2];
        btnAns4.Text = q.Answers[3];
        btnAns1.BackgroundColor = btnAns2.BackgroundColor = btnAns3.BackgroundColor = btnAns4.BackgroundColor = Color.FromArgb("#E0E0E0");
    }

    async void OnAnswerClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        int selectedIndex = (btn == btnAns1) ? 0 : (btn == btnAns2) ? 1 : (btn == btnAns3) ? 2 : 3;

        if (selectedIndex == questions[currentIndex].CorrectIndex)
        {
            btn.BackgroundColor = Colors.Green;
            await DisplayAlert("Chính xác!", "Bạn đã chọn đúng.", "OK");
        }
        else
        {
            btn.BackgroundColor = Colors.Red;
            await DisplayAlert("Sai rồi!", "Hãy thử lại nhé.", "OK");
        }
    }

    void OnNextClicked(object sender, EventArgs e)
    {
        currentIndex = (currentIndex + 1) % questions.Count;
        LoadQuestion();
    }
    // Hàm chuyển về câu trước đó
    void OnPreviousClicked(object sender, EventArgs e)
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            LoadQuestion();
        }
        else
        {
            // Nếu đang ở câu 1 thì quay về câu cuối cùng
            currentIndex = questions.Count - 1;
            LoadQuestion();
        }
    }
}
