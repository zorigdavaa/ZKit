# ZKit — Хөгжүүлэгчийн заавар

ZKit бол BlackCandy-ийн Unity мобайл тоглоомуудад зориулсан **дотоод publishing SDK** юм (CandyKit 2.1.1-ээс салгаж хийсэн, хөнгөн хувилбар). Тоглоомд хэрэгтэй үйлчилгээг нэг `ZKit.Initialize` дуудлагаар асаана:

| Хэсэг | Үйлчилгээ |
|---|---|
| Зар (banner, interstitial, rewarded) | Unity LevelPlay (Ads Mediation) |
| Аналитик, A/B тест, remote config, зарын орлого (ILRD) | GameAnalytics |
| Худалдан авалт (No Ads болон бусад бүтээгдэхүүн) | Unity IAP 5 (Unity Gaming Services) |
| Meta (Facebook) app event, install attribution | Facebook SDK 18 (`Assets/FacebookSDK`) |

CandyKit-ээс ялгаа: Tenjin, AppLovin MAX, Firebase, In-App Review, FPS event **байхгүй**. Дэлгэрэнгүйг `Assets/ZKit/CHANGELOG.md`-ээс үз.

- Package нэр: `io.blackcandy.zkit` (одоогийн хувилбар **1.2.0**, `ZKit.version`)
- Namespace `ZKitSDK`, scripting define **`ZKIT`**, цэс **BlackCandy → ZKit**, логийн угтвар `ZK-->`
- Unity: **6000.0** ба түүнээс дээш (энэ репо 6000.0.84f1 дээр байна)
- Платформ: Android, iOS

---

## Суулгах — алхам алхмаар

Шинэ тоглоомд ZKit-ийг эхнээс нь ажиллуулах хүртэлх бүх алхам, дарааллаар нь. Алхам бүрийн дэлгэрэнгүй доорх хэсгүүдэд бий.

### Шаардлага

- Unity **6000.0** ба түүнээс дээш, **Android Build Support** ба/эсвэл **iOS Build Support** суусан.
- Компьютер дээр **git** суусан, `PATH`-д байх (Package Manager git URL-аар package татахад хэрэгтэй). Шалгах: терминалд `git --version`.
- `github.com/zorigdavaa/ZKit` репод хандах эрх (private бол GitHub-т нэвтэрсэн git credential хэрэгтэй).
- Интернэт (Install Packages SDK-нуудыг татна).

### 1. ZKit package-ийг нэмэх *(хөгжүүлэгч)*

**Window → Package Manager → + → Add package from git URL…** гээд:

```
https://github.com/zorigdavaa/ZKit.git?path=/Assets/ZKit
```

Эсвэл `Packages/manifest.json`-ийн `dependencies`-д шууд нэм:

```json
"io.blackcandy.zkit": "https://github.com/zorigdavaa/ZKit.git?path=/Assets/ZKit"
```

- Тодорхой хувилбар (tag эсвэл commit) хэрэгтэй бол URL-ийн төгсгөлд `#` нэмнэ: `...?path=/Assets/ZKit#v1.0.0`.
- Unity IAP (`com.unity.purchasing`) болон uGUI автоматаар хамт суна.
- Энэ үед гуравдагч талын SDK байхгүй, `ZKIT` define ч байхгүй — **алдаагүй compile хийгдэх ёстой**. ZKit-ийн дуудлагууд SDK-гүйгээр аюулгүй ажиллана (Editor дээр `OnReady` 2 секундын дараа дуудагдана).

### 2. Build target солих

**File → Build Profiles → Android** (эсвэл iOS) → **Switch Platform**. LevelPlay зөвхөн Android/iOS target дээр ажилладаг (Editor-ийн mock зар ч гэсэн).

### 3. Гуравдагч талын SDK суулгах *(release master)*

**BlackCandy → ZKit → Install Packages**. Дараалал:

1. External Dependency Manager (Google) — UPM
2. GameAnalytics SDK — UPM
3. Facebook SDK — `.unitypackage` татаж `Assets/FacebookSDK`-д import хийнэ
4. Ads Mediation (LevelPlay) — UPM, Unity registry

