# GameUp SDK — API index (tự sinh)

> **Không sửa tay.** Sinh bởi `GameUp → Project → Sync GameUp source for AI` từ assembly thật của `com.ohze.gameup.sdk` `2.2.1`; lần sync sau sẽ ghi đè.

- Source đọc được: `Assets/GameUpSDK/` — cột **File** bên dưới là đường dẫn tương đối so với thư mục này.
- Đường dẫn trong Unity (dùng cho asmdef/AssetDatabase): `Assets/GameUpSDK/`.
- Chữ ký lấy bằng reflection → khớp bản đang cài. Hành vi, comment, ví dụ → mở file nguồn.
- Chỉ liệt kê member `public`/`protected` và field `[SerializeField]`. `[Obsolete]` = đừng dùng cho code mới.

## Assembly (asmdef cần reference)

| asmdef | Namespace |
|---|---|
| `GameUp.SDK.Runtime` | `GameUp.Core`, `GameUp.SDK` |

## Class nền để kế thừa

Kế thừa những class này thay vì tự viết lại. **abstract** = bắt buộc override; **virtual** = hook tuỳ chọn (nhớ gọi `base.` nếu class nền có logic).

| Type | Namespace | abstract | virtual | File |
|---|---|---|---|---|
| `AdmobAppOpenAd` | `GameUp.SDK` | — | `IsAvailable()`, `RequestAdInternal()`, `Load()` | [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs) |
| `AdmobBannerAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs) |
| `AdmobInterstitialAd` | `GameUp.SDK` | — | `IsAvailable()`, `RequestAdInternal()`, `Load()` | [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs) |
| `AdmobNativeBannerBridge` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Admob/AdmobNativeBannerBridge.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobNativeBannerBridge.cs) |
| `AdmobNativeFullscreenAd` | `GameUp.SDK` | — | `IsAvailable()`, `RequestAdInternal()`, `Load()` | [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs) |
| `AdmobRewardedAd` | `GameUp.SDK` | — | `IsAvailable()`, `RequestAdInternal()`, `Load()` | [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs) |
| `BaseAdFormat` | `GameUp.SDK` | `IsAvailable()`, `RequestAdInternal()` | `Load()` | [Scripts/Runtime/Ads/Refactor/Base/BaseAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/BaseAdFormat.cs) |
| `DummyAppOpenAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Base/DummyAppOpenAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/DummyAppOpenAd.cs) |
| `DummyNativeFullscreenAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Base/DummyNativeFullscreenAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/DummyNativeFullscreenAd.cs) |
| `FirebaseRemoteConfigUtils` | `GameUp.SDK` | — | `GetDefaultValues()`, `GetRemoteConfigTargets()`, `ShouldIncludeFieldAsDefault()`, `BuildDefaultsFromTargets()` | [Scripts/Runtime/Firebase/FirebaseRemoteConfigUtils.cs](Assets/GameUpSDK/Scripts/Runtime/Firebase/FirebaseRemoteConfigUtils.cs) |
| `IronSourceBannerAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs) |
| `IronSourceInterstitialAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs) |
| `IronSourceRewardedAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs) |
| `MaxAdFormat` | `GameUp.SDK` | `Dispose()`, `IsUnitReady()`, `LoadUnit()`, `ShowUnit()` | `Load()`, `IsAvailable()`, `Show()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Max/MaxAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxAdFormat.cs) |
| `MaxAppOpenAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `Show()`, `RequestAdInternal()`, `Dispose()`, `IsUnitReady()`, `LoadUnit()`, `ShowUnit()` | [Scripts/Runtime/Ads/Refactor/Max/MaxAppOpenAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxAppOpenAd.cs) |
| `MaxBannerAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()` | [Scripts/Runtime/Ads/Refactor/Max/MaxBannerAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxBannerAd.cs) |
| `MaxInterstitialAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `Show()`, `RequestAdInternal()`, `Dispose()`, `IsUnitReady()`, `LoadUnit()`, `ShowUnit()` | [Scripts/Runtime/Ads/Refactor/Max/MaxInterstitialAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxInterstitialAd.cs) |
| `MaxRewardedAd` | `GameUp.SDK` | — | `Load()`, `IsAvailable()`, `RequestAdInternal()`, `Dispose()`, `Show()`, `IsUnitReady()`, `LoadUnit()`, `ShowUnit()` | [Scripts/Runtime/Ads/Refactor/Max/MaxRewardedAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxRewardedAd.cs) |

## Prefab có sẵn trong package

Không chép sang thư mục source (file YAML lớn). Prefab trong package cài qua UPM là read-only — dùng tool setup của package (hoặc Prefab Variant trong `_MainProject`), không sửa bản gốc.

- `Assets/GameUpSDK/Prefab/AdmobAds.prefab`
- `Assets/GameUpSDK/Prefab/AppmetricaObject.prefab`
- `Assets/GameUpSDK/Prefab/AppsFlyerObject.prefab`
- `Assets/GameUpSDK/Prefab/IronSourceAds.prefab`
- `Assets/GameUpSDK/Prefab/MaxAds.prefab`
- `Assets/GameUpSDK/Prefab/SDK.prefab`

## Scripts/Runtime

### `public class GUDefinetion`

`GameUp.SDK` · [Scripts/Runtime/GUDefinetion.cs](Assets/GameUpSDK/Scripts/Runtime/GUDefinetion.cs)

- `public const string DepsReadyDefine`
- `public const string FirebaseDepsInstalled`
- `public const string AppsFlyerDepsInstalled`
- `public const string GameAnalyticsDepsInstalled`
- `public const string AdMobDepsInstalled`
- `public const string LevelPlayDepsInstalled`
- `public const string FacebookDepsInstalled`
- `public const string MaxDepsInstalled`
- `public const string AppMetricaDepsInstalled`
- `public const string AdjustDepsInstalled`
- `public const string MmpAppsFlyer`
- `public const string MmpAdjust`
- `[Obsolete] public const string PrimaryMediationLevelPlay`
- `[Obsolete] public const string PrimaryMediationAdMob`
- `[Obsolete] public const string PrimaryMediationMax`

### `public static class MainThreadDispatcher`

`GameUp.SDK` · [Scripts/Runtime/MainThreadDispatcher.cs](Assets/GameUpSDK/Scripts/Runtime/MainThreadDispatcher.cs)

> Ensures SDK callbacks that may run off the main thread are invoked on the Unity main thread.

- `public static void Enqueue(Action action)`
- `public static void ProcessQueue()`

## Scripts/Runtime/Adjust

### `public static class AdjustAnalyticsUtils`

`GameUp.SDK` · [Scripts/Runtime/Adjust/AdjustAnalyticsUtils.cs](Assets/GameUpSDK/Scripts/Runtime/Adjust/AdjustAnalyticsUtils.cs)

> Adjust MMP — vai trò tương đương `AppsFlyerUtils`: init SDK từ `GameUpSdkConfig.adjust`, gửi event chuyển đổi, ad revenue và purchase. Không cần đặt prefab Adjust vào scene: SDK được init lúc load scene đầu. Nếu scene đã có prefab Adjust tự init (Start Manually = false) thì để prefab lo, không init lần hai. Chỉ hoạt động khi MMP đang chọn là Adjust (define GAMEUP_MMP_ADJUST); ngược lại mọi hàm là no-op.

- `public static bool IsInitialized { get; }`
- `public static void Initialize()`
- `public static void LogEvent(string eventName, Dictionary<string, string> eventValues = null)`
- `public static void LogPurchase(string eventName, double revenue, string currency, string orderId, string productId, Dictionary<string, string> eventValues = null)`
- `public static void LogAdRevenue(AdImpressionData data)`
- `public static void SetCustomerUserId(string userId)`

## Scripts/Runtime/Ads

### `public class RemoveAdsSetting : Singleton<RemoveAdsSetting>`

`GameUp.Core` · [Scripts/Runtime/Ads/RemoveAdsSetting.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/RemoveAdsSetting.cs)

- `public const string RemoveInter`
- `public const string RemoveAllAds`
- `public readonly BooleanVar IsRemoveInter`
- `public readonly BooleanVar IsRemoveAllAds`

### `public static class AdFormatName`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdFormatName.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdFormatName.cs)

> Tên định dạng ad thống nhất gửi lên analytics / MMP. Mỗi mediation ghi một kiểu ("Interstitial_High", "INTER", "rewarded_video", "NativeBanner_iOS"…) — gửi thẳng lên thì cùng một định dạng bị tách thành nhiều dòng báo cáo.

- `public const string Banner`
- `public const string MRec`
- `public const string Interstitial`
- `public const string Rewarded`
- `public const string AppOpen`
- `public const string Native`
- `public const string Unknown`
- `public static string Normalize(string rawFormat)`

### `public static class AdHistoryTracker`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdHistoryTracker.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdHistoryTracker.cs)

- `public static void MarkAdClosed(AdUnitType adType)`
- `public static float GetTimeSinceLastClosed(AdUnitType adType)`

### `public class AdImpressionData`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsEvent.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsEvent.cs)

> DTO for ad impression data (ARM). Used when forwarding IronSource/LevelPlay impression data to GameUpAnalytics.

- `public string AdNetwork { get; set; }`
- `public MediationProvider Mediation { get; set; }`
- `public string DebugAdSource { get; set; }`
- `public string AdUnit { get; set; }`
- `public string InstanceName { get; set; }`
- `public string AdFormat { get; set; }`
- `public double? Revenue { get; set; }`
- `public string Currency { get; set; }`
- `public string ResolvedCurrency { get; }`
- `public string FormatName { get; }`
- `public bool HasValidRevenue { get; }`
- `public bool IsServedByAdmob { get; }`

### `public static class AdsEvent`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsEvent.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsEvent.cs)

> Centralized Firebase event names and parameter names for ads logging. PascalCase for identifiers, snake_case for values.

- `public const string InterStartLoad`
- `public const string InterCompleteLoad`
- `public const string InterLoadFail`
- `public const string InterShow`
- `public const string InterShowComplete`
- `public const string RewardStartLoad`
- `public const string RewardCompleteLoad`
- `public const string RewardLoadFail`
- `public const string RewardShow`
- `public const string RewardShowComplete`
- `public const string AppOpenStartLoad`
- `public const string AppOpenCompleteLoad`
- `public const string AppOpenLoadFail`
- `public const string AdsRequest`
- `public const string AdsAvailable`
- `public const string AdsShowSuccess`
- `public const string AdsShowFail`
- `public const string AfInterShow`
- `public const string AfInterDisplayed`
- `public const string AfRewardShow`
- `public const string AfRewardDisplayed`
- `public const string ParamWhere`
- `public const string ParamLevel`
- `public const string ParamSource`
- `public const string ParamAdType`
- `public const string ParamPlacement`
- `public const string ParamAfLevel`
- `public const string ParamMediation`
- `public const string AdTypeBanner`
- `public const string AdTypeInterstitial`
- `public const string AdTypeRewardedVideo`
- `public const string AdTypeAppOpen`
- `public const string AdTypeNativeAd`
- `public static bool CaptureAdSource { get; set; }`
- `public static event Action<AdImpressionData> OnImpressionDataReady`
- `public static event Action<string, string> OnBannerSwap`
- `public static string GetMediationName(MediationProvider provider)`

### `public class AdsExample : MonoBehaviour`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsExample.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsExample.cs)

> Bảng test quảng cáo: thu gọn/mở rộng được, hiện trạng thái từng mediation và mạng đã phục vụ impression.

### `public class Example : MonoBehaviour`

`GameUp.SDK` · [Scripts/Runtime/Ads/Example.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Example.cs)

### `public class PrivacyManager : MonoSingleton<PrivacyManager>`

`GameUp.SDK` · [Scripts/Runtime/Ads/PrivacyManager.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/PrivacyManager.cs)

> Luồng privacy: ATT (iOS 14.5+) rồi tới UMP consent form. ATT và GDPR là hai thứ độc lập — từ chối ATT KHÔNG miễn nghĩa vụ hiện form GDPR, nên UMP luôn được chạy bất kể kết quả ATT.

- `public bool IsCompleted { get; }`
- `public bool CanRequestAds { get; }`
- `public bool TrackingAllowed { get; }`
- `[Obsolete] public bool ConsentGranted { get; }`
- `public PrivacyResult Result { get; }`
- `public bool PrivacyOptionsRequired { get; }`
- `protected override void Awake()`
- `public void BeginPrivacyFlow(Action<PrivacyResult> onCompleted = null)`
- `public void ShowPrivacyOptionsForm(Action<string> onError = null)`
- `public void ResetConsent()`

### `public struct PrivacyResult`

`GameUp.SDK` · [Scripts/Runtime/Ads/PrivacyManager.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/PrivacyManager.cs)

> Kết quả luồng privacy. Hai tín hiệu này ĐỘC LẬP với nhau, đừng gộp làm một: một bên quyết định có được bắn request hay không, bên kia chỉ ảnh hưởng chất lượng ad.

- `public readonly bool CanRequestAds`
- `public readonly bool TrackingAllowed`
- `public PrivacyResult(bool canRequestAds, bool trackingAllowed)`

### `public class ShowAdByKey : IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/Example.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Example.cs)

