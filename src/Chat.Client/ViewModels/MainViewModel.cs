using System.Collections.ObjectModel;
using System.IO;
using System.Net.Sockets;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media;
using Chat.Client.Infrastructure;
using Chat.Client.Network;
using Chat.Protocol;

namespace Chat.Client.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);

    private readonly Func<IChatTransport> _transportFactory;
    private readonly IDialogService _dialogs;
    private readonly Dictionary<string, Func<Packet, Task>> _handlers;

    private IChatTransport? _transport;
    private CancellationTokenSource? _cts;
    private string _myName = string.Empty;

    private string _host = "127.0.0.1";
    private string _port = "5000";
    private string _userName = string.Empty;
    private string _inputText = string.Empty;
    private string _statusText = "Не подключено";
    private bool _isConnected;
    private bool _isConnecting;
    private MessageViewModel? _editingMessage;

    public MainViewModel(Func<IChatTransport> transportFactory, IDialogService dialogs)
    {
        _transportFactory = transportFactory;
        _dialogs = dialogs;

        _handlers = new Dictionary<string, Func<Packet, Task>>
        {
            [PacketTypes.Message] = OnMessageAsync,
            [PacketTypes.MessageEdited] = OnMessageEdited,
            [PacketTypes.MessageDeleted] = OnMessageDeleted,
            [PacketTypes.Users] = OnUsers,
            [PacketTypes.Notice] = OnNotice
        };

        ToggleConnectionCommand = new RelayCommand(_ => ToggleConnectionAsync());
        SendCommand = new RelayCommand(_ => SendAsync(), _ => IsConnected);
        SendImageCommand = new RelayCommand(_ => SendImageAsync(), _ => IsConnected);
        EditCommand = new RelayCommand(StartEdit, p => IsConnected && p is MessageViewModel);
        DeleteCommand = new RelayCommand(DeleteAsync, p => IsConnected && p is MessageViewModel);
        SaveImageCommand = new RelayCommand(SaveImageAsync, p => p is MessageViewModel { ImageBytes: not null });
        CancelEditCommand = new RelayCommand(_ => CancelEdit());
    }

    public ObservableCollection<MessageViewModel> Messages { get; } = new();

    public ObservableCollection<string> Users { get; } = new();

    public ICommand ToggleConnectionCommand { get; }

    public ICommand SendCommand { get; }

    public ICommand SendImageCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand SaveImageCommand { get; }

    public ICommand CancelEditCommand { get; }

    public string Host
    {
        get => _host;
        set => Set(ref _host, value);
    }

    public string Port
    {
        get => _port;
        set => Set(ref _port, value);
    }

    public string UserName
    {
        get => _userName;
        set => Set(ref _userName, value);
    }

    public string InputText
    {
        get => _inputText;
        set => Set(ref _inputText, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => Set(ref _statusText, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (Set(ref _isConnected, value))
            {
                RaiseStateChanged();
            }
        }
    }

    public bool IsConnecting
    {
        get => _isConnecting;
        private set
        {
            if (Set(ref _isConnecting, value))
            {
                RaiseStateChanged();
            }
        }
    }

    public MessageViewModel? EditingMessage
    {
        get => _editingMessage;
        private set
        {
            if (Set(ref _editingMessage, value))
            {
                Raise(nameof(IsEditing));
                Raise(nameof(SendButtonText));
            }
        }
    }

    public bool IsEditing => EditingMessage is not null;

    public bool IsInputEnabled => !IsConnected && !IsConnecting;

    public string ConnectButtonText => IsConnected || IsConnecting ? "Отключиться" : "Подключиться";

    public string SendButtonText => IsEditing ? "Сохранить" : "Отправить";

    public void Disconnect()
    {
        if (_transport is null)
        {
            return;
        }

        var wasConnected = IsConnected;
        ReleaseConnection();
        StatusText = "Не подключено";
        if (wasConnected)
        {
            AddSystem("Вы отключились от чата", DateTimeOffset.Now);
        }
    }

    private Task ToggleConnectionAsync()
    {
        if (IsConnected || IsConnecting)
        {
            Disconnect();
            return Task.CompletedTask;
        }

        return ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        var host = Host.Trim();
        var name = UserName.Trim();

        if (host.Length == 0)
        {
            StatusText = "Введите IP-адрес сервера";
            return;
        }

        if (!int.TryParse(Port, out var port) || port is < 1 or > 65535)
        {
            StatusText = "Введите корректный порт (1-65535)";
            return;
        }

        if (name.Length == 0)
        {
            StatusText = "Введите имя пользователя";
            return;
        }

        var transport = _transportFactory();
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        _transport = transport;
        _cts = cts;
        IsConnecting = true;
        StatusText = "Подключение...";

        try
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                timeout.CancelAfter(ConnectTimeout);
                await transport.ConnectAsync(host, port, timeout.Token);
            }

            await transport.SendAsync(PacketTypes.Join, new JoinRequest(name), token);
            var reply = await transport.ReceiveAsync(token);

            if (reply is null)
            {
                Fail("Не удалось подключиться: сервер закрыл соединение");
                return;
            }

            if (reply.Type != PacketTypes.JoinResult)
            {
                Fail("Не удалось подключиться: неожиданный ответ сервера");
                return;
            }

            var result = reply.Read<JoinResult>();
            if (!result.Success)
            {
                Fail(result.Error ?? "Сервер отклонил подключение");
                return;
            }
        }
        catch (OperationCanceledException)
        {
            if (ReferenceEquals(_transport, transport))
            {
                Fail("Не удалось подключиться: превышено время ожидания");
            }

            return;
        }
        catch (Exception ex) when (ex is SocketException or IOException or JsonException or InvalidDataException or ObjectDisposedException)
        {
            if (ReferenceEquals(_transport, transport))
            {
                Fail($"Не удалось подключиться: {ex.Message}");
            }

            return;
        }

        _myName = name;
        Messages.Clear();
        Users.Clear();
        IsConnecting = false;
        IsConnected = true;
        StatusText = $"Подключено к {host}:{port} как {name}";
        CommandManager.InvalidateRequerySuggested();

        await ReceiveLoopAsync(transport, token);
    }

    private async Task ReceiveLoopAsync(IChatTransport transport, CancellationToken ct)
    {
        string lostMessage;

        try
        {
            while (true)
            {
                var packet = await transport.ReceiveAsync(ct);
                if (packet is null)
                {
                    lostMessage = "Соединение с сервером закрыто";
                    break;
                }

                await HandlePacketAsync(packet);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is SocketException or IOException or ObjectDisposedException or JsonException or InvalidDataException)
        {
            lostMessage = "Соединение с сервером потеряно";
        }

        if (!ReferenceEquals(_transport, transport))
        {
            return;
        }

        ReleaseConnection();
        StatusText = lostMessage;
        AddSystem(lostMessage, DateTimeOffset.Now);
    }

    private Task HandlePacketAsync(Packet packet)
    {
        return _handlers.TryGetValue(packet.Type, out var handler) ? handler(packet) : Task.CompletedTask;
    }

    private async Task OnMessageAsync(Packet packet)
    {
        var message = packet.Read<ChatMessage>();
        byte[]? bytes = null;
        ImageSource? image = null;

        if (message.Kind == MessageKind.Image && message.ImageBase64 is { } base64)
        {
            var decoded = await Task.Run(() => ImageDecoder.Decode(base64));
            bytes = decoded.Bytes;
            image = decoded.Image;
        }

        var canModify = message.Sender == _myName && !message.IsHistory;
        Messages.Add(MessageViewModel.FromChat(message, canModify, bytes, image));
    }

    private Task OnMessageEdited(Packet packet)
    {
        var message = packet.Read<ChatMessage>();
        FindMessage(message.Id)?.ApplyEdit(message);
        return Task.CompletedTask;
    }

    private Task OnMessageDeleted(Packet packet)
    {
        var deleted = packet.Read<DeletedMessage>();
        var item = FindMessage(deleted.Id);
        if (item is not null)
        {
            if (ReferenceEquals(item, EditingMessage))
            {
                CancelEdit();
            }

            Messages.Remove(item);
        }

        return Task.CompletedTask;
    }

    private Task OnUsers(Packet packet)
    {
        var update = packet.Read<UserListUpdate>();
        Users.Clear();
        foreach (var user in update.Users)
        {
            Users.Add(user);
        }

        return Task.CompletedTask;
    }

    private Task OnNotice(Packet packet)
    {
        var notice = packet.Read<SystemNotice>();
        AddSystem(notice.Text, notice.Time);
        return Task.CompletedTask;
    }

    private async Task SendAsync()
    {
        var text = InputText.Trim();
        var transport = _transport;
        var token = _cts?.Token ?? CancellationToken.None;
        if (text.Length == 0 || transport is null)
        {
            return;
        }

        try
        {
            if (EditingMessage is { } editing)
            {
                await transport.SendAsync(PacketTypes.EditMessage, new EditMessageRequest(editing.Id, text), token);
                EditingMessage = null;
            }
            else
            {
                await transport.SendAsync(PacketTypes.SendText, new SendTextRequest(text), token);
            }

            InputText = string.Empty;
        }
        catch (Exception ex) when (IsNetworkError(ex))
        {
            StatusText = "Не удалось отправить сообщение";
        }
    }

    private async Task SendImageAsync()
    {
        var transport = _transport;
        var token = _cts?.Token ?? CancellationToken.None;
        if (transport is null)
        {
            return;
        }

        var path = _dialogs.PickImage();
        if (path is null)
        {
            return;
        }

        if (!ImageRules.IsAllowedFileName(path))
        {
            _dialogs.ShowError("Поддерживаются только изображения PNG, JPG и JPEG");
            return;
        }

        try
        {
            if (new FileInfo(path).Length > ImageRules.MaxBytes)
            {
                _dialogs.ShowError("Размер изображения не должен превышать 5 МБ");
                return;
            }

            var data = await File.ReadAllBytesAsync(path, token);
            var base64 = await Task.Run(() => Convert.ToBase64String(data), token);
            await transport.SendAsync(PacketTypes.SendImage, new SendImageRequest(Path.GetFileName(path), base64), token);
        }
        catch (Exception ex) when (IsNetworkError(ex) || ex is UnauthorizedAccessException)
        {
            _dialogs.ShowError("Не удалось отправить изображение");
        }
    }

    private async Task DeleteAsync(object? parameter)
    {
        var transport = _transport;
        var token = _cts?.Token ?? CancellationToken.None;
        if (parameter is not MessageViewModel message || transport is null)
        {
            return;
        }

        try
        {
            await transport.SendAsync(PacketTypes.DeleteMessage, new DeleteMessageRequest(message.Id), token);
        }
        catch (Exception ex) when (IsNetworkError(ex))
        {
            StatusText = "Не удалось удалить сообщение";
        }
    }

    private async Task SaveImageAsync(object? parameter)
    {
        if (parameter is not MessageViewModel { ImageBytes: { } bytes } message)
        {
            return;
        }

        var path = _dialogs.PickSavePath(message.ImageName ?? "image.png");
        if (path is null)
        {
            return;
        }

        try
        {
            await File.WriteAllBytesAsync(path, bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError("Не удалось сохранить изображение");
        }
    }

    private void StartEdit(object? parameter)
    {
        if (parameter is not MessageViewModel message)
        {
            return;
        }

        EditingMessage = message;
        InputText = message.Text ?? string.Empty;
    }

    private void CancelEdit()
    {
        EditingMessage = null;
        InputText = string.Empty;
    }

    private MessageViewModel? FindMessage(Guid id)
    {
        return Messages.FirstOrDefault(m => !m.IsSystem && m.Id == id);
    }

    private void AddSystem(string text, DateTimeOffset time)
    {
        Messages.Add(MessageViewModel.CreateSystem(text, time));
    }

    private void Fail(string message)
    {
        ReleaseConnection();
        StatusText = message;
    }

    private void ReleaseConnection()
    {
        _cts?.Cancel();
        _transport?.Dispose();
        _cts = null;
        _transport = null;
        IsConnected = false;
        IsConnecting = false;
        EditingMessage = null;
        Users.Clear();
        CommandManager.InvalidateRequerySuggested();
    }

    private void RaiseStateChanged()
    {
        Raise(nameof(IsInputEnabled));
        Raise(nameof(ConnectButtonText));
    }

    private static bool IsNetworkError(Exception ex)
    {
        return ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException or InvalidOperationException;
    }
}
