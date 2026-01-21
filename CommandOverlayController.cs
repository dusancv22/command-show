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
        private readonly Timer _hideTimer;
        private string _commandName = string.Empty;
        private bool _isVisible;
        private bool _commandActive;

        internal CommandOverlayController(CommandOverlaySettings settings)
        {
            _settings = settings ?? new CommandOverlaySettings();
            _conduit = new CommandOverlayConduit(this);
            _hideTimer = new Timer { AutoReset = false };
            _hideTimer.Elapsed += OnHideTimerElapsed;
        }

        internal void Initialize()
        {
            _conduit.Enabled = true;
            Command.BeginCommand += OnBeginCommand;
            Command.EndCommand += OnEndCommand;
        }

        internal void Shutdown()
        {
            Command.BeginCommand -= OnBeginCommand;
            Command.EndCommand -= OnEndCommand;
            _hideTimer.Stop();
            _conduit.Enabled = false;
        }

        internal void ApplySettings()
        {
            RequestRedraw();
        }

        internal CommandOverlaySnapshot GetSnapshot()
        {
            lock (_sync)
            {
                return new CommandOverlaySnapshot(
                    _isVisible,
                    _commandName,
                    _settings);
            }
        }

        private void OnBeginCommand(object sender, CommandEventArgs e)
        {
            lock (_sync)
            {
                _commandActive = true;
                _commandName = e.CommandEnglishName ?? string.Empty;
                _isVisible = !string.IsNullOrWhiteSpace(_commandName);
            }

            _hideTimer.Stop();
            RequestRedraw();
        }

        private void OnEndCommand(object sender, CommandEventArgs e)
        {
            lock (_sync)
            {
                _commandActive = false;
            }

            _hideTimer.Stop();
            _hideTimer.Interval = Math.Max(250, _settings.HideDelayMs);
            _hideTimer.Start();
        }

        private void OnHideTimerElapsed(object sender, ElapsedEventArgs e)
        {
            RhinoApp.InvokeOnUiThread((Action)(() =>
            {
                lock (_sync)
                {
                    if (_commandActive)
                        return;

                    _isVisible = false;
                    _commandName = string.Empty;
                }

                RequestRedraw();
            }));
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
        public CommandOverlaySnapshot(bool isVisible, string commandName, CommandOverlaySettings settings)
        {
            IsVisible = isVisible;
            CommandName = commandName;
            Settings = settings;
        }

        public bool IsVisible { get; }
        public string CommandName { get; }
        public CommandOverlaySettings Settings { get; }
    }
}