- `public ShowAdByKey(AdUnitType adType, Func<bool> funcCheckHideAd)`
- `public bool CanShow(AdUnitType adType, string where, out string reason)`
- `public string GetString()`

## Scripts/Runtime/Ads/AdsRules

### `public class AdCappingManager : MonoSingleton<AdCappingManager>`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/AdCappingManager.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/AdCappingManager.cs)

- `[SerializeField] private float defaultCappingTime`
- `public bool IsAnyAdShowing { get; }`
- `protected override void Awake()`
- `public void SetCappingLimit(AdUnitType groupId, float limit, float seconds)`
- `public bool IsCappingReady(AdUnitType groupId = AdUnitType.Interstitial)`
- `public void ResetCapping(AdUnitType adUnitType)`
- `public void PauseAllCapping()`
- `public void ResumeAllCapping()`

### `public class CappingTimeCondition : IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs)

- `public CappingTimeCondition(AdUnitType adUnitType = AdUnitType.Interstitial, float cappingTime = 60f, float startCounter = 60f)`
- `public bool CanShow(AdUnitType adType, string where, out string reason)`
- `public string GetString()`

### `public class CrossFormatCooldownCondition : IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs)

- `public CrossFormatCooldownCondition(AdUnitType targetAdType, AdUnitType triggerAdType, float cooldownSeconds)`
- `public bool CanShow(AdUnitType adType, string where, out string reason)`
- `public string GetString()`

### `public class HideBannerFromRemote : IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs)

- `public HideBannerFromRemote(Func<bool> getHideBannerFunc)`
- `public bool CanShow(AdUnitType adType, string where, out string reason)`
- `public string GetString()`

### `public interface IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/IAdCondition.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/IAdCondition.cs)

- `bool CanShow(AdUnitType adType, string where, out string reason)`
- `string GetString()`

### `public class MinLevelCondition : IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs)

- `public MinLevelCondition(int minLevelRequired, Func<int> getCurrentLevelFunc)`
- `public bool CanShow(AdUnitType adType, string where, out string reason)`
- `public string GetString()`

### `public class RemoveAdCondition : IAdCondition`

`GameUp.SDK` · [Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/AdsRules/CappingTimeCondition.cs)

- `public RemoveAdCondition(List<AdUnitType> removeAdUnits, Func<bool> getRemoveAdFunc)`
- `public bool CanShow(AdUnitType adType, string where, out string reason)`
- `public string GetString()`

## Scripts/Runtime/Ads/Refactor

### `public class AdsManager : MonoSingleton<AdsManager>`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/AdsManager.NativeOverlay.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/AdsManager.NativeOverlay.cs)

