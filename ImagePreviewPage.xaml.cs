namespace appBLXgiaothong;

public partial class ImagePreviewPage : ContentPage
{
    private const double MinScale = 1;
    private const double MaxScale = 4;
    private const double DoubleTapScale = 2;

    private double _currentScale = MinScale;
    private double _startScale = MinScale;
    private double _xOffset;
    private double _yOffset;
    private double _panStartX;
    private double _panStartY;

    public ImagePreviewPage(string imageUrl)
    {
        InitializeComponent();
        PreviewImage.Source = ImageSource.FromUri(new Uri(imageUrl));
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status == GestureStatus.Started)
        {
            _startScale = _currentScale;
            PreviewImage.AnchorX = 0;
            PreviewImage.AnchorY = 0;
        }
        else if (e.Status == GestureStatus.Running)
        {
            _currentScale = Clamp(_startScale * e.Scale, MinScale, MaxScale);
            PreviewImage.Scale = _currentScale;
            ApplyBoundedTranslation(_xOffset, _yOffset);
        }
        else if (e.Status == GestureStatus.Completed)
        {
            _xOffset = PreviewImage.TranslationX;
            _yOffset = PreviewImage.TranslationY;
        }
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (_currentScale <= MinScale)
            return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _panStartX = _xOffset;
                _panStartY = _yOffset;
                break;
            case GestureStatus.Running:
                ApplyBoundedTranslation(_panStartX + e.TotalX, _panStartY + e.TotalY);
                break;
            case GestureStatus.Completed:
                _xOffset = PreviewImage.TranslationX;
                _yOffset = PreviewImage.TranslationY;
                break;
        }
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (_currentScale > MinScale)
        {
            ResetTransform();
        }
        else
        {
            _currentScale = DoubleTapScale;
            PreviewImage.Scale = _currentScale;
            ApplyBoundedTranslation(_xOffset, _yOffset);
            _xOffset = PreviewImage.TranslationX;
            _yOffset = PreviewImage.TranslationY;
        }
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private void ApplyBoundedTranslation(double targetX, double targetY)
    {
        var containerWidth = PreviewContainer.Width;
        var containerHeight = PreviewContainer.Height;
        var imageWidth = PreviewImage.Width;
        var imageHeight = PreviewImage.Height;
        if (containerWidth <= 0 || containerHeight <= 0 || imageWidth <= 0 || imageHeight <= 0)
        {
            PreviewImage.TranslationX = targetX;
            PreviewImage.TranslationY = targetY;
            return;
        }

        var scaledWidth = imageWidth * _currentScale;
        var scaledHeight = imageHeight * _currentScale;
        var maxX = Math.Max(0, (scaledWidth - containerWidth) / 2);
        var maxY = Math.Max(0, (scaledHeight - containerHeight) / 2);

        PreviewImage.TranslationX = Clamp(targetX, -maxX, maxX);
        PreviewImage.TranslationY = Clamp(targetY, -maxY, maxY);
    }

    private static double Clamp(double value, double min, double max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    private void ResetTransform()
    {
        _currentScale = MinScale;
        _startScale = MinScale;
        _xOffset = 0;
        _yOffset = 0;
        PreviewImage.Scale = MinScale;
        PreviewImage.TranslationX = 0;
        PreviewImage.TranslationY = 0;
    }
}

