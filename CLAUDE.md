We are developing a total overhaul mod for Barotrauma, called Thermotrauma. It is set on Titan, the moon of Saturn, in its methane seas. The mod has a theme that is somewhat retrofuturistic combined with hard sci-fi.

Barotrauma now has a C# plugin system, find documentation, along with XML documentation, here: https://regalis11.github.io/BaroModDoc/
There is inherently a need for manual testing. Let me know whenever you want me to test something.

In ContentPackageBuilder/Content/Items/, if an xml file starts with an uppercase letter, it's part of the mod. If it starts with a lowercase letter, it's copied from the vanilla content folder as a reference, but shouldn't be used. You can also check ContentPackageBuilder/filelist.xml to see if its referenced or not.

Content/ is a symlink to the Barotrauma content directory. DO NOT MODIFY ANY FILES IN IT. Only use it as reference for XML.
- When referencing default XML, often, paths will assume its the vanilla package. For example, a path might be `texture="Engines.png"` instead of the fully qualified `Content/Items/Engine/Engines.png`. Always use the fully qualified version, which unfortunately may sometimes require some searching. 
Source/ is a symlink to the Barotrauma source code directory. DO NOT MODIFY ANY FILES IN IT. Only use it as reference for plugin development.

Building on Linux:
- The plugin template is partly broken on Linux. `dotnet build LinuxSolution.sln` fails with `MSB3441: Cannot get assembly name for "/assemblies/Windows/Barotrauma.dll"` on the Mac/Windows projects. This is expected and not caused by our code.
- Build `ClientProject/LinuxClient.csproj` and `ServerProject/LinuxServer.csproj` directly instead. Both must compile, since shared code builds into each.

Rules for writing specs:
- Keep them as simple as possible
- Do not use tables
- Avoid implementation notes and unnecessary context
- Specify what needs plugin code to function vs pure xml
- Minimize the amount of unique items
- All ingredients should have at least two uses

Documentation for the C# plugin system:
https://regalis11.github.io/BaroModDoc/Plugins/WhatArePlugins.html
https://regalis11.github.io/BaroModDoc/Plugins/GettingStarted.html
https://regalis11.github.io/BaroModDoc/Plugins/CreatingItemComponents.html
https://regalis11.github.io/BaroModDoc/Plugins/Networking.html
https://regalis11.github.io/BaroModDoc/Plugins/ExtraFields.html
https://regalis11.github.io/BaroModDoc/Plugins/PluginUnloading.html
https://regalis11.github.io/BaroModDoc/Plugins/PublicizedAssemblies.html
https://regalis11.github.io/BaroModDoc/Plugins/PluginDependencies.html
https://regalis11.github.io/BaroModDoc/Plugins/Services/Services.html
https://regalis11.github.io/BaroModDoc/Plugins/Services/Hooks.html