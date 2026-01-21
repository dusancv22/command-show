<INSTRUCTIONS>
This repo is a RhinoCommon plug-in. Keep changes minimal and focused.

- Build targets are `net7.0` and `net48` and output is a `.rhp` file.
- The plug-in entry point is `Command_ShowPlugin` and the command is `Command_ShowCommand`.
- Do not change the plug-in GUID in `Properties/AssemblyInfo.cs` unless explicitly asked.
- Prefer small, readable changes and avoid unnecessary refactors.
- When asked to build, use `dotnet build` from the repo root and report the output path for the `.rhp`.
</INSTRUCTIONS>
