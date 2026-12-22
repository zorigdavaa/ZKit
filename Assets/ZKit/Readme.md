ZKit (io.blackcandy.zkit)

LevelPlay ads, GameAnalytics (+ A/B tests, ad revenue), Unity IAP and Facebook SDK, started with one `ZKit.Initialize` call.

Install
1. Package Manager → + → Add package from git URL:
   https://github.com/zorigdavaa/ZKit.git?path=/Assets/ZKit
   (git must be installed; append #<tag or commit> to pin a version)
2. Switch the build target to Android or iOS.
3. BlackCandy → ZKit → Install Packages (External Dependency Manager, GameAnalytics,
   Facebook SDK .unitypackage, LevelPlay). Wait for "Successfully installed all packages";
   the ZKIT scripting define is then added.
4. Ads Mediation → Network Manager: install ad network adapters.
5. BlackCandy → ZKit → Settings: fill in keys and IDs.
6. BlackCandy → ZKit → Setup Credentials.
7. Project Settings → Services: link the Unity Cloud project (needed for IAP).
8. Call ZKit.Initialize(onReady) in the first scene.

Full guide (Mongolian): README.md at the root of the ZKit repository.
