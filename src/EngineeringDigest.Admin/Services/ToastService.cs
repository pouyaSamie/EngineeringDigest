namespace EngineeringDigest.Admin.Services;

public enum ToastType { Success, Error, Info, Warning }

public sealed record ToastMessage(Guid Id, ToastType Type, string Message, DateTimeOffset CreatedAt)
{
    public static ToastMessage Create(ToastType type, string message) =>
        new(Guid.NewGuid(), type, message, DateTimeOffset.UtcNow);
}

public sealed class ToastService
{
    private readonly List<ToastMessage> _messages = [];

    public IReadOnlyList<ToastMessage> Messages => _messages;

    public event Func<Task>? OnChange;

    public void Success(string message) => Add(message, ToastType.Success);
    public void Error(string message)   => Add(message, ToastType.Error);
    public void Info(string message)    => Add(message, ToastType.Info);
    public void Warning(string message) => Add(message, ToastType.Warning);

    public void Remove(Guid id)
    {
        if (_messages.RemoveAll(x => x.Id == id) > 0)
            _ = NotifyAsync();
    }

    private void Add(string message, ToastType type)
    {
        var toast = ToastMessage.Create(type, message);
        _messages.Add(toast);
        _ = NotifyAsync();
        _ = AutoDismissAsync(toast.Id);
    }

    private async Task NotifyAsync()
    {
        var handler = OnChange;
        if (handler is not null)
            await handler.Invoke();
    }

    private async Task AutoDismissAsync(Guid id)
    {
        await Task.Delay(4500);
        Remove(id);
    }
}