- `[SerializeField] private GameUpAdsConfig configOverride`
- `public List<MediationProvider> mediationPriority`
- `[SerializeField] private int nativeCtaClickRate`
- `public static Action<string> OnBannerLoadedEvent`
- `public bool IsInitialized { get; }`
- `public bool AreAllNetworksInitialized { get; }`
- `public Dictionary<MediationProvider, IAdNetwork> Networks { get; }`
- `public event Action OnAdsInitialized`
- `public bool IsNativeOverlayAvailable(string where = "default")`
- `public void LoadNativeOverlay(string where = "default")`
- `public void ShowNativeOverlay(string where = "default", NativeOverlayOptions options = null, Action onSuccess = null, Action onFail = null)`
- `public void HideNativeOverlay()`
- `public void DestroyNativeOverlay(string where = "default")`
- `public void RefreshNativeOverlayVisibility()`
- `protected override void Awake()`
- `public void ExportLegacyInto(GameUpAdsConfig target)`
- `public void RetryInitializeAfterConsent()`
- `public void SetConsent(bool isConsent)`
- `public void UpdateNativeCtaClickRate(float clickRate)`
- `public void AddCondition(IAdCondition condition)`
- `public void RefreshBannerVisibility()`
- `public IAdNetwork GetAvailableProvider(AdUnitType adType, string where)`
- `public bool IsRewardedVideoAvailable(string where = null)`
- `public void ShowRewardedVideo(string where, Action onSuccess = null, Action onFail = null)`
- `public void ShowRewardedVideo(string where, int currentLevel, Action onSuccess = null, Action onFail = null)`
- `public bool IsInterstitialAvailable(string where = null)`
- `public void ShowInterstitial(string where, int currentLevel, Action onSuccess = null, Action onFail = null)`
- `public bool IsAppOpenAdAvailable(string where = "default")`
- `public void ShowAppOpenAds(string where = "default", Action onSuccess = null, Action onFail = null)`
- `public bool IsBannerAvailable(string where = null)`
- `public void ShowBanner(string where)`
- `public void HideBanner(string where)`
- `public bool IsNativeAdAvailable(string where = null)`
- `public void ShowNativeAd(string where = "default", Action onSuccess = null, Action onFail = null)`
- `public void HideNativeAd(string where = "default")`
- `public void LoadAd(AdUnitType adType, string where = null)`

### `public class AdsTracker : MonoBehaviour`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/AdsTracker.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/AdsTracker.cs)

- `public void RegisterPlacementLevel(string where, int level)`
- `public void SubscribeToNetwork(IAdNetwork network)`
- `public void LogVideoAdsRequested(string adType, string where, bool isAvailable)`
- `public void LogAdsEventManager(string eventName, string adType, string placement, string failReason = null, string mediation = null)`

### `public enum BannerFormatType`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/AdsManager.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/AdsManager.cs)

- `StandardBanner, NativeOverlay`

### `public enum BannerSize`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/AdsManager.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/AdsManager.cs)

- `Banner, Large, Adaptive, MediumRectangle, Leaderboard`

### `public static class NativeAdConfigBridge`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/NativeAdConfigBridge.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/NativeAdConfigBridge.cs)

> Cầu nối cấu hình Native Ads xuống lớp native (Android/iOS). Hiện dùng để set tỉ lệ biến toàn bộ vùng quảng cáo thành CTA (overlay trap).

- `public static void SetGlobalCtaClickRate(int ratePercent)`

### `public class TimerHelper : MonoSingleton<TimerHelper>`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/TimerHelper.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/TimerHelper.cs)

- `protected override bool IsPersistent { get; }`
- `public static void Schedule(float time, Action callback)`

## Scripts/Runtime/Ads/Refactor/Admob

### `public class AdmobAppOpenAd : BaseAdFormat, IAppOpenAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs)

- `public AdmobAppOpenAd(AdUnitConfig config)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`

### `public class AdmobBannerAd : BaseAdFormat, IBannerAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs)

- `public AdmobBannerAd(AdUnitConfig config)`
- `public override void Load(string where = null)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where)`
- `public void Hide(string where)`
- `public void Restore(string where)`

### `public class AdmobBannerDispatcher : IAdFormat, IBannerAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs)

- `public event Action<string> OnAdLoaded`
- `public event Action<string, string> OnAdLoadFailed`
- `public event Action<string> OnAdDisplayed`
- `public event Action<string, string> OnAdDisplayFailed`
- `public event Action<string> OnAdClosed`
- `public AdmobBannerDispatcher(AdUnitConfig config)`
- `public bool IsAvailable(string where = null)`
- `public void Load(string where = "default")`
- `public void LoadAll()`
- `public void Show(string where = "default")`
- `public void Hide(string where = "default")`
- `public void Restore(string where)`

### `public class AdmobInterstitialAd : BaseAdFormat, IInterstitialAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs)

- `public AdmobInterstitialAd(AdUnitConfig config)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`

### `public class AdmobNativeBannerBridge : BaseAdFormat, IBannerAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobNativeBannerBridge.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobNativeBannerBridge.cs)

- `public event Action<string> OnCollapsedNativeBanner`
- `public AdmobNativeBannerBridge(AdUnitConfig config)`
- `public override void Load(string where = null)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where)`
- `public void Hide(string where)`
- `public void Restore(string where)`

### `public class AdmobNativeFullscreenAd : BaseAdFormat, INativeFullScreenAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs)

- `public AdmobNativeFullscreenAd(AdUnitConfig config)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`
- `public void Hide()`

### `public sealed class AdmobNativeOverlayAd : IAdFormat, IDisposable, INativeOverlayAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobNativeOverlayAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobNativeOverlayAd.cs)

> AdMob C# NativeOverlayAd. No GameUp Java/Objective-C bridge is used. One visible overlay per adapter; cache and waterfall are keyed by resolved unit ID.

- `public event Action<string> OnAdLoaded`
- `public event Action<string, string> OnAdLoadFailed`
- `public event Action<string> OnAdDisplayed`
- `public event Action<string, string> OnAdDisplayFailed`
- `public event Action<string> OnAdClosed`
- `public event Action<string> OnAdClicked`
- `public event Action<string> OnAdImpressionRecorded`
- `public event Action<string> OnFullScreenOpened`
- `public event Action<string> OnFullScreenClosed`
- `public AdmobNativeOverlayAd(AdUnitConfig config, NativeOverlayOptions defaults)`
- `public void LoadAll()`
- `public void Load(string where = null)`
- `public bool IsAvailable(string where = null)`
- `public void Show(string where, NativeOverlayOptions options, Action onSuccess, Action onFail)`
- `public void Hide()`
- `public void Destroy(string where)`
- `public void Dispose()`

### `public class AdmobNetwork : MonoBehaviour, IAdNetwork, INativeOverlayNetwork`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobNetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobNetwork.cs)

- `[SerializeField] private GameUpAdsConfig configOverride`
- `[SerializeField] private List<string> testDevices`
- `[SerializeField] private bool showMediationInspector`
- `[SerializeField] private AdUnitConfig interstitialConfig`
- `[SerializeField] private AdUnitConfig rewardedConfig`
- `[SerializeField] private AdUnitConfig appOpenConfig`
- `[SerializeField] private AdUnitConfig bannerConfig`
- `[SerializeField] private AdUnitConfig nativeAdConfig`
- `public bool IsInitialized { get; }`
- `public Action<IAdNetwork> OnInitialized { get; set; }`
- `public MediationProvider MediationProvider { get; set; }`
- `public IInterstitialAd InterstitialAd { get; }`
- `public IRewardedAd RewardedAd { get; }`
- `public IAppOpenAd AppOpenAd { get; }`
- `public IBannerAd BannerAd { get; }`
- `public INativeFullScreenAd NativeFullScreenAd { get; }`
- `public INativeOverlayAd NativeOverlayAd { get; }`
- `public AdmobAdsSettings Settings { get; }`
- `public void Initialize()`
- `public void SetConsent(bool isConsent)`
- `public AdmobAdsSettings ExportLegacySettings()`

### `public class AdmobRewardedAd : BaseAdFormat, IRewardedAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/AdmobAdFormat.cs)

- `public AdmobRewardedAd(AdUnitConfig config)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`

### `public class FullScreenNativeAdManager : MonoSingleton<FullScreenNativeAdManager>`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/FullScreenNativeAdManager.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/FullScreenNativeAdManager.cs)

- `public event Action<string> OnAdLoadedEvent`
- `public event Action<string, string> OnAdLoadFailedEvent`
- `public event Action<string, string> OnAdClosedEvent`
- `public event Action<string, string> OnAdDisplayedEvent`
- `public event Action<string, string, double, string> OnAdPaidEvent`
- `public event Action<string, string> OnAdLogEvent`
- `protected override void Awake()`
- `public void RequestAd(string adUnit)`
- `public bool IsAdReady(string adUnit)`
- `public bool ShowFullScreenAd(string adUnit, string where)`
- `public void ForceCloseAd()`

