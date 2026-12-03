using System;
using System.Timers;
using Rhino;
using Rhino.Commands;

namespace Command_Show
{
    internal sealed class CommandOverlayController
    {
        private readonly object _sync = new object();
        private readonly CommandOverlaySettings _settings;
        private readonly CommandOverlayConduit _conduit;
        private readonly CommandInputMouseCallback _mouseCallback;
        private readonly Timer _hideTimer;
        private readonly Timer _heldKeyTimer;
        private string _commandName = string.Empty;
        private string _commandInput = string.Empty;
        private string _heldKeys = string.Empty;
        private bool _isVisible;
        private bool _commandActive;

        internal CommandOverlayController(CommandOverlaySettings settings)
        {
            _settings = settings ?? new CommandOverlaySettings();
            _conduit = new CommandOverlayConduit(this);
            _mouseCallback = new CommandInputMouseCallback(this);
            _hideTimer = new Timer { AutoReset = false };
            _hideTimer.Elapsed += OnHideTimerElapsed;
            _heldKeyTimer = new Timer(40) { AutoReset = true };
            _heldKeyTimer.Elapsed += OnHeldKeyTimerElapsed;
        }

        internal void Initialize()
        {
            _conduit.Enabled = true;
            Command.BeginCommand += OnBeginCommand;
            Command.EndCommand += OnEndCommand;
            RhinoApp.KeyboardEvent += OnKeyboardEvent;
            RhinoApp.Idle += OnFirstIdle;
            _mouseCallback.Enabled = true;
        }

        internal void Shutdown()
        {
            Command.BeginCommand -= OnBeginCommand;
            Command.EndCommand -= OnEndCommand;
            RhinoApp.Idle -= OnFirstIdle;
            RhinoApp.KeyboardEvent -= OnKeyboardEvent;
            _mouseCallback.Enabled = false;
            _hideTimer.Stop();
            _heldKeyTimer.Stop();
            _conduit.Enabled = false;
            _hideTimer.Dispose();
            _heldKeyTimer.Dispose();
        }

        // The plug-in loads while Rhino starts, and a KeyboardEvent subscription made that early
        // receives no key events, so typed input never showed after a restart. Subscribing again
        // once Rhino is idle makes it take effect. Removing first keeps exactly one subscription,
        // so keys are never counted twice. This runs once, then unhooks itself.
        private void OnFirstIdle(object sender, EventArgs e)
        {
            RhinoApp.Idle -= OnFirstIdle;
            RhinoApp.KeyboardEvent -= OnKeyboardEvent;
            RhinoApp.KeyboardEvent += OnKeyboardEvent;
        }

        internal void ApplySettings()
        {
            if (!_settings.Enabled)
            {
                _hideTimer.Stop();
                _heldKeyTimer.Stop();
                lock (_sync)
                {
                    _commandActive = false;
                    _isVisible = false;
                    _commandName = string.Empty;
                    _commandInput = string.Empty;
                    _heldKeys = string.Empty;
                }
            }

            RequestRedraw();
        }

        internal void ShowTestOverlay(string commandName, string commandInput = "30")
        {
            if (!_settings.Enabled || string.IsNullOrWhiteSpace(commandName))
                return;

            lock (_sync)
            {
                _commandActive = false;
                _commandName = commandName;
                _commandInput = _settings.ShowTypedInput ? commandInput : string.Empty;
                _heldKeys = _settings.ShowHeldKeys ? "Shift" : string.Empty;
                _isVisible = true;
            }

            _hideTimer.Stop();
            _hideTimer.Interval = Math.Max(1000, _settings.HideDelayMs);
            _hideTimer.Start();
            RequestRedraw();
        }

        internal CommandOverlaySnapshot GetSnapshot()
        {
            lock (_sync)
            {
                return new CommandOverlaySnapshot(
                    _isVisible,
                    _commandName,
                    _commandInput,
                    _heldKeys,
                    _settings.Clone());
            }
        }

