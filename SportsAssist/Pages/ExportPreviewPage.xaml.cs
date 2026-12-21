using SportsAssist.Services;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class ExportPreviewPage : ContentPage
{
    private readonly ExportArtifact _artifact;

    public ExportPreviewPage(ExportArtifact artifact)
    {
        InitializeComponent();
        _artifact = artifact;

        TitleLabel.Text = artifact.Title;
        BadgeLabel.Text = artifact.FormatBadge;
        SubLabel.Text = Path.GetFileName(artifact.FilePath);

        if (artifact.PreviewImagePaths.Count > 0)
        {
            ImagesContainer.IsVisible = true;
            for (int i = 0; i < artifact.PreviewImagePaths.Count; i++)
            {
                if (artifact.PreviewImagePaths.Count > 1)
                {
                    ImagesContainer.Children.Add(new Label
                    {
                        Text = $"Page {i + 1} of {artifact.PreviewImagePaths.Count}",
                        FontSize = 12,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#94A3B8"),
                        HorizontalOptions = LayoutOptions.Center
                    });
                }

                var border = new Border
                {
                    BackgroundColor = Color.FromArgb("#1E293B"),
                    Stroke = Color.FromArgb("#475569"),
                    StrokeThickness = 1,
                    Padding = 6,
                    Content = new Image
                    {
                        Source = ImageSource.FromFile(artifact.PreviewImagePaths[i]),
                        Aspect = Aspect.AspectFit,
                        MaximumHeightRequest = 560
                    }
                };
                ImagesContainer.Children.Add(border);
            }
        }

        if (!string.IsNullOrWhiteSpace(artifact.TextPreview))
        {
            TextPreviewCard.IsVisible = true;
            TextPreviewLabel.Text = artifact.TextPreview;
        }

        if (artifact.CanCopyText && !string.IsNullOrWhiteSpace(artifact.TextPreview))
        {
            CopyButton.IsVisible = true;
        }
        else
        {
            Grid.SetColumn(ShareButton, 1);
            Grid.SetColumnSpan(ShareButton, 2);
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
        => await Navigation.PopAsync();

    private async void OnCopyClicked(object sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_artifact.TextPreview))
        {
            await Clipboard.Default.SetTextAsync(_artifact.TextPreview);
            await AppDialogs.InfoAsync(this, "Copied", "Copied to clipboard — ready to paste into your parent chat.");
        }
    }

    private async void OnShareClicked(object sender, EventArgs e)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_artifact.FilePath) && File.Exists(_artifact.FilePath))
            {
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = _artifact.Title,
                    File = new ShareFile(_artifact.FilePath)
                });
            }
            else if (!string.IsNullOrWhiteSpace(_artifact.TextPreview))
            {
                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Title = _artifact.Title,
                    Text = _artifact.TextPreview
                });
            }
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Share Error", ex.Message);
        }
    }
}
