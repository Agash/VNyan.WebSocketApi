using System.Globalization;
using UnityEngine;
using VNyanInterface;

namespace VNyan.WebSocketApi;

/// <summary>
/// The plugin's window in VNyan. It never shows the pairing token, since VNyan's windows can be on a stream; a button
/// copies it.
/// </summary>
internal sealed class SettingsWindow(ApiServer server) : IButtonClickedHandler
{
    private const int Width = 360;
    private const int Row = 40;

    private IVNyanUIWindow? _window;
    private IVNyanUILabel? _state;

    /// <summary>Adds the button to VNyan's Plugins window.</summary>
    public void Register() =>
        VNyanInterface.VNyanInterface.VNyanUI.registerPluginButton(
            "WebSocket API",
            clickCallback: this
        );

    /// <inheritdoc/>
    public void pluginButtonClicked()
    {
        IVNyanUIWindow window = _window ??= Build();
        ShowState();
        window.setVisible(visible: true);
        window.bringToFront();
    }

    public void ShowState() => _state?.setText(server.State);

    private IVNyanUIWindow Build()
    {
        IUIInterface ui = VNyanInterface.VNyanInterface.VNyanUI;
        IVNyanUIWindow window = ui.createDraggableWindow(
            Width,
            (Row * 6) + 20,
            closeButton: true,
            destroyOnClose: false
        );
        IVNyanUIContentPanel panel = window.getContentPanel();

        // The y axis of Unity's UI points up, so the rows go down with negative values.
        _ = ui.createLabel(panel, "WebSocket API", 20, -20, Width - 40, 30);
        _state = ui.createLabel(panel, server.State, 20, -20 - Row, Width - 40, 30);
        _ = ui.createLabel(panel, "Port", 20, -20 - (Row * 2), 80, 30);
        IVNyanUIInputField port = ui.createInputField(
            panel,
            100,
            -20 - (Row * 2),
            Width - 120,
            30,
            server.Port.ToString(CultureInfo.InvariantCulture),
            string.Empty
        );
        port.setInputFieldType(InputFieldType.Integer);
        port.onInputFieldEndEdit += () => ChangePort(port);
        IVNyanUIToggle others = ui.createToggle(
            panel,
            "Allow other computers (not encrypted)",
            20,
            -20 - (Row * 3),
            Width - 40,
            30,
            server.AllowsOtherComputers
        );
        others.onToggleValueChanged += () =>
        {
            server.AllowOtherComputers(others.getIsOn());
            ShowState();
        };
        ui.createButton(
            panel,
            "Copy pairing token",
            20,
            -20 - (Row * 4),
            Width - 40,
            30
        ).onButtonClicked += () => GUIUtility.systemCopyBuffer = server.Token;
        ui.createButton(
            panel,
            "New pairing token",
            20,
            -20 - (Row * 5),
            Width - 40,
            30
        ).onButtonClicked += () =>
        {
            server.RenewToken();
            ShowState();
        };
        return window;
    }

    private void ChangePort(IVNyanUIInputField field)
    {
        if (
            int.TryParse(
                field.getText(),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int port
            ) && PluginSettings.IsPort(port)
        )
        {
            if (port != server.Port)
            {
                server.ChangePort(port);
            }
        }
        else
        {
            field.setText(server.Port.ToString(CultureInfo.InvariantCulture));
        }

        ShowState();
    }
}
