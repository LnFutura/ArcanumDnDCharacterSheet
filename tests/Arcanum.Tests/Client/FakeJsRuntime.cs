using Microsoft.JSInterop;

namespace Arcanum.Tests.Client;

/// <summary>Заменяет браузерный localStorage: в тестах браузера нет.</summary>
public sealed class FakeJsRuntime : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = [];

    public bool Fails { get; set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (Fails) throw new JSException("localStorage is not available");

        var key = (string)args![0]!;
        object? result = null;
        switch (identifier)
        {
            case "localStorage.getItem":
                result = Storage.GetValueOrDefault(key);
                break;
            case "localStorage.setItem":
                Storage[key] = (string)args[1]!;
                break;
            case "localStorage.removeItem":
                Storage.Remove(key);
                break;
            default:
                throw new InvalidOperationException(identifier);
        }
        return new ValueTask<TValue>((TValue)result!);
    }
}