### `public class RuntimeCollapsibleUI : MonoBehaviour`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Admob/RuntimeCollapsibleUI.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Admob/RuntimeCollapsibleUI.cs)

> Tự động sinh giao diện Nút Gập/Mở Native Ad bằng code lúc Runtime. Thiết kế: Nền đen bao quanh, thanh ngang trên đỉnh có Nút bấm vuông góc phải. Font LegacyRuntime.

- `public static RuntimeCollapsibleUI Create(Action onToggle)`
- `public void SetVisible(bool isVisible)`

## Scripts/Runtime/Ads/Refactor/Base

### `public static class AdPreloadScheduler`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/AdPreloadScheduler.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/AdPreloadScheduler.cs)

> Rải lệnh load của từng format ra nhiều thời điểm thay vì bắn cùng một frame. Mỗi LoadAll là vài lời gọi JNI + tạo WebView/AdLoader trên UI thread và mỗi request trả về lại kéo callback mediation về cùng lúc — dồn mọi format vào một frame ngay sau init là đỉnh tải main thread đúng lúc game còn đang load scene.

- `public static void Schedule(float interval, params Action[] loads)`

### `public class AdUnitConfig`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/AdUnitConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/AdUnitConfig.cs)

- `public bool enableWaterfallFloor`
- `public bool useMultiAdUnitIds`
- `public string defaultIdAndroid_High`
- `public string defaultIdAndroid_Medium`
- `public string defaultIdAndroid_All`
- `public string defaultIdIOS_High`
- `public string defaultIdIOS_Medium`
- `public string defaultIdIOS_All`
- `public BannerSize defaultBannerSize`
- `public BannerFormatType defaultBannerFormat`
- `public CollapsibleBannerPlacement defaultCollapsible`
- `public List<AdPlacementIds> placementsAndroid`
- `public List<AdPlacementIds> placementsIOS`
- `public List<AdUnitIdEntry> multiIdsAndroid`
- `public List<AdUnitIdEntry> multiIdsIOS`
- `public bool HasLegacyData { get; }`
- `public EcpmFloor[] GetActiveFloors()`
- `public List<AdPlacementIds> GetPlacements()`
- `public List<AdPlacementIds> GetPlacements(bool android)`
- `public AdPlacementIds FindPlacement(string where)`
- `public AdUnitIdEntry GetEntry(AdUnitType type, string where)`
- `public AdUnitIdEntry GetEntry(AdUnitType type, string where, EcpmFloor floor)`
- `public string WhereByKey(AdUnitType type, string key)`
- `public List<string> GetAllPlacements()`
- `public List<string> GetAllWhere()`
- `public string ResolveUnitId(AdUnitType type, string where, EcpmFloor floor = EcpmFloor.All)`
- `public AdUnitConfig CloneMigrated()`
- `public bool MigrateLegacyEntries()`

### `public class AdUnitIdEntry`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs)

- `public AdUnitType AdType`
- `public string NameId`
- `public string Id`
- `public int intId`
- `public BannerFormatType BannerFormat`
- `public BannerSize BannerSize`
- `public CollapsibleBannerPlacement CollapsiblePlacement`
- `public EcpmFloor Floor`
- `public bool IsValid()`

### `public enum AdUnitType`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs)

- `Banner, Interstitial, RewardedVideo, AppOpen, NativeAd, NativeOverlay`

### `public abstract class BaseAdFormat : IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/BaseAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/BaseAdFormat.cs)

- `protected readonly AdUnitConfig _config`
- `protected readonly AdUnitType _adType`
- `protected readonly string _networkName`
- `protected const int LoadRetryExponentCap`
- `public event Action<string> OnAdRequested`
- `public event Action<string> OnAdLoaded`
- `public event Action<string, string> OnAdLoadFailed`
- `public event Action<string> OnAdDisplayed`
- `public event Action<string, string> OnAdDisplayFailed`
- `public event Action<string> OnAdClosed`
- `protected BaseAdFormat(AdUnitConfig config, AdUnitType adType, string networkName)`
- `protected void NotifyAdDisplayed(string where)`
- `protected void NotifyAdDisplayFailed(string where, string error)`
- `protected void NotifyAdClosed(string where)`
- `protected void ReleaseSafely(Action destroy, string where)`
- `public virtual void Load(string where = null)`
- `public void LoadByFloor(string where, EcpmFloor floor)`
- `public void LoadAll()`
- `public abstract bool IsAvailable(string where = null)`
- `protected abstract void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `protected void HandleLoadFailed(string unitId, string where, EcpmFloor floor, string error)`
- `protected void HandleLoadSuccess(string unitId, string where)`
- `protected void LogTrace(string phase, string unitId, string where, string extra = null)`
- `protected void MarkShown(string unitId, string where)`
- `protected void TrackRevenue(string adUnitId, string placement, string adFormat, double revenue, string currency = null, string adNetwork = null, string debugAdSource = null)`
- `protected string WhereByKey(string key)`
- `protected EcpmFloor FloorOf(string unitId)`

### `public enum CollapsibleBannerPlacement`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs)

- `None, Top, Bottom`

### `public class DummyAppOpenAd : BaseAdFormat, IAppOpenAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/DummyAppOpenAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/DummyAppOpenAd.cs)

- `public DummyAppOpenAd(AdUnitConfig config, AdUnitType adType, string networkName)`
- `public override void Load(string where = null)`
- `public override bool IsAvailable(string where = null)`
- `public void Show(string where, Action onSuccess, Action onFail)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor epmFloor)`

### `public class DummyNativeFullscreenAd : BaseAdFormat, INativeFullScreenAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/DummyNativeFullscreenAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/DummyNativeFullscreenAd.cs)

- `public override void Load(string where = null)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`
- `public void Hide()`

### `public enum EcpmFloor`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/AdUnitIdEntry.cs)

- `High, Medium, All`

### `public interface IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `event Action<string> OnAdLoaded`
- `event Action<string, string> OnAdLoadFailed`
- `event Action<string> OnAdDisplayed`
- `event Action<string, string> OnAdDisplayFailed`
- `event Action<string> OnAdClosed`
- `void Load(string where = null)`
- `void LoadAll()`
- `bool IsAvailable(string where = null)`

### `public interface IAdNetwork`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `Action<IAdNetwork> OnInitialized { get; set; }`
- `MediationProvider MediationProvider { get; set; }`
- `IInterstitialAd InterstitialAd { get; }`
- `IRewardedAd RewardedAd { get; }`
- `IAppOpenAd AppOpenAd { get; }`
- `IBannerAd BannerAd { get; }`
- `INativeFullScreenAd NativeFullScreenAd { get; }`
- `bool IsInitialized { get; }`
- `void Initialize()`
- `void SetConsent(bool isConsent)`

### `public interface IAppOpenAd : IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `void Show(string where, Action onSuccess, Action onFail)`

### `public interface IBannerAd : IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `void Show(string where)`
- `void Hide(string where)`
- `void Restore(string where)`

### `public interface IInterstitialAd : IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `void Show(string where, Action onSuccess, Action onFail)`

### `public interface INativeFullScreenAd : IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `void Show(string where, Action onSuccess, Action onFail)`
- `void Hide()`

### `public interface INativeOverlayAd : IAdFormat, IDisposable`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs)

- `event Action<string> OnAdClicked`
- `event Action<string> OnAdImpressionRecorded`
- `event Action<string> OnFullScreenOpened`
- `event Action<string> OnFullScreenClosed`
- `void Show(string where, NativeOverlayOptions options, Action onSuccess, Action onFail)`
- `void Hide()`
- `void Destroy(string where)`

### `public interface INativeOverlayNetwork`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs)

- `INativeOverlayAd NativeOverlayAd { get; }`

### `public interface IRewardedAd : IAdFormat`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `void Show(string where, Action onSuccess, Action onFail)`

### `public enum MediationMode`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/MediationMode.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/MediationMode.cs)

> Cách `AdsManager` dùng các mạng quảng cáo đã cài SDK.

- `Waterfall, Single`

### `public static class MediationPriority`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/MediationPriority.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/MediationPriority.cs)

