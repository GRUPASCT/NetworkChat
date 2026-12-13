namespace Chat.Client.Infrastructure;

public interface IDialogService
{
    string? PickImage();

    string? PickSavePath(string suggestedName);

    void ShowError(string message);
}