Editor-ийг хаалгүй хүлээ: package бүрийн дараа Unity reload хийж, installer өөрөө үргэлжилнэ. Дуусахад **ZKit Installer** цонхонд *Successfully installed all packages* гарч, Standalone/Android/iOS-д **`ZKIT`** define нэмэгдэнэ (**Project Settings → Player → Scripting Define Symbols**-д шалга). Алдаа гарвал Console-ийг хараад цэсийг дахин ажиллуул — суусан package-уудыг алгасна.

### 4. Ad network adapter суулгах *(release master)*

**Ads Mediation → Network Manager** — тоглоомд ашиглах ad network-уудын adapter-ийг суулга. Android 13+-д **Ads Mediation → Developer Settings → LevelPlay Mediation Settings → Declare AD_ID Permission**-ийг асаа. AdMob ашиглавал тэнд AdMob app key-г оруул.

### 5. ZKit Settings бөглөх *(release master)*

**BlackCandy → ZKit → Settings** — `Assets/Resources/ZKit/ZKitSettings.asset` үүснэ. GameAnalytics, LevelPlay, IAP, Facebook-ийн түлхүүр, ID-уудыг оруул ([3.2](#32-zkit-settings-бөглөх)-г үз).

### 6. Түлхүүрүүдийг SDK-нууд руу хуулах *(release master)*

**BlackCandy → ZKit → Setup Credentials** — GameAnalytics settings, `Assets/FacebookSDK/SDK/Resources/FacebookSettings.asset`, Android manifest-ийг шинэчилнэ. Settings өөрчлөх бүрт дахин ажиллуул.

### 7. Unity Cloud холбох *(release master)*

**Edit → Project Settings → Services** — тоглоомын Unity Cloud project-ийг сонгоно. IAP (Unity Gaming Services)-д заавал хэрэгтэй.

### 8. Native dependency *(release master)*

- **Android:** **Assets → External Dependency Manager → Android Resolver → Force Resolve**.
- **iOS:** build хийхэд CocoaPods ажиллана; Xcode-д `.xcworkspace`-ийг нээ.

### 9. Preload сцен *(хөгжүүлэгч)*

Build index 0 сценд `ZKit.Initialize(OnReady)` дуудаж, `OnReady` дотор тоглоомын сцен рүү шилж ([2.2](#22-preload-сцен)-г үз).

### 10. Шалгах

- **Editor (Android/iOS target):** `isDebug: true`-гээр Play дарахад Console-д `ZK--> Initialize ZKit` гэх мэт лог гарч, `OnReady` дуудагдана. Зар mock-оор гарна.
- **Төхөөрөмж:** `isDebug: true`-гээр Development build хийнэ — LevelPlay Test Suite нээгдэж, бүх ad network-ийг шалгана. Release-д `isDebug: false`.

### ZKit-ийг шинэчлэх

Git package автоматаар шинэчлэгддэггүй (Unity commit-ийг `Packages/packages-lock.json`-д түгжинэ). Шинэчлэхийн тулд:

- Package Manager-т **ижил git URL-ийг дахин Add** хийнэ (сүүлийн commit-ийг татна), эсвэл
- `Packages/packages-lock.json`-оос `"io.blackcandy.zkit"` хэсгийг устгаад Unity руу буцна, эсвэл
- `manifest.json` дахь URL-ийн `#tag`-ийг шинэ хувилбараар солино.

Шинэчилсний дараа `Assets/ZKit/CHANGELOG.md`-ийг уншиж, шинэ SDK нэмэгдсэн бол **Install Packages**-ийг дахин ажиллуул.

### ZKit-ийг устгах

Package Manager → ZKit → **Remove**, дараа нь **Scripting Define Symbols**-оос `ZKIT`-ийг арилга. Гуравдагч талын SDK-нууд (GameAnalytics, LevelPlay, EDM, `Assets/FacebookSDK`) тусдаа үлдэнэ — хэрэггүй бол гараар устга.

---

## 1. Хэн юу хийх вэ

| Ажил | Хөгжүүлэгч | Release master |
|---|:---:|:---:|
| ZKit-ийг тоглоомд суулгах | ✅ | |
| Тоглоомын кодонд `ZKit.ShowRewardedVideo`, `ShowInterstitial`, level event зэргийг бичих | ✅ | |
| Preload сцен хийх (`ZKit.Initialize`) | ✅ | |
| Гуравдагч талын SDK-нуудыг суулгах (*Install Packages*) | | ✅ |
| **ZKit Settings** бөглөх (түлхүүр, app key, ad unit ID, product ID) | | ✅ |
| *Setup Credentials* ажиллуулах, Unity Cloud холбох, LevelPlay adapter суулгах | | ✅ |
| Store-д гаргах build хийх | | ✅ |

> **Хөгжүүлэгч ZKit Settings-ийг бөглөхгүй, засахгүй.** Түлхүүр, ID-уудыг зөвхөн release master оруулна.

---

## 2. Хөгжүүлэгчид

### 2.1 Суулгах

**Window → Package Manager → + → Add package from git URL…**

```
https://github.com/zorigdavaa/ZKit.git?path=/Assets/ZKit
```

Бүх алхмыг [Суулгах — алхам алхмаар](#суулгах--алхам-алхмаар) хэсгээс үз.

### 2.2 Preload сцен

Тоглоомын хамгийн эхний сцен (build index 0) нь зөвхөн ZKit-ийг асаагаад, дараа нь тоглоомын сцен рүү шилжинэ. Жишээ: `Assets/Demo/DemoPreload.unity`.

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;
using ZKitSDK;

public class Preload : MonoBehaviour
{
    void Start()
    {
        // isDebug: true => "ZK-->" лог нэмэгдэж, LevelPlay Test Suite нээгдэнэ
        ZKit.Initialize(OnReady, isDebug: false);
    }

    void OnReady()
    {
        SceneManager.LoadScene("Game");
    }
}
```

`Initialize`-г нэг л удаа дуудна. Эхлэх дараалал:

1. GameAnalytics асна. **iOS дээр эхлээд ATT (App Tracking Transparency) цонх гарна**, хэрэглэгч хариулсны дараа үргэлжилнэ.
2. LevelPlay асна. Амжилттай бол зарууд ачаалж эхэлнэ.
3. Unity Gaming Services → IAP зэрэгцээд асна.

`OnReady` хэзээ дуудагдах вэ:

- **Төхөөрөмж дээр:** LevelPlay асаж дууссаны (амжилттай ч, алдаатай ч) дараа, Unity Gaming Services эхлэлтээ дуусгаж, GameAnalytics remote config бэлэн болоход. **Хугацааны хязгаар байхгүй:** интернэтгүйгээр анх нээхэд холболт орж ирэх хүртэл preload дээр хүлээнэ. 5 секунд тутам `ZK--> Still waiting (...)` лог гарна.
- **LevelPlay алдаатай эхэлбэл** (интернэтгүй, app key буруу) тоглоом **заргүйгээр** эхэлнэ — гацахгүй.
- **Editor дээр:** LevelPlay-г хүлээлгүй 2 секундын дараа.

> `ZKIT` define нэмэгдэхээс өмнө Editor болон төхөөрөмж дээр `OnReady` 2 секундын дараа дуудагдах боловч зар, худалдан авалт, аналитик ажиллахгүй.

### 2.3 Тоглоомын кодонд бичих зүйлс

```csharp
using ZKitSDK;

// --- Level (GameAnalytics). level_001 гэх мэтээр бүртгэгдэнэ
ZKit.NotifyLevelStarted(level);
ZKit.NotifyLevelCompleted(level);            // 2 дахь аргумент: шалтгаан (заавал биш)
ZKit.NotifyLevelFailed(level, "timeout");

// --- Banner (доод голд, 320x50, safe area-г тооцно)
ZKit.ShowBanner();
ZKit.HideBanner();
float h = ZKit.GetBannerAdHeight();          // dp, UI-г banner-т дарагдуулахгүйн тулд

// --- Interstitial (placement нэр GameAnalytics-д харагдана)
ZKit.ShowInterstitial("level_end", () => { /* үргэлжлүүлэх */ });

// --- Rewarded
if (ZKit.IsRewardedAdReady())
{
    ZKit.ShowRewardedVideo("double_coins", success =>
    {
        if (success) GiveReward();
    });
}

// --- Худалдан авалт
ZKit.SetPurchaseHandler((productId, transactionId) => { GiveProduct(productId); return true; }); // Initialize-ээс өмнө
ZKit.BuyNoAds(success => { if (success) RefreshShopUI(); });
ZKit.BuyProduct("com.company.game.coins100", success => { ... });
ZKit.RestorePurchase();                      // iOS дээр Restore товч заавал байх ёстой (Apple-ийн шаардлага)
bool noAds = ZKit.IsNoAds();

// --- Бусад
int days = ZKit.GetDaySinceInstall();
```

### 2.4 Заавал мэдэх ёстой зүйлс

- **Rewarded:** callback зар бүрт яг нэг удаа дуудагдана. Зар бэлэн биш бол шууд `false`. Тоглогч дуустал үзэлгүй хаавал `false`. Товчоо идэвхгүй болгохын тулд `IsRewardedAdReady()`-г ашигла.
- **Interstitial:** `onSuccess` **үргэлж** дуудагдана: зар хаагдсаны дараа, эсвэл зар бэлэн биш, No Ads худалдаж авсан, SDK бэлэн болоогүй үед шууд.
- **No Ads:** худалдаж авсны дараа interstitial болон banner зогсоно. Rewarded ажилласаар байна.
- **Restore:** No Ads-ийг зөвхөн тухайн хэрэглэгч үнэхээр худалдаж авсан бол сэргээнэ. Тоглоом дахин суулгасны дараа эхлэхэд автоматаар сэргэнэ (iOS дээр Restore товч мөн хэрэгтэй).
- **`SetPurchaseHandler`:** шагналыг энд өгөөд хадгалаад `true` буцаа. Гүйлгээ бүрт нэг удаа дуудагдана (No Ads-ээс бусад). Handler тавьсан бол `BuyProduct`-ийн callback дотор шагнал **бүү өг**, зөвхөн дэлгэцээ шинэчил. Handler тавиагүй бол шагналыг callback дотор өгнө.
- **Тасарсан худалдан авалт:** төлбөр төлөгдсөн ч шагнал өгөхөөс өмнө тоглоом хаагдсан бол дараагийн эхлэлд handler дуудагдана. Handler байхгүй, эсвэл `false` буцаасан бол тоглогч тэр бүтээгдэхүүнийг дахин дарахад дахин төлбөр авахгүйгээр өгнө. Шагнал огт өгөгдөөгүй бол Google Play 3 хоногийн дараа мөнгийг буцаана.
- **Хүлээгдэж буй төлбөр** (эцэг эхийн зөвшөөрөл г.м.): `BuyProduct` `false` буцаана. Дараа нь төлөгдвөл handler дуудагдана (No Ads автоматаар идэвхжинэ).
- **`Initialize`-ээс өмнө:** `ShowRewardedVideo`, `BuyNoAds` Editor дээр `true`, төхөөрөмж дээр `false`. `ShowInterstitial` `onSuccess`-ийг шууд дуудна.
- **LevelPlay асахаас өмнө:** `ShowBanner` дуудсан бол LevelPlay бэлэн болмогц banner гарна.
- **Editor дээр:** `BuyProduct` үргэлж амжилттай. LevelPlay Editor дээр mock зар үзүүлнэ — **зөвхөн build target Android эсвэл iOS байхад**.

### 2.5 A/B тест

A/B тест ажиллуулах бол `IABTestManager`-ийг хэрэгжүүлсэн компонентыг **preload сцендээ тусдаа GameObject** дээр нэмнэ. Жишээ: `Runtime/Scripts/ZKAbTestManagerExample.cs`.

```csharp
public class MyAbTests : MonoBehaviour, IABTestManager
{
    public static ABTest ShopLayout = new ABTest("shop_layout", "var_b");
    public static ABTest Difficulty = new ABTest("difficulty", new List<string> { "easy", "hard" });

    public void Initialize()   // OnReady-ээс өмнө нэг удаа дуудагдана
    {
        ShopLayout.InitWithGA();
        Difficulty.InitWithGA();
    }
}

// Тоглоомын кодонд (OnReady-ээс хойш)
if (MyAbTests.ShopLayout.IsControlGroup) { ... } else { ... }
MyAbTests tests = ZKit.GetAbTest<MyAbTests>();      // эсвэл ZKit.AbTest; байхгүй бол null
```

- Preload сцен дээр `IABTestManager` байхгүй бол `ZKit.AbTest` нь `null` — алдаа биш.
- `InitWithGA()`: GameAnalytics Remote Config-оос утга авна. Key алга бол **`control`**.
- `InitWithZK()`: QA цэсээр сонгосон хувилбар, эс бөгөөс Settings дахь `AB Test Key`-ийн GameAnalytics утга.
- **QA цэс:** preload сцен дээр `IABTestManager` байвал ZKit автоматаар үүсгэнэ. Development build/Editor дээр үргэлж, release дээр `Enable Ab Test Qa Menu` асаавал. Баруун дээд буланд 10 удаа дарж нээнэ; сонголт аппыг дахин эхлүүлсний дараа хэрэгжинэ.

---

## 3. Release master-т

### 3.1 Гуравдагч талын SDK суулгах

Цэс: **BlackCandy → ZKit → Install Packages**

1. External Dependency Manager (Google)
2. GameAnalytics SDK
3. Facebook SDK — `.unitypackage` татаж `Assets/FacebookSDK`-д import хийнэ (CandyKit-тэй адил)
4. Ads Mediation (LevelPlay) — `com.unity.services.levelplay`, Unity registry-ээс

- Editor-оо хаалгүй хүлээ — reload болсны дараа installer өөрөө үргэлжилнэ.
- Бүгд суусны дараа Standalone, Android, iOS-д **`ZKIT`** define нэмэгдэнэ.
- Дараа нь **Ads Mediation → Network Manager**-ээс хэрэгтэй ad network adapter-уудыг суулга.
- `Assets/FacebookSDK` аль хэдийн байвал Facebook-ийг алгасна (дахин татахгүй).
- AdMob adapter ашиглавал: **Ads Mediation → Developer Settings → LevelPlay Mediation Settings**-д AdMob app key оруул.
- Android 13+: мөн тэр цонхонд **Declare AD_ID Permission**-ийг асаа.

### 3.2 ZKit Settings бөглөх

Цэс: **BlackCandy → ZKit → Settings** (`Assets/Resources/ZKit/ZKitSettings.asset`).

| Талбар | Хаанаас авах |
|---|---|
| Use Game Analytics / Use Facebook / Use Ads / Use IAP | ZKit аль үйлчилгээг асаахыг сонгоно. Анхдагчаар бүгд асаалттай ([3.4](#34-үйлчилгээг-сонгож-асаах)-г үз) |
| Use Level Play Placements | Тоглоомын placement нэрүүдийг LevelPlay dashboard-д үүсгэсэн бол асаа (placement capping). Banner-т `Banner` нэртэй placement хэрэгтэй. Үгүй бол унтраалттай үлдээ |
| **Android / iOS** → GameAnalytics Game Key + Secret | GameAnalytics тоглоомын тохиргоо |
| → LevelPlay App Key | LevelPlay dashboard → Apps |
| → Banner / Interstitial / Rewarded Ad Unit ID | LevelPlay dashboard → Ad units (платформ бүрт тусдаа) |
| → Banner / Interstitial / Rewarded Bid Floor | Заавал биш. Хамгийн бага үнэ (USD), `0` = байхгүй. eCPM өсгөж fill бууруулна — dashboard-ийн өгөгдөл гарсны дараа тохируул |
| → No Ads Product ID | "Remove ads" бүтээгдэхүүний store ID. Автоматаар бүртгэгдэнэ, Products-д нэмэх шаардлагагүй |
| → Products | Бусад IAP бүтээгдэхүүн (`ZkProduct` asset: *Create → IAP → IAP Product*) |
| Facebook App ID / Facebook App Client Token | Meta App Dashboard → App settings → Basic (App ID), Advanced (Client token) |
| Att Usage Description | iOS ATT цонхонд гарах текст (Apple шалгана) |
| AB Test Key / AB Test Values | Remote config key (≤15 тэмдэгт) ба QA-д сонгох хувилбарууд |
| Enable Ab Test Qa Menu | Release build дээр ч A/B QA цэсийг харуулах |

Дараа нь **BlackCandy → ZKit → Setup Credentials** — GameAnalytics түлхүүрийг GameAnalytics-ийн тохиргоо руу, Facebook App ID / Client Token-ийг `Assets/FacebookSDK/SDK/Resources/FacebookSettings.asset` руу хуулж, Android manifest-ийг шинэчилнэ (`FacebookSettings.asset`-ийг commit хий). **Түлхүүр өөрчлөх бүрт дахин ажиллуул.**

Мөн: **Edit → Project Settings → Services**-ээс Unity Cloud project-той холбоно (IAP-д хэрэгтэй).

### 3.3 Build хийх

- `ZKIT` нь **Project Settings → Player → Scripting Define Symbols**-д байгаа эсэхийг шалга.
- **Android:** **Assets → External Dependency Manager → Android Resolver → Force Resolve**. Store-д IL2CPP + ARM64.
- **iOS:** CocoaPods ашигладаг тул `.xcworkspace`-ийг нээнэ. `NSUserTrackingUsageDescription` Info.plist-д автоматаар нэмэгдэнэ. `SKAdNetworkItems` байгаа эсэхийг шалга.
- Гаргахаасаа өмнө `isDebug: true`-гээр Development build хийж, **LevelPlay Test Suite**-ээр бүх network ажиллаж байгааг шалга. Release build-д `isDebug: false` байх ёстой.
- GDPR/CCPA consent ZKit-д ороогүй. Шаардлагатай бол `LevelPlayPrivacySettings`-ийг `ZKit.Initialize`-ээс өмнө тоглоомын кодонд тохируул.

### 3.4 Үйлчилгээг сонгож асаах

**ZKit Settings** дээрх дөрвөн сонголтоор үйлчилгээ бүрийг тусад нь унтрааж болно. Унтраасан үйлчилгээ асахгүй, `OnReady` түүнийг хүлээхгүй. Тоглоомын кодыг өөрчлөх шаардлагагүй — дуудлагууд аюулгүй хэвээр.

| Сонголт | Унтраавал |
|---|---|
| Use Game Analytics | ZKit GameAnalytics-ийг асаахгүй, remote config хүлээхгүй. ZKit-ийн event-үүд илгээгдсээр байна (өөр SDK асаасан бол хүрнэ) |
| Use Facebook | ZKit Facebook SDK-г асаахгүй |
| Use Ads | LevelPlay асахгүй. `ShowInterstitial` шууд үргэлжилнэ, `ShowRewardedVideo` `false`, `GetBannerAdHeight` `0` |
| Use IAP | Unity Gaming Services болон дэлгүүр асахгүй. `BuyProduct` үргэлж `false` |

Код дотроос: `ZKit.UseGameAnalytics`, `ZKit.UseFacebook`, `ZKit.UseAds`, `ZKit.UseIAP`.

**TinySauce / VoodooSauce-той хамт:** эдгээр нь GameAnalytics, Facebook-ийг өөрсдөө асаадаг тул **Use Game Analytics**, **Use Facebook**-ийг унтраа. Зөвхөн худалдан авалт хэрэгтэй бол **Use Ads**-ийг ч унтраагаад зөвхөн **Use IAP**-ийг үлдээ.

- GameAnalytics-ийг унтраасан бол A/B тестийн утга бэлэн болсон эсэхийг ZKit шалгахгүй.
- iOS-ийн ATT цонх зөвхөн GameAnalytics, Facebook, зар **гурвуулаа** унтраалттай үед гарахгүй.
- Унтраасан ч SDK-ийн файлууд build-д орсоор байна.

---

## 4. ZKit-ийг өөрийг нь хөгжүүлэх (SDK maintainer)

```
Assets/
  ZKit/                          <- PACKAGE (io.blackcandy.zkit)
    Runtime/Scripts/
      ZKit.cs                    <- public API — эндээс эхэл
      ZKit.Initialization.cs     <- эхлүүлэх дараалал (GA/ATT → LevelPlay → ads)
      ZKitObject.cs              <- UGS + GA-г хүлээж, A/B тест эхлүүлээд OnReady дуудна
      ZkLevelPlay.cs             <- LevelPlay зар (banner, interstitial, rewarded)
      ZkFacebook.cs              <- FB.Init + ActivateApp
      ZkGameAnalyticsILRD.cs     <- LevelPlay ad revenue → GameAnalytics
      ZkGameAnalyticsInitializer.cs <- GameAnalytics + iOS ATT
      ZkIAPManager.cs            <- Unity IAP
      IABTestManager.cs, ABTest.cs, ZKAbTestManagerExample.cs, ZkAbTestQaMenu.cs, ABTestButton.cs
      ZKitSettingsScriptableObject.cs
    Runtime/Resources/ZKit/ABTestTester.prefab
    Editor/Scripts/
      ZKInstaller.cs             <- "Install Packages"
      ZKitSettings.cs            <- "Settings" / "Setup Credentials"
      ZKitOnImport.cs            <- ZKIT define нэмнэ
      PostProcessorBuild.cs      <- iOS Info.plist (ATT текст)
  Demo/                          <- жишээ сцен
  Resources/ZKit/ZKitSettings.asset   <- энэ тест төслийн тохиргоо (хоосон)
```

1. Репог **Unity 6000.0.84f1**-ээр нээнэ.
2. **BlackCandy → ZKit → Install Packages** ажиллуулна (энэ репод SDK-ууд суугаагүй, `ZKIT` define хоосон).
3. Build target-ийг Android/iOS болгоод `Assets/Demo/DemoPreload.unity`-г Play.
4. SDK-ийн дуудлага бүрийг `#if ZKIT` дотор хийнэ. Логт `ZK-->` угтвар.
5. Хувилбар гаргахдаа `package.json` болон `ZKit.version`-ийг **хоёуланд** нь өөрчилж, `CHANGELOG.md`-д бичээд tag тавина (`v1.0.1`).

---

## 5. Асуудал шийдэх

| Асуудал | Шалтгаан / шийдэл |
|---|---|
| `OnReady` дуудагдахгүй | `ZK--> Still waiting` логийг хар. GameAnalytics remote config ирээгүй бол интернэт болон GA түлхүүрийг шалга. |
| Зар гарахгүй | `ZKIT` алга; LevelPlay App Key / ad unit ID буруу; adapter суугаагүй. `ZK--> LevelPlay init failed` логийг хар. `isDebug: true`-гээр Test Suite нээ. |
| Editor дээр mock зар гарахгүй | Build target Standalone байна — Android эсвэл iOS болго. |
| `GameAnalyticsSDK`, `Unity.Services.LevelPlay`-тэй холбоотой compile алдаа | `ZKIT` байгаа ч SDK дутуу. *Install Packages* ажиллуул. |
| Төхөөрөмж дээр худалдан авалт амжилтгүй | Unity Cloud-тэй холбогдоогүй; product ID таарахгүй; test track/sandbox tester алга. |
| iOS дээр апп эхлэхэд унана | Info.plist-д `NSUserTrackingUsageDescription` алга — build log-д `ZK--> Added NSUserTrackingUsageDescription` байгаа эсэхийг шалга. |
| Android build-д duplicate class / AAR дутуу | Android Resolver → Force Resolve. |
| `ZK--> Facebook failed to initialize` | Setup Credentials ажиллуулаагүй, эсвэл App ID / Client Token буруу. |