> Thứ tự waterfall giữa các mạng quảng cáo đã cài SDK. Dùng chung cho runtime (`AdsManager`), tab Setup và installer để cả ba luôn thấy cùng một thứ tự.

- `public static List<MediationProvider> GetInstalledProviders()`
- `public static List<MediationProvider> Resolve(IEnumerable<MediationProvider> saved)`
- `public static List<MediationProvider> Resolve(IEnumerable<MediationProvider> saved, MediationMode mode, bool keepAdmobNative = false)`
- `public static List<MediationProvider> Resolve(IEnumerable<MediationProvider> saved, IList<MediationProvider> installed, MediationMode mode, bool keepAdmobNative = false)`

### `public enum MediationProvider`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INetwork.cs)

- `None, Admob, Max, IronSource`

### `public sealed class NativeOverlayOptions`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs)

- `public NativeOverlayTemplate template`
- `public NativeOverlayPosition position`
- `public Color backgroundColor`

### `public enum NativeOverlayPosition`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs)

- `Top, Bottom, TopLeft, TopRight, BottomLeft, BottomRight, Center`

### `public enum NativeOverlayTemplate`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/INativeOverlayAd.cs)

- `Small, Medium`

### `public sealed class RewardedShowGate`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Base/RewardedShowGate.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Base/RewardedShowGate.cs)

> Chốt kết quả của MỘT lần show rewarded: gọi đúng một trong onSuccess / onFail, đúng một lần, bất kể SDK bắn "nhận thưởng" và "đóng ad" theo thứ tự nào. LevelPlay ghi rõ OnAdRewarded và OnAdClosed bất đồng bộ, không đảm bảo thứ tự; MAX và adapter mediation của AdMob cũng có lúc bắn reward SAU close (https://groups.google.com/g/google-admob-ads-sdk/c/ZMgTQfg2YTs — Google không đảm bảo thứ tự). Trước đây kết quả được quyết ngay lúc close: MAX/LevelPlay gọi onFail và nuốt mất reward tới muộn (người chơi xem hết mà thấy toast lỗi), AdMob thì gọi onFail rồi sau đó lại gọi onSuccess (vừa báo lỗi vừa cộng thưởng). Giờ: close mà chưa có reward thì chờ thêm `LateRewardGraceSeconds` rồi mới kết luận. Mọi method phải được gọi trên main thread (đi qua `MainThreadDispatcher`).

- `public const float LateRewardGraceSeconds`
- `public bool IsResolved { get; }`
- `public RewardedShowGate(string where, Action onSuccess, Action onFail, Action onResolved = null)`
- `public RewardedShowGate(string where, Action onSuccess, Action onFail, Action onResolved, Action<float, Action> schedule)`
- `public void MarkEarned()`
- `public void MarkClosed()`
- `public void MarkDisplayFailed()`

## Scripts/Runtime/Ads/Refactor/Ironsource

### `public class IronSourceBannerAd : BaseAdFormat, IBannerAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs)

- `public IronSourceBannerAd(AdUnitConfig config)`
- `public override void Load(string where = null)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where)`
- `public void Hide(string where)`
- `public void Restore(string where)`

### `public class IronSourceInterstitialAd : BaseAdFormat, IInterstitialAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs)

- `public IronSourceInterstitialAd(AdUnitConfig config)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`

### `public class IronSourceNetwork : MonoBehaviour, IAdNetwork`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceNetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceNetwork.cs)

- `[SerializeField] private GameUpAdsConfig configOverride`
- `[SerializeField] private string levelPlayAppKey`
- `[SerializeField] private AdUnitConfig interstitialConfig`
- `[SerializeField] private AdUnitConfig rewardedConfig`
- `[SerializeField] private AdUnitConfig bannerConfig`
- `public Action<IAdNetwork> OnInitialized { get; set; }`
- `public MediationProvider MediationProvider { get; set; }`
- `public bool IsInitialized { get; }`
- `public IInterstitialAd InterstitialAd { get; }`
- `public IRewardedAd RewardedAd { get; }`
- `public IAppOpenAd AppOpenAd { get; }`
- `public IBannerAd BannerAd { get; }`
- `public INativeFullScreenAd NativeFullScreenAd { get; }`
- `public IronSourceAdsSettings Settings { get; }`
- `public void Initialize()`
- `public void SetConsent(bool isConsent)`
- `public IronSourceAdsSettings ExportLegacySettings()`

### `public class IronSourceRewardedAd : BaseAdFormat, IRewardedAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Ironsource/IronsourceAdFormat.cs)

- `public IronSourceRewardedAd(AdUnitConfig config)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where, Action onSuccess, Action onFail)`

## Scripts/Runtime/Ads/Refactor/Max

### `public abstract class MaxAdFormat : BaseAdFormat, IDisposable`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Max/MaxAdFormat.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxAdFormat.cs)

> Phần chung của Interstitial / Rewarded / App Open trên AppLovin MAX. Event của MAX là static và dùng chung cho mọi ad unit, nên lớp con đăng ký MỘT lần trong constructor và tra ngược context theo ad unit id. Trước đây mỗi lần load/show lại += một bộ closure: nhiều placement load cùng lúc là chạm ngưỡng cảnh báo rò subscriber của MAX, và handler rò lại mỗi khi thiếu một callback. Mọi callback chạy trên main thread (`MaxNetwork` bật InvokeEventsOnUnityMainThread trước khi init).

- `protected MaxAdFormat(AdUnitConfig config, AdUnitType adType)`
- `public abstract void Dispose()`
- `protected abstract bool IsUnitReady(string unitId)`
- `protected abstract void LoadUnit(string unitId)`
- `protected abstract void ShowUnit(string unitId, string where)`
- `public override bool IsAvailable(string where = null)`
- `public virtual void Show(string where, Action onSuccess, Action onFail)`
- `protected string FindReadyUnit(string where)`
- `protected void ShowReadyUnit(string unitId, string where, Action onClosed, Action onDisplayFailed)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `protected void HandleLoaded(string unitId, MaxSdkBase.AdInfo info)`
- `protected void HandleLoadFailed(string unitId, MaxSdkBase.ErrorInfo error)`
- `protected void HandleHidden(string unitId, MaxSdkBase.AdInfo info)`
- `protected void HandleDisplayFailed(string unitId, MaxSdkBase.ErrorInfo error, MaxSdkBase.AdInfo info)`
- `protected void TrackMaxRevenue(string unitId, MaxSdkBase.AdInfo info, string adFormat)`

### `public class MaxAppOpenAd : MaxAdFormat, IAppOpenAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Max/MaxAppOpenAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxAppOpenAd.cs)

- `public MaxAppOpenAd(AdUnitConfig config)`
- `public override void Dispose()`
- `protected override bool IsUnitReady(string unitId)`
- `protected override void LoadUnit(string unitId)`
- `protected override void ShowUnit(string unitId, string where)`

### `public class MaxBannerAd : BaseAdFormat, IBannerAd, IDisposable`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Max/MaxBannerAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxBannerAd.cs)

> Banner và MREC của AppLovin MAX (BannerSize.MediumRectangle → MREC, là một API riêng bên MAX). Mỗi ad unit chỉ Create một lần; sau đó MAX tự refresh khi banner đang hiện. Plugin bỏ qua LoadBanner/LoadMRec nếu chưa tắt auto-refresh, nên nạp lại thủ công luôn là StopAutoRefresh → Load, và bật lại khi banner hiện.

- `public MaxBannerAd(AdUnitConfig config, Color backgroundColor)`
- `public void Dispose()`
- `public override void Load(string where = null)`
- `public override bool IsAvailable(string where = null)`
- `protected override void RequestAdInternal(string unitId, string where, EcpmFloor floor)`
- `public void Show(string where)`
- `public void Hide(string where)`
- `public void Restore(string where)`

### `public class MaxInterstitialAd : MaxAdFormat, IInterstitialAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Max/MaxInterstitialAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxInterstitialAd.cs)

- `public MaxInterstitialAd(AdUnitConfig config)`
- `public override void Dispose()`
- `protected override bool IsUnitReady(string unitId)`
- `protected override void LoadUnit(string unitId)`
- `protected override void ShowUnit(string unitId, string where)`

### `public class MaxNetwork : MonoBehaviour, IAdNetwork`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Max/MaxNetwork.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxNetwork.cs)

