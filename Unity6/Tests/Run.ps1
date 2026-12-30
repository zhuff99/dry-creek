param([string]$Editor = "C:/Program Files/Unity/Hub/Editor/6000.4.4f1/Editor")
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$mono = "$Editor/Data/MonoBleedingEdge"
$compiler = "$Editor/Data/DotNetSdkRoslyn/csc.dll"
$runtime = "$Editor/Data/NetCoreRuntime/dotnet.exe"
$refs = @('mscorlib','System','System.Core','System.Xml','System.Xml.Linq','System.Runtime.Serialization','System.Numerics','System.Numerics.Vectors') | ForEach-Object { "/reference:$mono/lib/mono/4.8-api/$_.dll" }
$refs += "/reference:$mono/lib/mono/4.8-api/Facades/netstandard.dll"
$out = (New-Item -ItemType Directory -Force "$project/Logs").FullName
$models = 'Model','FarmModels','Frontier','RanchState','Inventory','Rooms','MainStreet','GodotRanch','RanchLand','Livestock','BarnModels','Pasture','Construction','Production','RanchBuildings','Horse','HorseModels','ItemModels','Sidearm','Outskirts','Country','Landmarks','Discoveries','Clearing','GrowthModels','Town','TownOrders','TownBuild','TownBuildings','TownStreet','TownRooms','Decor','RoomDecor','Townsfolk','Lettering','Railroad' | ForEach-Object { "$project/Assets/Scripts/$_.cs" }
$models += "$project/Assets/Scripts/Weather.cs"
$models += "$project/Assets/Scripts/Meals.cs"
$models += "$project/Assets/Scripts/Cooking.cs"
$models += "$project/Assets/Scripts/KitchenModels.cs"
$models += "$project/Assets/Scripts/Clay.cs"
$models += "$project/Assets/Scripts/Beasts.cs"
$models += "$project/Assets/Scripts/Stones.cs"
$models += "$project/Assets/Scripts/Foliage.cs"
$models += "$project/Assets/Scripts/Figures.cs"
$models += "$project/Assets/Scripts/Conversations.cs"
$models += "$project/Assets/Scripts/Outfit.cs"
$models += "$project/Assets/Scripts/Garments.cs"
$models += "$project/Assets/Scripts/Critters.cs"
& $runtime $compiler /nologo /nostdlib /langversion:9 $refs "/out:$out/StateChecks.exe" $models "$PSScriptRoot/StateChecks.cs"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& "$mono/bin/mono.exe" "$out/StateChecks.exe"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
# Unity's modules are built against .NET Standard 2.1.
$refs = @("/reference:$Editor/Data/NetStandard/ref/2.1.0/netstandard.dll")
$refs += Get-ChildItem "$Editor/Data/NetStandard/compat/2.1.0/shims/netfx" -Filter "*.dll" | ForEach-Object { "/reference:$($_.FullName)" }
$refs += Get-ChildItem "$Editor/Data/Managed/UnityEngine" -Filter "UnityEngine.*Module.dll" | ForEach-Object { "/reference:$($_.FullName)" }
$refs += "/reference:$Editor/Data/Managed/UnityEngine/UnityEditor.CoreModule.dll"
$sources = Get-ChildItem "$project/Assets" -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
& $runtime $compiler /nologo /nostdlib /langversion:9 /define:UNITY_EDITOR /target:library $refs "/out:$out/CompileCheck.dll" $sources
exit $LASTEXITCODE
