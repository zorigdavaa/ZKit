# Facebook SDK for Unity (BlackCandy UPM)

Meta's Facebook SDK for Unity **18.0.0**, repackaged so it installs through the Package Manager
instead of as a `.unitypackage` in `Assets/FacebookSDK`. ZKit's **Install Packages** menu adds it.

Install by hand: Package Manager → **+** → *Add package from git URL*:

```
https://github.com/zorigdavaa/ZKit.git?path=/Packages/io.blackcandy.facebook-sdk
```

Install **External Dependency Manager** first: the SDK's editor code needs it.

## What differs from Meta's `.unitypackage`

- **Windows plugins removed** (`Plugins/Windows`, ~14 MB). Facebook only loads them by reflection on
  Windows standalone builds; Android, iOS and WebGL are unaffected.
- **No `FacebookSettings.asset` in the package** (a package is read-only). The SDK creates it in the game
  project at `Assets/FacebookSDK/SDK/Resources/FacebookSettings.asset` the first time you open
  **Facebook → Edit Settings**, or when ZKit's **Setup Credentials** runs. Commit that file with the game.
- **`link.xml` is passed to the linker by `Editor/FacebookLinkXml.cs`**, because Unity ignores `link.xml`
  files inside packages.
- Every other file and its `.meta` (GUIDs and platform settings) is unchanged.

## Moving a game from the `.unitypackage`

1. Delete `Assets/FacebookSDK`, **except** `Assets/FacebookSDK/SDK/Resources/FacebookSettings.asset`.
   Both copies at once cause duplicate assembly and GUID errors.
2. Add this package. The kept settings asset keeps working (same script GUID).

## Updating to a newer Facebook SDK

1. Import Meta's new `.unitypackage` into an empty project.
2. Copy `Assets/FacebookSDK` here with the `.meta` files, leaving out `Plugins/Windows` and `SDK/Resources`.
3. Set `version` in `package.json` to the SDK version, and add a line to `CHANGELOG.md`.
