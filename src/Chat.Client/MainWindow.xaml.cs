using System.Collections.Specialized;
using System.Windows;
using Chat.Client.Infrastructure;
using Chat.Client.Network;
using Chat.Client.ViewModels;

namespace Chat.Client;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel(() => new TcpChatTransport(), new WpfDialogService());
        DataContext = _viewModel;

        _viewModel.Messages.CollectionChanged += OnMessagesChanged;
        Closing += (_, _) => _viewModel.Disconnect();
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && MessagesList.Items.Count > 0)
        {
            MessagesList.ScrollIntoView(MessagesList.Items[MessagesList.Items.Count - 1]);
        }
    }
}
