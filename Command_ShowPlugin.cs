using System.Drawing;
using Rhino;
using Rhino.PlugIns;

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

            Rhino.UI.Panels.RegisterPanel(this, typeof(CommandShowPanel), "Command Show", (Icon)null);
            return LoadReturnCode.Success;
        }

        protected override void OnShutdown()
        {
            OverlayController?.Shutdown();
            OverlayController = null;
            base.OnShutdown();
        }
    }
}