- `[SerializeField] private GameUpAdsConfig configOverride`
- `[SerializeField] private string sdkKey`
- `[SerializeField] private bool showMediationDebugger`
- `[SerializeField] private AdUnitConfig rewardedConfig`
- `[SerializeField] private AdUnitConfig interstitialConfig`
- `[SerializeField] private AdUnitConfig bannerConfig`
- `[SerializeField] private AdUnitConfig appOpenAdConfig`
- `[SerializeField] private AdUnitConfig nativeAdConfig`
- `public Action<IAdNetwork> OnInitialized { get; set; }`
- `public MediationProvider MediationProvider { get; set; }`
- `public bool IsInitialized { get; }`
- `public IRewardedAd RewardedAd { get; }`
- `public IInterstitialAd InterstitialAd { get; }`
- `public IBannerAd BannerAd { get; }`
- `public IAppOpenAd AppOpenAd { get; }`
- `public INativeFullScreenAd NativeFullScreenAd { get; }`
- `public MaxAdsSettings Settings { get; }`
- `public void Initialize()`
- `public void SetConsent(bool isConsent)`
- `public MaxAdsSettings ExportLegacySettings()`

### `public class MaxRewardedAd : MaxAdFormat, IRewardedAd`

`GameUp.SDK` · [Scripts/Runtime/Ads/Refactor/Max/MaxRewardedAd.cs](Assets/GameUpSDK/Scripts/Runtime/Ads/Refactor/Max/MaxRewardedAd.cs)

- `public MaxRewardedAd(AdUnitConfig config)`
- `public override void Dispose()`
- `public override void Show(string where, Action onSuccess, Action onFail)`
- `protected override bool IsUnitReady(string unitId)`
- `protected override void LoadUnit(string unitId)`
- `protected override void ShowUnit(string unitId, string where)`

## Scripts/Runtime/Analytics

### `public static class AnalyticsEvent`

`GameUp.SDK` · [Scripts/Runtime/Analytics/AnalyticsEvent.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/AnalyticsEvent.cs)

> Event names and parameter names for game analytics: Firebase, AppsFlyer (MMP); GameAnalytics progression (level/wave) map trong `GameUpAnalytics`. Ad-related events are handled elsewhere.

- `public const string EarnVirtualCurrency`
- `public const string SpendVirtualCurrency`
- `public const string StartLoading`
- `public const string CompleteLoading`
- `public const string LevelStart`
- `public const string LevelFail`
- `public const string LevelComplete`
- `public const string ButtonClick`
- `public const string WaveStart`
- `public const string WaveFail`
- `public const string WaveComplete`
- `public const string StartLevel1`
- `public const string CompleteLevel1`
- `public const string InAppPurchase`
- `public const string AfCompleteRegistration`
- `public const string AfLevelAchieved`
- `public const string AfPurchase`
- `public const string AfTutorialCompletion`
- `public const string AfAchievementUnlocked`
- `public const string ParamVirtualCurrencyName`
- `public const string ParamValue`
- `public const string ParamAmount`
- `public const string ParamItemName`
- `public const string ParamCurrency`
- `public const string ParamQuantity`
- `public const string ParamProductId`
- `public const string ParamTransactionId`
- `public const string ParamSource`
- `public const string ParamLevel`
- `public const string ParamIndex`
- `public const string ParamTime`
- `public const string ParamWave`
- `public const string ParamAfLevel`
- `public const string ParamAfScore`
- `public const string ParamAfRegistrationMethod`
- `public const string ParamAfCustomerUserId`
- `public const string ParamAfCurrencyCode`
- `public const string ParamAfQuantity`
- `public const string ParamAfContentId`
- `public const string ParamAfPurchasePrice`
- `public const string ParamAfOrderId`
- `public const string ParamAfSuccess`
- `public const string ParamAfTutorialId`
- `public const string ParamContentId`

### `public static class AppLovinPurchaseTracker`

`GameUp.SDK` · [Scripts/Runtime/Analytics/AppLovinPurchaseTracker.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/AppLovinPurchaseTracker.cs)

> Gửi lượt mua thẳng cho AppLovin (event "iap" của SDK) để tối ưu campaign AppLovin khi project KHÔNG chuyển IAP qua MMP. Tắt mặc định: MMP đã chuyển event mua mà bật thêm ở đây là AppLovin tính đôi doanh thu.

- `public const string EventPurchase`
- `public const string ParamAmount`
- `public const string ParamCurrency`
- `public const string ParamSku`
- `public const string ParamTransactionId`
- `public const string ParamReceiptData`
- `public const string ParamReceiptSignature`
- `public static void Track(double revenue, string currency, string productId, string orderId, string unityReceipt)`
- `public static Dictionary<string, string> BuildParameters(double revenue, string currency, string productId, string orderId, string unityReceipt, bool isAndroid)`

### `public class AppMetricaActivator : MonoSingleton<AppMetricaActivator>`

`GameUp.SDK` · [Scripts/Runtime/Analytics/AppMetricaActivator.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/AppMetricaActivator.cs)

- `[SerializeField] private GameUpSdkConfig configOverride`
- `[SerializeField] private string apiKey`
- `[SerializeField] private bool enableLogs`
- `[SerializeField] private bool enableEventLogging`
- `public static bool EnableEventLogging { get; }`
- `public static bool IsUtilsDebugLogEnabled { get; }`
- `public AppMetricaSettings ExportLegacySettings()`

### `public static class AppMetricaEvent`

`GameUp.SDK` · [Scripts/Runtime/Analytics/AppMetricaEvent.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/AppMetricaEvent.cs)

> Event names và params gửi lên AppMetrica (Product Analytics / IDLE spec).

- `public const string LevelStart`
- `public const string LevelFinish`
- `public const string VideoAdsAvailable`
- `public const string VideoAdsStarted`
- `public const string VideoAdsWatch`
- `public const string AfAdRevenue`
- `public const string AfPurchase`
- `public const string ParamPlacement`
- `public const string ParamAdType`
- `public const string ParamResult`
- `public const string ParamConnection`
- `public const string AdTypeRewarded`
- `public const string AdTypeInterstitial`
- `public const string ResultSuccess`
- `public const string ResultNotAvailable`
- `public const string ResultStart`
- `public const string ResultFailed`
- `public const string ResultWatched`
- `public const string ResultCanceled`
- `public const string ParamAfRevenue`
- `public const string ParamAfCurrency`
- `public const string ParamMonetizationNetwork`
- `public const string ParamAdUnit`

### `public static class AppMetricaUtils`

`GameUp.SDK` · [Scripts/Runtime/Analytics/AppMetricaUtils.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/AppMetricaUtils.cs)

> Gửi custom events / ad revenue / IAP revenue lên AppMetrica. Bật/tắt qua `AppMetricaActivator.EnableEventLogging` (GameUp SDK Setup). Debug xác nhận gửi: bật `AppMetricaActivator.IsUtilsDebugLogEnabled` (SDK debug logs).

- `public static bool IsEventLoggingEnabled { get; }`
- `public static void LogEvent(string eventName, Dictionary<string, string> parameters = null)`
- `public static void LogAdRevenue(AdImpressionData data)`
- `public static void LogPurchaseRevenue(string currencyCode, int quantity, string contentId, string purchasePrice, string orderId, int? level = null)`
- `public static void LogAfPurchaseEvent(Dictionary<string, string> afParams)`
- `public static void SendEventsBuffer()`

### `public static class FacebookSdkBootstrap`

`GameUp.SDK` · [Scripts/Runtime/Analytics/FacebookSdkBootstrap.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/FacebookSdkBootstrap.cs)

> Gá»i FB.Init sá»›m trÃªn Android/iOS Ä‘á»ƒ Facebook SDK báº­t vÃ gá»­i app events (ká»ƒ cáº£ App Launch khi cáº¥u hÃ¬nh Android Ä‘Ãºng: Bundle ID, key hash, class name trÃªn Meta Developer Console; FacebookSettings trong Unity). Auto log app events láº¥y tá»« FacebookSettings (máº·c Ä‘á»‹nh báº­t). Chá»‰ compile khi FACEBOOK_DEPENDENCIES_INSTALLED.

- `public static bool IsInitialized { get; }`
- `public static void TryInitialize()`

### `public enum GaProgressionStatus`

