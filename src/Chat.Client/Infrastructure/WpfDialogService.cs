using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace Chat.Client.Infrastructure;

public sealed class WpfDialogService : IDialogService
{
    public string? PickImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение",
            Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickSavePath(string suggestedName)
    {
        var extension = Path.GetExtension(suggestedName);
        var dialog = new SaveFileDialog
        {
            Title = "Сохранить изображение",
            FileName = suggestedName,
            DefaultExt = extension,
            Filter = $"Изображение (*{extension})|*{extension}"
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void ShowError(string message)
    {
        MessageBox.Show(message, "Сетевой чат", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
