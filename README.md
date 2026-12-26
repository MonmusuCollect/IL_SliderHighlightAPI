# SliderHighlightAPI
A Koikatsu plugin that lets other Maker and Studio plugins highlight a character's body, face or accessories. It runs alongside SliderHighlight and does not change it.

### For players
Requires BepInEx 5, KKAPI 1.34 or newer and the BepisPlugins screenshot manager. Put SliderHighlightAPI.dll in BepInEx\plugins. On its own it shows nothing: other plugins decide what to highlight.

Settings: turn highlights on or off, and pick the default color.

### For plugin authors
Reference SliderHighlightAPI.dll with Copy Local off, list it as a requirement, and do not bundle your own copy.

``` csharp using SliderHighlightAPI;

[BepInPlugin("MyPosePlugin", "My Pose Plugin", "1.0.0")] [BepInDependency(SliderHighlightApiPlugin.GUID, "1.0")] public class MyPosePlugin : BaseUnityPlugin { private HighlightHandle _highlight; private ChaControl _owner;

private void Select(ChaControl cha, Transform bone)
{
    if (_highlight == null || !_highlight.IsValid || _owner != cha)
    {
        if (_highlight != null) _highlight.Dispose();
        _highlight = HighlightApi.Create(cha);
        _owner = cha;
    }
    if (_highlight != null) _highlight.SetBones(new[] { bone }, true);
}

private void Deselect()
{
    if (_highlight != null) _highlight.Clear();
}

private void OnDestroy()
{
    if (_highlight != null) _highlight.Dispose();
}
}
```

### API

`HighlightApi.Create(cha, color)`  
New handle for one character. Color is optional. Returns null if there is no character.

`SetBones(bones, includeChildren)`  
Highlights skin weighted to these transforms. Bones outside the character are ignored.

`SetBones("name", ...)`  
Same, by exact bone name, without children.

`SetAccessory(slot)`  
Highlights an accessory. 0 is the first slot, negative shows nothing.

`Clear()`  
Hides this handle's highlight.

`Dispose()`  
Frees the handle. Call it when you are done.

`IsValid`  
False after disposal or when the character is destroyed.

`Color Intensity`  
Your color, or null to follow the user's default 0 to 1.

### Things to know

- Each Set call replaces the previous selection. Use two handles to show bones and an accessory together.
- KK body skin is mostly weighted to cf_s_ bones. For a cf_j_ bone, include its children.
- Highlights show through everything, and overlapping colors add together.
- Clothes and hair are not covered by bone highlights.
- The plugin does not detect clicks or work out what a slider affects. Your plugin decides.
- Call the API from the Unity main thread.
- Screenshots and thumbnails hide highlights automatically.

### Optional dependency

Use `BepInDependency.DependencyFlags.SoftDependency`, keep every API type (including fields) in a separate class, and only touch that class when `Chainloader.PluginInfos.ContainsKey("SliderHighlightAPI")`.

Building
Open `SliderHighlightAPI.sln` in Visual Studio or JetBrains Rider, or run `dotnet build -c Release`. The projects reference DLLs from your game install.

xml <Project> <PropertyGroup> <KoikatsuDir>D:\Games\Koikatsu</KoikatsuDir> </PropertyGroup> </Project>

Directory.Build.props lists the other paths you can override (ManagedDir, KKAPIPath, ScreencapPath).

## Screenshots
![highlight preview](https://user-images.githubusercontent.com/39247311/99866555-685c8900-2bb2-11eb-8b65-d10b9e0451b8.png)

Based on bone highlighting proof of concept by essu.