`GameUp.SDK` · [Scripts/Runtime/Analytics/GaProgressionStatus.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/GaProgressionStatus.cs)

> Tráº¡ng thÃ¡i progression gá»­i lÃªn GameAnalytics; giÃ¡ trá»‹ sá»‘ khá»›p GameAnalyticsSDK.GAProgressionStatus (Start=1, Complete=2, Fail=3).

- `Start, Complete, Fail`

### `public static class GameAnalyticsSdkBootstrap`

`GameUp.SDK` · [Scripts/Runtime/Analytics/GameAnalyticsSdkBootstrap.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/GameAnalyticsSdkBootstrap.cs)

> Gá»i GameAnalytics.Initialize() theo bÆ°á»›c 2.5 tÃ i liá»‡u GA Unity â€” SDK khÃ´ng tá»± init trong Awake. DÃ¹ng `RuntimeInitializeLoadType.AfterSceneLoad` Ä‘á»ƒ cháº¡y sau Awake cá»§a GameObject GameAnalytics (náº¿u cÃ³ trong scene). Váº«n cáº§n Resources/GameAnalytics/Settings (game key / secret) vÃ nÃªn cÃ³ má»™t GameObject GameAnalytics (menu Window â†’ GameAnalytics).

- `public static void TryInitialize()`

### `public static class GameUpAnalytics`

`GameUp.SDK` · [Scripts/Runtime/Analytics/GameUpAnalytics.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/GameUpAnalytics.cs)

> Game analytics: Firebase (mặc định — mọi event đều log), MMP (AppsFlyer hoặc Adjust), AppMetrica (tùy chọn — chỉ gửi khi đã cài + bật enableEventLogging, không cài thì bỏ qua), GameAnalytics progression (Start / Complete / Fail) theo GA Unity — Progression events (world main → level → wave). Cần init GameAnalytics + keys trong scene.

- `public static void LogFirebase(string eventName, string paramName = null, string paramValue = null)`
- `public static void LogFirebaseParams(string eventName, Dictionary<string, string> param)`
- `public static void LogVideoAdsAvailable(string adType, string placement, string result, bool hasConnection)`
- `public static void LogVideoAdsStarted(string adType, string placement, string result, bool hasConnection)`
- `public static void LogVideoAdsWatch(string adType, string placement, string result, bool hasConnection)`
- `public static void LogStartLevel1()`
- `public static void LogCompleteLevel1()`
- `public static void LogEarnVirtualCurrency(string virtualCurrencyName, double value, string source)`
- `public static void LogEarnVirtualCurrency(string virtualCurrencyName, string value, string source)`
- `public static void LogSpendVirtualCurrency(string virtualCurrencyName, double value, string source, string itemName = null)`
- `public static void LogSpendVirtualCurrency(string virtualCurrencyName, string value, string source, string itemName = null)`
- `public static void LogStartLoading()`
- `public static void LogCompleteLoading()`
- `public static void LogLevelStart(int level, int index)`
- `public static void LogLevelFail(int level, int index, float timeSeconds)`
- `public static void LogLevelComplete(int level, int index, float timeSeconds, int? score = null)`
- `public static void LogButtonClick(string source)`
- `public static void LogWaveStart(int level, int wave)`
- `public static void LogWaveFail(int level, int wave)`
- `public static void LogWaveComplete(int level, int wave)`
- `public static void LogCompleteRegistration(string registrationMethod)`
- `public static void LogPurchase(string currencyCode, int quantity, string contentId, string purchasePrice, string orderId, string registrationMethod = null, string customerUserId = null, int? level = null, string receipt = null)`
- `public static bool ShouldLogPurchaseRevenueToFirebase(bool isIOS, GameUpSdkConfig config)`
- `public static void SetCustomerUserId(string userId)`
- `public static void LogTutorialCompletion(bool success, string tutorialId = null)`
- `public static void LogAchievementUnlocked(string contentId, int? level = null)`
- `public static void LogAdImpression(AdImpressionData data)`
- `public static bool ShouldLogImpressionToFirebase(AdImpressionData data, bool isAdmobLinkedToFirebase)`

### `public enum MmpProvider`

`GameUp.SDK` · [Scripts/Runtime/Analytics/MmpProvider.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/MmpProvider.cs)

> MMP (mobile measurement partner) lo attribution + ad revenue + event chuyển đổi. AppsFlyer và Adjust giữ vai trò tương đương — mỗi project chọn một bên ở Setup Dependencies.

- `AppsFlyer, Adjust`

### `public sealed class PendingActionQueue`

`GameUp.SDK` · [Scripts/Runtime/Analytics/PendingActionQueue.cs](Assets/GameUpSDK/Scripts/Runtime/Analytics/PendingActionQueue.cs)

> Giữ các lệnh gọi tới một SDK chưa init xong rồi chạy lại đúng thứ tự. Chỉ dùng trên main thread.

- `public int Count { get; }`
- `public PendingActionQueue(int capacity)`
- `public bool TryEnqueue(Action action)`
- `public void Flush()`
- `public void Clear()`

## Scripts/Runtime/AppsFlyerCheck

### `public class AppsFlyerUtils : MonoSingleton<AppsFlyerUtils>`

`GameUp.SDK` · [Scripts/Runtime/AppsFlyerCheck/AppsFlyerUtils.cs](Assets/GameUpSDK/Scripts/Runtime/AppsFlyerCheck/AppsFlyerUtils.cs)

> Gửi event / ad revenue AppsFlyer. SDK được init bởi AppsFlyerObjectScript — devKey / appID lấy từ GameUpSdkConfig.

- `[SerializeField] private GameUpSdkConfig configOverride`
- `protected override void Awake()`
- `public static bool ShouldSkipManualPurchaseRevenueEvent()`
- `public static void SetCustomerUserId(string userId)`
- `public static void LogAdRevenue(object adRevenueData, Dictionary<string, string> additionalParameters = null)`
- `public static void LogAdRevenue(string monetizationNetwork, int mediationNetwork, double eventRevenue, string revenueCurrency, Dictionary<string, string> additionalParameters = null)`
- `public static void LogEvents(string eventName, Dictionary<string, string> eventValues = null)`

## Scripts/Runtime/Config

### `public enum AdContentRating`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

> Bản sao của MaxAdContentRating để config vẫn compile khi chưa cài AdMob.

- `Unspecified, G, PG, T, MA`

### `public class AdPlacementIds`

`GameUp.SDK` · [Scripts/Runtime/Config/AdPlacementIds.cs](Assets/GameUpSDK/Scripts/Runtime/Config/AdPlacementIds.cs)

> Một placement ("where") kèm toàn bộ ID theo từng tầng eCPM. Đây là đơn vị dữ liệu duy nhất mà cả Inspector lẫn runtime dùng chung: UI không cần gom/tách list phẳng nữa, nên không còn nguy cơ lệch nhóm.

- `public string where`
- `public string idHigh`
- `public string idMedium`
- `public string idAll`
- `public BannerFormatType bannerFormat`
- `public BannerSize bannerSize`
- `public CollapsibleBannerPlacement collapsible`
- `public string GetId(EcpmFloor floor)`
- `public void SetId(EcpmFloor floor, string value)`
- `public bool HasId(EcpmFloor floor)`
- `public bool HasAnyId()`
- `public bool Matches(string placementName)`

### `public class AdUnitConfigSet`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

> Bộ 5 config cho 1 mediation network.

- `public AdUnitConfig banner`
- `public AdUnitConfig interstitial`
- `public AdUnitConfig rewarded`
- `public AdUnitConfig appOpen`
- `public AdUnitConfig nativeAd`
- `public AdUnitConfig nativeOverlay`
- `public AdUnitConfig Get(AdUnitType type)`
- `public IEnumerable<AdUnitConfig> All()`
- `public bool MigrateLegacyEntries()`

### `public class AdjustEventToken`

`GameUp.SDK` · [Scripts/Runtime/Config/AdjustEventToken.cs](Assets/GameUpSDK/Scripts/Runtime/Config/AdjustEventToken.cs)

> Adjust không nhận tên event tự do như AppsFlyer — mỗi event phải có token 6 ký tự tạo trên dashboard. Bảng này map tên event GameUp (vd af_level_achieved) sang token tương ứng.

