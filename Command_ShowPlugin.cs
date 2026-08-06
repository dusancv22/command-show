using System.Drawing;
using System.Reflection;
using Rhino;
using Rhino.PlugIns;
using Rhino.UI;

namespace Command_Show
{
    ///<summary>
    /// <para>Every RhinoCommon .rhp assembly must have one and only one PlugIn-derived
    /// class. DO NOT create instances of this class yourself. It is the
    /// responsibility of Rhino to create an instance of this class.</para>
    /// <para>To complete plug-in information, please also see all PlugInDescription
    /// attributes in AssemblyInfo.cs (you might need to click "Project" ->
    /// "Show All Files" to see it in the "Solution Explorer" window).</para>
    ///</summary>
    public class Command_ShowPlugin : Rhino.PlugIns.PlugIn
    {
        private Icon _panelIcon;

        public Command_ShowPlugin()
        {
            Instance = this;
        }

        ///<summary>Gets the only instance of the Command_ShowPlugin plug-in.</summary>
        public static Command_ShowPlugin Instance { get; private set; }

        public override Rhino.PlugIns.PlugInLoadTime LoadTime => Rhino.PlugIns.PlugInLoadTime.AtStartup;

        internal CommandOverlaySettings OverlaySettings { get; private set; }
        internal CommandOverlayController OverlayController { get; private set; }

        protected override LoadReturnCode OnLoad(ref string errorMessage)
        {
            OverlaySettings = CommandOverlaySettings.Load(Settings);
            OverlayController = new CommandOverlayController(OverlaySettings);
            OverlayController.Initialize();

            var iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "Command_Show.EmbeddedResources.plugin-utility.ico");
            if (iconStream != null)
            {
                using (iconStream)
                    _panelIcon = new Icon(iconStream);
            }

            Panels.RegisterPanel(this, typeof(CommandShowPanel), "Command Show", _panelIcon);
            return LoadReturnCode.Success;
        }

        protected override void OnShutdown()
        {
            OverlaySettings?.Save(Settings);
            SaveSettings();
            OverlayController?.Shutdown();
            OverlayController = null;
            _panelIcon?.Dispose();
            _panelIcon = null;
            base.OnShutdown();
        }
    }
}
