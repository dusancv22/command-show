using Rhino;
using Rhino.Commands;

namespace Command_Show
{
    public class Command_ShowCommand : Command
    {
        public Command_ShowCommand()
        {
            // Rhino only creates one instance of each command class defined in a
            // plug-in, so it is safe to store a refence in a static property.
            Instance = this;
        }

        ///<summary>The only instance of this command.</summary>
        public static Command_ShowCommand Instance { get; private set; }

        ///<returns>The command name as it appears on the Rhino command line.</returns>
        public override string EnglishName => "CommandShow";

        protected override Result RunCommand(RhinoDoc doc, RunMode mode)
        {
            Rhino.UI.Panels.OpenPanel(typeof(CommandShowPanel));
            return Result.Success;
        }
    }
}
