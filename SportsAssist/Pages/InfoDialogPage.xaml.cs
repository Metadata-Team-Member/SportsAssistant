namespace SportsAssist.Pages;

public partial class InfoDialogPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _tcs = new();
    private bool _completed;

    public Task<bool> ResultTask => _tcs.Task;

    public InfoDialogPage(string title, string message, string okText = "OK", string? actionText = null)
    {
        InitializeComponent();
        TitleLabel.Text = title;
        MessageLabel.Text = message;
        OkButton.Text = okText.StartsWith("✓") ? okText : $"✓ {okText}";

        if (!string.IsNullOrWhiteSpace(actionText))
        {
            ActionButton.Text = actionText;
            ActionButton.IsVisible = true;
        }
        else
        {
            ActionButton.IsVisible = false;
        }
    }

    private async void OnOkClicked(object sender, EventArgs e)
    {
        await CompleteAsync(false);
    }

    private async void OnActionClicked(object sender, EventArgs e)
    {
        await CompleteAsync(true);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CompleteAsync(false);
        return true;
    }

    private async Task CompleteAsync(bool actionChosen)
    {
        if (_completed) return;
        _completed = true;
        try
        {
            if (Navigation.ModalStack.Contains(this))
                await Navigation.PopModalAsync(animated: false);
        }
        catch
        {
            // Ignore if already popped
        }
        _tcs.TrySetResult(actionChosen);
    }
}