- `public string eventName`
- `public string token`

### `public class AdjustSettings`

`GameUp.SDK` · [Scripts/Runtime/Config/AdjustSettings.cs](Assets/GameUpSDK/Scripts/Runtime/Config/AdjustSettings.cs)

- `public string appTokenAndroid`
- `public string appTokenIOS`
- `public bool sandbox`
- `public bool verboseLog`
- `public bool sendInBackground`
- `public bool costDataInAttribution`
- `public int attConsentWaitingInterval`
- `public List<AdjustEventToken> eventTokens`
- `public string GetAppToken(bool isIOS)`
- `public bool TryGetEventToken(string eventName, out string token)`

### `public class AdmobAdsSettings`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

- `public string appIdAndroid`
- `public string appIdIOS`
- `public List<string> testDevices`
- `public bool showMediationInspector`
- `public ChildDirectedTreatment tagForChildDirectedTreatment`
- `public UnderAgeOfConsent tagForUnderAgeOfConsent`
- `public AdContentRating maxAdContentRating`
- `public bool umpDebugForceEea`
- `public List<string> umpTestDeviceHashedIds`
- `public float preloadStaggerSeconds`
- `public AdUnitConfigSet units`
- `public NativeOverlayOptions nativeOverlayOptions`

### `public class AppMetricaSettings`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpSdkConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpSdkConfig.cs)

- `public string apiKey`
- `public bool enableLogs`
- `public bool enableEventLogging`

### `public class AppsFlyerSettings`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpSdkConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpSdkConfig.cs)

- `public string devKey`
- `public string appIdIOS`
- `public bool isDebug`
- `public bool getConversionData`

### `public enum ChildDirectedTreatment`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

> Bản sao của enum GoogleMobileAds để config vẫn compile khi chưa cài AdMob.

- `Unspecified, False, True`

### `public class GameUpAdsConfig : ScriptableObject`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

> Nguồn sự thật duy nhất cho toàn bộ ID & thông số quảng cáo của dự án. Asset nằm trong project (Resources), KHÔNG nằm trong package, nên project nào cài SDK qua UPM cũng chỉ cần mở GameUp/SDK/Setup, điền ID rồi Save là chạy.

- `public const string ResourceFolder`
- `public const string AssetName`
- `public const string ResourcePath`
- `public MediationMode mediationMode`
- `public bool keepAdmobNative`
- `public List<MediationProvider> mediationPriority`
- `public int nativeCtaClickRate`
- `public bool appOpenOnColdStart`
- `public AdmobAdsSettings admob`
- `public MaxAdsSettings max`
- `public IronSourceAdsSettings ironSource`
- `public static GameUpAdsConfig Instance { get; }`
- `public bool IsAdmobNativeOnly(IList<MediationProvider> installed)`
- `public AdUnitConfigSet GetActiveAdmobUnits(IList<MediationProvider> installed)`
- `public static GameUpAdsConfig Resolve(GameUpAdsConfig overrideAsset)`
- `public static void ClearCache()`
- `public bool MigrateLegacyEntries()`

### `public class GameUpSdkConfig : ScriptableObject`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpSdkConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpSdkConfig.cs)

> Cấu hình analytics + Remote Config của project. Cùng với `GameUpAdsConfig`, đây là toàn bộ dữ liệu trước kia nằm rải rác trong các prefab của package.

- `public const string AssetName`
- `public const string ResourcePath`
- `public string trackingUsageDescription`
- `public AppsFlyerSettings appsFlyer`
- `public AdjustSettings adjust`
- `public AppMetricaSettings appMetrica`
- `public bool isAdmobLinkedToFirebase`
- `public bool logIapRevenueToFirebaseIOS`
- `public bool logIapRevenueToFirebaseAndroid`
- `public RemoteConfigDefaults remoteConfig`
- `public static GameUpSdkConfig Instance { get; }`
- `public static GameUpSdkConfig Resolve(GameUpSdkConfig overrideAsset)`
- `public static void ClearCache()`

### `public class IronSourceAdsSettings`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

- `public string appKey`
- `public AdUnitConfigSet units`

### `public class MaxAdsSettings`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

- `public string sdkKey`
- `public bool showMediationDebugger`
- `public bool verboseLogging`
- `public List<string> testDevices`
- `public float preloadStaggerSeconds`
- `public Color bannerBackgroundColor`
- `public bool trackPurchasesToAppLovin`
- `public AdUnitConfigSet units`

### `public class RemoteConfigDefaults`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpSdkConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpSdkConfig.cs)

> Giá trị mặc định cho Firebase Remote Config (dùng cho SetDefaults và khi fetch lỗi). Tên field khớp key trên Firebase Console — `FirebaseRemoteConfigUtils` copy sang field cùng tên của mình lúc Awake, rồi Remote Config ghi đè sau khi fetch.

- `public int inter_capping_time`
- `public int inter_start_level`
- `public bool enable_rate_app`
- `public int level_start_show_rate_app`
- `public bool no_internet_popup_enable`
- `public bool enable_banner`
- `public float native_cta_click_rate`
- `public ScriptableObject extraData`

### `public enum UnderAgeOfConsent`

`GameUp.SDK` · [Scripts/Runtime/Config/GameUpAdsConfig.cs](Assets/GameUpSDK/Scripts/Runtime/Config/GameUpAdsConfig.cs)

> Bản sao của enum GoogleMobileAds để config vẫn compile khi chưa cài AdMob.

- `Unspecified, False, True`

## Scripts/Runtime/Firebase

### `public class FirebaseRemoteConfigUtils : MonoSingleton<FirebaseRemoteConfigUtils>`

`GameUp.SDK` · [Scripts/Runtime/Firebase/FirebaseRemoteConfigUtils.cs](Assets/GameUpSDK/Scripts/Runtime/Firebase/FirebaseRemoteConfigUtils.cs)

> Firebase Remote Config: tÃªn biáº¿n trÃ¹ng vá»›i key trÃªn Remote Ä‘á»ƒ tá»± Ä‘á»™ng map (reflection). Number â†’ int, Boolean â†’ bool.

- `public int inter_capping_time`
- `public int inter_start_level`
- `public bool enable_rate_app`
- `public int level_start_show_rate_app`
- `public bool no_internet_popup_enable`
- `public bool enable_banner`
- `public float native_cta_click_rate`
- `protected ScriptableObject remoteConfigExtraData`
- `[SerializeField] private GameUpSdkConfig configOverride`
- `public Action<bool> OnFetchCompleted`
- `public bool IsRemoteConfigReady { get; }`
- `protected override void Awake()`
- `public RemoteConfigDefaults ExportLegacyDefaults()`
- `protected void ApplyDefaultValues()`
- `protected virtual Dictionary<string, object> GetDefaultValues()`
- `protected virtual IEnumerable<object> GetRemoteConfigTargets()`
- `protected virtual bool ShouldIncludeFieldAsDefault(FieldInfo field)`
- `protected virtual Dictionary<string, object> BuildDefaultsFromTargets()`
- `protected void BindingFieldsFromDefaults(KeyValuePair<string, object> kv, object o)`
- `protected void UpdateKeysFromRemote()`
- `protected void BindingFields(string key, object o)`
- `public void FetchAndActivate(Action<bool> onDone = null)`

### `public class FirebaseUtils : MonoSingleton<FirebaseUtils>`

`GameUp.SDK` · [Scripts/Runtime/Firebase/FirebaseUtils.cs](Assets/GameUpSDK/Scripts/Runtime/Firebase/FirebaseUtils.cs)

- `public Action<bool> onInitialized`
- `public bool IsInitialized { get; }`
- `protected override void Awake()`
- `public static void RunWhenReady(Action action)`
- `public static void LogEventsAPI(string eventId, Dictionary<object, object> param = null)`
- `public static void LogEvent(string eventName, string paramName, string paramValue)`
- `public static void LogEvent(string eventName, Parameter[] parameters)`
- `public void LogError(string error)`
- `public void LogException(Exception e)`

### `public class RemoteExtraData : ScriptableObject`

`GameUp.SDK` · [Scripts/Runtime/Firebase/RemoteExtraData.cs](Assets/GameUpSDK/Scripts/Runtime/Firebase/RemoteExtraData.cs)

- `public int wave_start_show_inters`

