namespace Gesher.App.Ui;

/// <summary>A switch row that returns to its previous value when the change fails.</summary>
internal sealed class SettingSwitch
{
    private readonly Func<bool, Task> _apply;
    private readonly Action _onError;
    private bool _saved;
    private bool _updating;

    public SettingSwitch(string title, string? subtitle, Func<bool, Task> apply, Action onError)
    {
        _apply = apply;
        _onError = onError;
        Row.SetTitle(title);
        if (subtitle is not null)
        {
            Row.SetSubtitle(subtitle);
        }

        Row.Sensitive = false;
        Row.OnNotify += (sender, args) =>
        {
            if (!_updating && args.Pspec?.GetName() == "active")
            {
                _ = ApplyAsync(Row.Active);
            }
        };
    }

    public Adw.SwitchRow Row { get; } = Adw.SwitchRow.New();

    public void Load(bool value)
    {
        _saved = value;
        Show(value);
        Row.Sensitive = true;
    }

    private void Show(bool value)
    {
        _updating = true;
        Row.Active = value;
        _updating = false;
    }

    private async Task ApplyAsync(bool value)
    {
        Row.Sensitive = false;
        try
        {
            await _apply(value);
            _saved = value;
        }
        catch (Exception)
        {
            Show(_saved);
            _onError();
        }
        finally
        {
            Row.Sensitive = true;
        }
    }
}