        private void OnBeginCommand(object sender, CommandEventArgs e)
        {
            if (!_settings.Enabled)
                return;

            if (string.Equals(e.CommandEnglishName, "CommandShow", StringComparison.OrdinalIgnoreCase))
                return;

            lock (_sync)
            {
                _commandActive = true;
                _commandName = e.CommandEnglishName ?? string.Empty;
                _commandInput = string.Empty;
                _heldKeys = string.Empty;
                _isVisible = !string.IsNullOrWhiteSpace(_commandName);
            }

            _hideTimer.Stop();
            _heldKeyTimer.Start();
            RequestRedraw();
        }

        private void OnEndCommand(object sender, CommandEventArgs e)
        {
            lock (_sync)
            {
                _commandActive = false;
                _commandInput = string.Empty;
                _heldKeys = string.Empty;
            }

            _hideTimer.Stop();
            _heldKeyTimer.Stop();
            if (!_settings.Enabled)
                return;

            if (_settings.HideDelayMs <= 0)
            {
                HideOverlay();
                return;
            }

            _hideTimer.Interval = _settings.HideDelayMs;
            _hideTimer.Start();
        }

        private void OnHideTimerElapsed(object sender, ElapsedEventArgs e)
        {
            RhinoApp.InvokeOnUiThread((Action)HideOverlay);
        }

        private void HideOverlay()
        {
            lock (_sync)
            {
                if (_commandActive)
                    return;

                _isVisible = false;
                _commandName = string.Empty;
                _commandInput = string.Empty;
                _heldKeys = string.Empty;
            }

            RequestRedraw();
        }

        private void OnKeyboardEvent(int key)
        {
            if (!_settings.Enabled || !_settings.ShowTypedInput || !KeyboardInputTranslator.IsKeyDown(key))
                return;

            var changed = false;
            lock (_sync)
            {
                if (!_commandActive)
                    return;

                switch (key)
                {
                    case KeyboardInputTranslator.BackspaceKey:
                        if (_commandInput.Length > 0)
                        {
                            _commandInput = _commandInput.Substring(0, _commandInput.Length - 1);
                            changed = true;
                        }
                        break;
                    case KeyboardInputTranslator.EnterKey:
                    case KeyboardInputTranslator.EscapeKey:
                    case KeyboardInputTranslator.SpaceKey:
                        changed = _commandInput.Length > 0;
                        _commandInput = string.Empty;
                        break;
                    default:
                        if (KeyboardInputTranslator.TryGetText(key, out var text))
                        {
                            _commandInput += text;
                            changed = true;
                        }
                        break;
                }
            }

            if (changed)
                RequestRedraw();
        }

        private void OnHeldKeyTimerElapsed(object sender, ElapsedEventArgs e)
        {
            var heldKeys = _settings.Enabled && _settings.ShowHeldKeys
                ? KeyboardInputTranslator.GetHeldCommandKeys()
                : string.Empty;
            var changed = false;
            lock (_sync)
            {
                if (!_commandActive)
                    return;

                if (!string.Equals(_heldKeys, heldKeys, StringComparison.Ordinal))
                {
                    _heldKeys = heldKeys;
                    changed = true;
                }
            }

            if (changed)
                RequestRedraw();
        }

        internal void ClearCommandInput()
        {
            var changed = false;
            lock (_sync)
            {
                if (_commandActive && _commandInput.Length > 0)
                {
                    _commandInput = string.Empty;
                    changed = true;
                }
            }

            if (changed)
                RequestRedraw();
        }

        private void RequestRedraw()
        {
            RhinoApp.InvokeOnUiThread((Action)(() =>
            {
                RhinoDoc.ActiveDoc?.Views.Redraw();
            }));
        }
    }

    internal readonly struct CommandOverlaySnapshot
    {
        public CommandOverlaySnapshot(
            bool isVisible,
            string commandName,
            string commandInput,
            string heldKeys,
            CommandOverlaySettings settings)
        {
            IsVisible = isVisible;
            CommandName = commandName;
            CommandInput = commandInput;
            HeldKeys = heldKeys;
            Settings = settings;
        }

        public bool IsVisible { get; }
        public string CommandName { get; }
        public string CommandInput { get; }
        public string HeldKeys { get; }
        public CommandOverlaySettings Settings { get; }
    }
}
