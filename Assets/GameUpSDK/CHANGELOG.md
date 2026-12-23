# Changelog

Tất cả thay đổi đáng chú ý của **GameUp SDK** (`com.ohze.gameup.sdk`) được ghi ở đây.

Định dạng theo [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- **Chỉ dùng một mạng quảng cáo** (`GameUpAdsConfig.mediationMode`, tab `Cài đặt chung & Thứ tự ưu tiên`): `Waterfall` (mặc định, như cũ) dùng mọi mạng đã cài theo thứ tự ưu tiên và mạng nào cũng tự tải sẵn ad; `Single` chỉ init, tải và hiện ad ở mạng được chọn, mạng khác không init nên không gửi request — tránh cùng một format bị request ở cả MAX lẫn AdMob. AdMob vẫn giữ trong project để hiện CMP/GDPR (UMP không cần init mạng AdMob). Tab Setup cảnh báo format chỉ có ID ở mạng bị tắt (vd. native AdMob khi chọn MAX). Asset cũ không có field này được đọc là `Waterfall`, nên game đang chạy không đổi hành vi.
  - **Giữ AdMob cho native** (`keepAdmobNative`, ô "Giữ AdMob cho quảng cáo native"): dùng cho game chỉ chạy MAX nhưng vẫn cần native. AdMob init nhưng chỉ tải Native Ad và Native Overlay; ID inter, rewarded, banner (gồm collapsible native banner) và App Open của AdMob bị bỏ qua dù còn điền. Không bật mà chọn chỉ MAX thì `ShowNativeAd` gọi `onFail` ngay.
  - Chọn **chỉ MAX** thì adapter mediation của AdMob không bao giờ chạy: tab Setup và tab AdMob Adapters có nút gỡ toàn bộ adapter (giữ plugin Google Mobile Ads), "Cài tất cả" và cảnh báo "thiếu adapter bắt buộc" bỏ qua chúng, và kiểm tra lúc build cảnh báo nếu còn sót. Tiết kiệm đáng kể chỉ ở mạng mà MAX không dùng (IronSource ~2,6 MB, DT Exchange ~2,3 MB file `.aar`); mạng có ở cả hai bên (Unity Ads, Liftoff, Meta, Mintegral, Pangle) chỉ bớt adapter vài chục KB vì SDK của mạng vẫn nằm trong build cho MAX.
- **Cài MAX một nút**: `GameUp → SDK → Cài AppLovin MAX + adapter mặc định` (hoặc nút trong tab MAX Mediation) cài plugin rồi tự cài 9 adapter mặc định khớp native SDK với AdMob. "Cài tất cả" ở tab Dependencies khi tick MAX cũng tự cài đủ bộ này.
- Bản test quảng cáo: tự ký bằng key debug khi chưa nhập mật khẩu keystore, in GAID của máy ra log, cảnh báo khi MAX chưa khai Test Devices (MAX không có ID mẫu nên sẽ ra quảng cáo thật).
- **Cập nhật SDK quảng cáo bằng một nút** (`GameUp → SDK → Update Ad SDKs (AdMob + MAX + adapters)`): tải đủ Google Mobile Ads, plugin MAX và mọi adapter đang có theo đúng cặp phiên bản tương thích rồi mới import; tải thiếu file nào thì không đổi gì trong project. Dọn luôn file cũ mà bản mới đổi tên. Bản GMA mới hơn nhưng chưa dùng được thì hiện kèm lý do.
- **Bản test quảng cáo** (`GameUp → SDK → Bản test quảng cáo`): build APK chỉ có SDK + `AdsExample` với ID mẫu của Google, IL2CPP + ARM64 như bản phát hành; build xong trả lại nguyên config và setting của project.
- **AppLovin — gửi thẳng event IAP** (`MaxAdsSettings.trackPurchasesToAppLovin`, mặc định tắt): chỉ bật khi MMP chưa gửi purchase cho AppLovin, bật cả hai sẽ đếm đôi. `GameUpAnalytics.LogPurchase` có thêm tham số tuỳ chọn `receipt`.
- **Doanh thu IAP lên Firebase**: `GameUpAnalytics.LogPurchase` gửi thêm `in_app_purchase` với `value` dạng số + `currency`, `quantity`, `product_id`, `transaction_id` (trước chỉ có `af_purchase` toàn chuỗi, Firebase không tính ra doanh thu). Mặc định chỉ iOS (Unity IAP v5 dùng StoreKit 2, Firebase không tự thu); Android để Google tự log qua liên kết Google Play. Đổi ở tab Firebase RC (`logIapRevenueToFirebaseIOS` / `logIapRevenueToFirebaseAndroid`).
- **Log quảng cáo đủ funnel cho mọi mạng, gồm MAX**: `ad_inter_start_load`, `ad_rewarded_start_load` (có hằng nhưng chưa từng gửi), bộ `ad_app_open_start_load / complete_load / load_fail`, `ads_show_success` cho interstitial / rewarded / native fullscreen, `ads_show_fail` cho native fullscreen, và tham số `mediation` (`admob` / `max` / `levelplay`) ở event load, `ads_available`, `ads_show_success`, `ads_show_fail`.
- Tab MAX / AdMob: công tắc App Open lúc cold start và hướng dẫn gọi `ShowAppOpenAds` ngay dưới App Open Configuration.
- **Kiểm tra dự án** (`GameUpProjectHealthCheck`) ở `GameUp → SDK → Setup` và trước mỗi build (chỉ cảnh báo): SDK prefab không ở scene đầu / có nhiều bản, thiếu hoặc nhầm `google-services.json` / `GoogleService-Info.plist`, AdMob App ID trống hay dán nhầm ad unit, còn ID test, thiếu App Key LevelPlay / API Key AppMetrica, thiếu Gradle template, `.aar` cũ, Advertisement Legacy trùng Unity Ads — cùng các cảnh báo MMP và MAX đã có.
- `GameUpSdkConfig.isAdmobLinkedToFirebase` (tab Firebase RC): bật khi AdMob đã liên kết Firebase để SDK ngừng log tay `ad_impression` của AdMob, tránh đếm đôi với event Google tự log. Mặc định tắt = giữ hành vi cũ.
- **AppLovin MAX — tab `MAX Mediation`** trong `GameUp → SDK → Setup Dependencies`: cài / đồng bộ / gỡ bộ adapter mặc định (AdMob, BIGO Ads, InMobi, Liftoff Monetize, Meta, Mintegral, Moloco, Pangle, Unity Ads) qua UPM registry của AppLovin. Tự chọn bản khớp native SDK mà AdMob đang ghim (Google, Liftoff, Unity Ads…) và bỏ các bản iOS không còn CocoaPods khi plugin MAX < 9. Có nút cập nhật plugin và nhắc ở tab Dependencies khi thiếu adapter.
- **AppLovin MAX — kiểm tra lúc build** (`GameUpMaxBuildCheck`, chỉ cảnh báo): thiếu SDK Key / ad unit / adapter mặc định, có adapter Google mà thiếu AdMob App ID, Mediation Debugger hoặc verbose log còn bật ở release, consent flow của MAX chạy chồng với UMP.
- `MaxAdsSettings`: `testDevices`, `verboseLogging`, `preloadStaggerSeconds`, `bannerBackgroundColor`. SDK Key và AdMob App ID tự chép sang `AppLovinSettings` khi Save và trước khi build.
- MAX hỗ trợ MREC: `BannerSize.MediumRectangle` dùng API MREC (trước đây tạo nhầm banner thường).
- **AdsExample làm lại UI test**: bảng thu gọn / nửa / toàn màn hình, từng mục gập mở, co giãn theo màn hình + safe area, trạng thái ad theo từng mediation, đổi mediation ưu tiên, nhật ký và danh sách mạng đã phục vụ impression. `AdImpressionData.DebugAdSource` (chỉ có khi bật `AdsEvent.CaptureAdSource`) cho biết ad source thật trong AdMob mediation; không gửi lên analytics / MMP.
- **2.1.0 — Adjust làm MMP thay thế tương đương AppsFlyer.** `GameUp → SDK → Setup Dependencies` bước 1 có thêm lựa chọn **MMP (Attribution)** = AppsFlyer | Adjust (lưu bằng define `GAMEUP_MMP_APPSFLYER` / `GAMEUP_MMP_ADJUST`, mặc định AppsFlyer nên project cũ không đổi); "Cài tất cả" chỉ cài MMP đã chọn. Adjust SDK 5.8.0 tải từ GitHub release chính thức, define `ADJUST_DEPENDENCIES_INSTALLED` tự sync. Installer cảnh báo khi MMP không dùng vẫn còn trong project, kèm nút gỡ ngay tại chỗ.
  - Runtime `AdjustAnalyticsUtils`: tự init từ `GameUpSdkConfig.adjust` lúc load scene đầu (không cần prefab Adjust); `GameUpAnalytics` gửi event MMP (level, purchase kèm doanh thu + dedup theo order id, tutorial, achievement, registration, ads), ad revenue với source theo mạng đã phục vụ impression (`admob_sdk` / `applovin_max_sdk` / `ironsource_sdk` — đúng cả khi chạy nhiều mediation cùng lúc) và customer user id cho MMP đang chọn (gọi trước khi Adjust init xong vẫn được áp dụng). Lúc chạy chỉ MMP đã chọn hoạt động: chọn Adjust thì `AppsFlyerUtils` tắt `AppsFlyerObject` còn sót trong prefab/scene trước `Start()` (AppsFlyer không init) và mọi lệnh AppsFlyer thành no-op, kể cả khi package AppsFlyer còn trong project; chọn AppsFlyer thì `AdjustAnalyticsUtils` không init.
  - Adjust cần event token: tab **Adjust** trong `GameUp → SDK → Setup` có App Token Android/iOS, Sandbox/Production, log, ATT waiting, và bảng `eventTokens` (nút điền sẵn các event GameUp). Event chưa có token bị bỏ qua (log Warning một lần mỗi event). App Token iOS không còn fallback sang token Android — app iOS/Android trên Adjust là hai app riêng, dùng chung sẽ ghi install iOS vào app Android.
- **Kiểm tra cấu hình MMP lúc build** (`GameUpMmpBuildCheck`, chỉ cảnh báo, không chặn build): thiếu Adjust App Token / AppsFlyer Dev Key / App ID iOS, Adjust Sandbox hoặc log debug còn bật trong build release, event Adjust chưa có token, MMP đang chọn chưa cài, hoặc MMP không dùng vẫn còn trong project.
- `AdImpressionData.Currency` — mã tiền tệ của doanh thu ad (để trống = USD).
- **2.1.0 — Tự đồng bộ `.gitignore` của project** (`GameUpGitignoreSync`). Mỗi lần mở Editor: project chưa có `.gitignore` thì tạo từ bản mẫu `Editor/GameUpGitignoreTemplate.txt`; đã có thì chỉ bổ sung luật còn thiếu vào khối `# >>> GameUp SDK … # <<< GameUp SDK` ở cuối file — không sửa/xoá dòng nào của dev, chạy lại không đổi gì, dev tự thêm đủ luật thì khối tự biến mất. Menu `GameUp → SDK → .gitignore` có **Đồng bộ ngay** và công tắc **Tự đồng bộ khi mở project** (lưu theo máy). Luật mới cho mọi project thì sửa bản mẫu trong SDK, không sửa `.gitignore` của template.

### Changed

- **Google Mobile Ads 10.7.0 → 11.5.0** (Android 25.4.0, iOS 13.9, UMP 4.0.0 / 3.1.0). Chưa lên 11.6+ vì bản đó tự thêm một External Dependency Manager thứ hai vào project, và adapter đi kèm 11.7.0 đã bỏ CocoaPods nên iOS sẽ mất mạng quảng cáo.
- **`ad_impression` trên Firebase: `ad_format` giờ là định dạng thật** (`banner`, `mrec`, `interstitial`, `rewarded`, `app_open`, `native`); trước đây trường này chứa tên placement. Placement chuyển sang tham số riêng `placement`. AppsFlyer `ad_type` và AppMetrica cũng dùng tên chuẩn hoá, không còn hậu tố tầng (`Interstitial_High`). Báo cáo / audience đang lọc theo giá trị cũ cần sửa lại.
- LevelPlay: placement của ad revenue là tham số `ShowAd` thay cho tên line item trên dashboard.
- AppsFlyer do SDK tự tạo: gửi chuỗi TCF (DMA) và trên iOS chờ user trả lời ATT tối đa 60 giây trước khi gửi install đầu tiên. Project còn AppsFlyerObject riêng trong scene không đổi.
- **AppLovin MAX: installer cài plugin 8.7.1** (native 13.7.1), trước là 8.6.3. Chưa lên 9.x vì bản đó bỏ CocoaPods, không dùng chung được với Google Mobile Ads / LevelPlay trên iOS.
- **MAX: không gọi `SetHasUserConsent` khi project có AdMob (UMP)** — MAX và adapter đọc chuỗi TCF. Cờ cũ gộp cả ATT nên báo "đã đồng ý" cho user EEA từ chối cá nhân hoá.
- MAX: placement của ad revenue là `where` của game thay cho `NetworkPlacement` (ID nội bộ của ad network). Báo cáo theo placement sẽ đổi tên từ bản này.
- MAX: banner có nền đen mặc định theo yêu cầu của SDK; alpha = 0 để tắt.
- **2.1.0 — Setup Dependencies: chọn tổ hợp mạng quảng cáo thay cho một "Primary Mediation".** Bước 1 giờ là danh sách tick AdMob / AppLovin MAX / LevelPlay — một, hai hay cả ba mạng — cộng MMP AppsFlyer | Adjust. Mặc định **AdMob + AppsFlyer**. "Cài tất cả" cài đúng các mạng đã tick (AdMob kèm 2 adapter bắt buộc). Mạng đã cài hiện "ĐÃ CÀI" kèm nút **Gỡ**; khi có từ 2 mạng trở lên, bước 1 hiện thứ tự ưu tiên hiện tại và nút **Chỉnh thứ tự ưu tiên…** mở thẳng tab tương ứng trong `GameUp → SDK → Setup`. Lựa chọn lưu ở EditorPrefs theo project nên tick/bỏ tick không làm Unity compile lại.
  - Define `GAMEUP_PRIMARY_MEDIATION_*` không còn được set (hằng trong `GUDefinetion` đánh dấu `[Obsolete]`). Project cũ: lựa chọn ban đầu lấy theo define này, và nút "Dọn define cũ" gỡ được nó. Runtime chưa từng phụ thuộc define này.
- **Thứ tự waterfall tự khớp với SDK đang cài** (`MediationPriority`, dùng chung cho `AdsManager`, tab Setup và installer). Trước đây danh sách chỉ đồng bộ khi mở tab Setup, nên cài thêm MAX/LevelPlay mà chưa mở tab thì lúc chạy mạng đó không bao giờ được dùng; tab cũng luôn hiện AdMob kể cả khi chưa cài. Nay mạng mới cài tự nối vào cuối, mạng đã gỡ tự bị bỏ.

- **`SDK.prefab` không còn nhúng `AppsFlyerObject`.** `AppsFlyerUtils.Awake` tự tạo GameObject `AppsFlyerObject` (con của SDK root) khi scene chưa có, nên project chọn Adjust và đã gỡ AppsFlyer không bị missing script trong prefab. Project cũ còn `AppsFlyerObject` trong SDK prefab/scene vẫn chạy như trước (dùng lại object có sẵn). Thiếu Dev Key thì log Warning lúc chạy.

- **BREAKING — 2.0.0 yêu cầu Unity 6 (`"unity": "6000.0"`) và GameUp Core ≥ 0.7.0.** Không đổi API; `com.unity.services.core` 1.12.0 → 1.18.0 theo bản Unity 6 đã resolve và chạy thật trên template. Project còn ở 2022.3 hãy ghim Git URL về commit trước bản này. GameUp IAP lên 2.0.0 cùng lý do (Unity 6, cần Core ≥ 0.7.0 + SDK ≥ 2.0.0; `com.unity.purchasing` giữ 5.2.1).

- **`package.json` 1.4.1 — chỉ metadata, không đổi code.** Mô tả liệt kê đủ tính năng hiện có (AppLovin MAX, AppMetrica, Native Ads, Remote Config, consent ATT/GDPR) thay vì bản cũ chỉ nhắc LevelPlay/AdMob; thêm keyword `applovin-max`, `appmetrica`, `remote-config`. Kết hợp GameUp Core ≥ 0.6.0, Claude Code đọc được API SDK kể cả khi cài qua Git UPM: `.claude/gameup-sdk/API_INDEX.md`, skill `gameup-sdk-api`, lệnh `/gu-sdk`.

### Fixed

- **`AdCappingManager` sinh rác bộ nhớ mỗi frame**: `Update` tạo một `List` mới để duyệt key của bộ đếm capping ở mọi frame suốt phiên chơi (~76 B/frame, gây GC định kỳ trong gameplay). Nay dùng lại một list đệm; `ResetCapping` đặt thẳng theo key thay vì chép cả danh sách. Hành vi capping không đổi.
- **Bật "Giữ AdMob cho quảng cáo native" thì `ShowBanner` / `HideBanner` văng `ArgumentNullException`**: AdMob lúc đó không có ID banner (null) mà vẫn bị hỏi trạng thái. Cùng lỗi này làm bảng `AdsExample` không hiện trạng thái native.
- **Mất quảng cáo khi đổi scene lúc ads đang chờ tải**: `TimerHelper` bị huỷ cùng scene nên các lệnh hẹn giờ đang chờ mất theo — preload rải chậm sau init (rewarded, banner), load lại sau khi no-fill, và chờ reward tới muộn (người chơi không nhận được cả `onSuccess` lẫn `onFail`). Hay gặp khi scene loading chuyển đi ngay sau khi ads init. Giờ `TimerHelper` sống xuyên scene.
- Installer nhận sai thư mục adapter AdMob của **Meta** (`Mediation/Meta` → `Mediation/MetaAudienceNetwork`) và **i-mobile** (`iMobile` → `IMobile`): trước đây luôn coi là chưa cài nên không cập nhật, không dọn bản cũ và "Gỡ adapter AdMob" bỏ sót.
- **Native ad không còn ép bấm nhầm mặc định**: `nativeCtaClickRate` và `native_cta_click_rate` mặc định 0 (trước 30%; code native Android/iOS là 100% cho tới khi nhận config). Project cũ đã lưu giá trị trong asset và key trên Firebase console phải tự đưa về 0; Setup báo lỗi khi giá trị lớn hơn 0.
- Bản test quảng cáo không còn để lại App ID mẫu của Google trong `GoogleMobileAdsPlugin.androidlib/AndroidManifest.xml`, build id Crashlytics và các file `mainTemplate.gradle.backupN`; thư mục `TestBuild` tự bỏ qua khỏi git. Build được cả khi đang mở scene Untitled.
- MAX: SDK key trống/sai không còn bị log là "Initialized" — báo lỗi rõ khi server AppLovin chưa trả cấu hình.
- **Build Android / iOS hỏng khi project có cả GameAnalytics và MAX** (`CS0246: MaxSdkBase`): `GameAnalyticsSDK.asmdef` do installer sinh ra thiếu tham chiếu MAX / LevelPlay. Asmdef cũ được tự nâng cấp khi mở project.
- **Build Android hỏng trên Unity 6.3 khi có AppsFlyer** (`Namespace 'com.appsflyer' is used in multiple modules`): SDK tự thêm `android.uniquePackageNames=false` vào Gradle project lúc build.
- Kiểm tra dự án báo lỗi khi `AndroidManifest.xml` có `android:debuggable="true"` (Adjust tự tạo file này từ bản mẫu của họ khi project chưa có).
- **Firebase init lỗi (thiếu / sai `google-services.json`) làm mất quảng cáo cả phiên**: event `start_load` ném lỗi trước khi request được gửi và cờ đang-load bị kẹt. Nay Firebase hỏng chỉ mất log Firebase; lỗi trong listener không còn chặn load / show.
- AdMob: một adapter treo làm mọi quảng cáo AdMob phải đợi tới 30 giây; nay tối đa 10 giây. Gọi init lại khi đang init không còn tạo hai bộ format.
- **AdMob: doanh thu ghi sai placement.** Ad preload bằng `default` rồi hiện ở `end_level` vẫn bị ghi là `default` trong `ad_impression` / MMP; nay ghi theo nơi hiển thị, giống MAX và LevelPlay.
- Tự đồng bộ define ngừng chạy sau lần compile đầu tiên cho tới khi mở lại Unity.
- **`video_ads_available` và `video_ads_started` chưa từng được gửi** (Firebase + AppMetrica): không nơi nào mở phiên show nên cả hai luôn bị bỏ, chỉ có `video_ads_watch`. Tham số `connection` giờ là trạng thái mạng thật thay vì luôn `true`.
- `LogPurchase`: một SDK ném lỗi không còn làm các SDK sau mất log IAP; mã tiền tệ luôn viết hoa; giá không phải số thì có cảnh báo.
- GameUp IAP: lượt mua được duyệt ở phiên sau (tiền mặt, Ask to Buy, app bị tắt giữa chừng) giờ có log doanh thu, đúng một lần; doanh thu log trước callback nên lỗi trong code game không làm mất.
- **iOS: doanh thu native banner / native fullscreen thấp hơn thực tế 1.000.000 lần.** `GADAdValue.value` đã là đơn vị tiền tệ nhưng bị quy đổi như micros. Sau khi cập nhật, doanh thu native iOS trên dashboard sẽ tăng vọt — đó là số đúng.
- **Native (Android + iOS): mất mã tiền tệ**, tài khoản AdMob không dùng USD bị ghi nhầm thành USD.
- **AppMetrica đếm đôi doanh thu MAX / LevelPlay**: plugin AppMetrica tự thu, SDK lại gửi tay lần nữa. Nay bỏ phần gửi tay khi module tự thu đang bật.
- Impression và event phát sinh trước khi Firebase init xong bị bỏ im lặng; nay giữ lại (tối đa 500) và gửi khi init xong.
- LevelPlay: gọi init lại khi đang init làm nhân đôi ad revenue; ILRD đăng ký trước init đúng yêu cầu SDK; init lỗi (mở app lúc mất mạng) tự thử lại 5 lần thay vì bỏ cả phiên.
- Một SDK analytics hoặc listener của game ném lỗi không còn làm các nơi nhận còn lại mất impression. Revenue -1 / NaN bị chặn cho mọi mediation.
- **AdMob `ShowNativeAd` không bao giờ gọi `onSuccess`** — nay gọi khi ad đóng, giống interstitial. Gọi show lúc đang có native full-screen hiển thị thì nhận `onFail` (trước đây không callback nào chạy). iOS: `HideNativeAd` nay báo đóng ad về Unity như Android, và show chồng bị chặn.
- **MAX init hai lần** khi `RetryInitializeAfterConsent` chạy lúc MAX đang init → hai bộ format, revenue gửi đôi. Handler nay được gỡ khi destroy.
- **MAX revenue -1** (không xác định) không còn bị gửi lên analytics / MMP.
- MAX: event chạy trên main thread; mỗi format đăng ký event một lần thay vì thêm closure mỗi lần load/show; ad kế tiếp được load trước khi gọi callback của game; format được nạp giãn cách sau init, App Open trước.
- MAX banner: chỉ Create một lần, tắt auto-refresh khi ẩn, `ShowBanner` rồi `HideBanner` trong cùng frame không còn để banner hiện.
- **Mọi mạng — banner chồng nhau sau fullscreen ad** khi chạy từ hai mediation: chỉ khôi phục banner của mạng đang hiện.
- **Mọi mạng — banner không hiện khi nhiều placement dùng chung ad unit** (vd tắt Multi IDs, preload báo `default` còn game gọi `ShowBanner("main")`).
- **Crash NPE native full-screen (Android)** — `UnityNativeFullScreen.java` `renderFullScreenAd` gọi `NativeAd.getHeadline()` trên null khi `showAd` bị gọi 2 lần liền: bước kiểm tra chạy ở thread Unity còn `remove` chạy ở UI thread. Giờ kiểm tra + lấy ad cùng trên UI thread, map đổi sang `ConcurrentHashMap`, bỏ qua khi đang có ad hiển thị hoặc activity đã destroy, render lỗi thì log + đóng (luôn bắn `onAdClosed`, không crash game). `hideAd` luôn reset view kể cả khi render dở. `FullScreenNativeAdManager` (Android) chặn gọi show chồng trước khi xuống Java. `NativeBannerManager.java` bọc render trong try/catch, bỏ qua khi activity finishing/destroyed, headline null không còn NPE.
- **2.1.4 — Rewarded: lỗi lúc đóng ad không còn nuốt mất thưởng.** `NotifyAdClosed` (mọi mạng) và việc giải phóng ad AdMob được bọc try/catch riêng, lỗi được log qua `GULogger.Exception` và `onSuccess`/`onFail` vẫn chạy. Đóng ad mà chưa có thưởng thì chờ 1,5 giây (trước là 2 giây) rồi mới `onFail`; AdMob rewarded chỉ `Destroy()` sau khi đã chốt kết quả để không cắt mất reward tới muộn từ adapter mediation.
- **2.1.2 — AdMob mediation adapter cài đúng bản tương thích Google Mobile Ads.** Trước đây URL adapter hard-code version cũ, và cả 16 bản đó đều yêu cầu GMA ≥ 11.0.0 trong khi installer cài GMA 10.7.0 → lỗi ở một số project. Nay `Setup Dependencies` tra metadata adapter trên OpenUPM (`com.google.ads.mobile.mediation.*`, kèm GMA tối thiểu từng bản), chọn **bản mới nhất tương thích GMA đang cài** (chưa cài GMA thì theo bản installer sẽ cài), zip vẫn tải từ `dl.google.com`; đổi GMA thì tự tra lại. Không có mạng → dùng bản dự phòng đã hạ về mức tương thích GMA 10.7.0. Sau khi import, installer ghi `GameUpAdapterVersion.txt` trong thư mục adapter để biết bản đã cài; tab AdMob Mediation hiện "Đã cài / Bản sẽ cài", cảnh báo khi bản mới nhất cần GMA cao hơn, có nút cập nhật từng adapter, **Cập nhật N adapter** và **Kiểm tra bản mới nhất**. Adapter cài trước bản này hiện "không rõ version" — bấm cài lại để đồng bộ. Cập nhật / cài lại adapter giờ **xoá thư mục adapter cũ rồi mới import** (chỉ xoá sau khi tải + giải nén thành công): Google đã đổi tên file trong các bản adapter mới (`GoogleMobileAds.Mediation.X.Api.asmdef` → `Api.asmdef`, `XMediationDependencies.xml` → `Dependencies.xml`) với cùng GUID, import đè khiến Unity giữ file cũ và cấp GUID mới cho file mới → lỗi "Assembly with name ... already exists" và hai file Dependencies.xml khác version cho EDM.
- **Gỡ package chạy 2 pha: gỡ define → đợi compile → mới xóa file.** Trước đây `ConfirmAndRemovePackage` / gỡ toàn bộ clear define và xóa asset trong cùng một lần chạy: Unity import SDK bị xóa dở trong khi `GameUp.SDK.Runtime` còn compile với define cũ (vd `ADJUST_DEPENDENCIES_INSTALLED`, `APPSFLYER_DEPENDENCIES_INSTALLED`), dẫn tới lỗi compile và define bị sync bật lại. Nay pha 2 (xóa file, gộp trong `StartAssetEditing`) chỉ chạy sau `compilationFinished` / domain reload, danh sách path giữ trong `SessionState` nên vẫn chạy khi cửa sổ installer đã đóng; guard chặn auto-sync define được giữ suốt hai pha.
- **2.1.0 — Banner không còn tự hiện lại sau `HideBanner`.** AdMob/LevelPlay bắn lại "loaded" mỗi lần banner auto-refresh, và `AdsManager.OnBannerLoaded` từng gọi `ShowBanner` cho mọi banner load xong — banner game đã ẩn (hoặc chỉ preload) tự bật lên sau ~60 giây. Nay `AdsManager` giữ tập placement game đang yêu cầu (`ShowBanner` thêm, `HideBanner` bỏ); banner load/refresh xong chỉ hiện khi đang được yêu cầu. Kèm theo:
  - Banner đang hiện không còn nháy tắt/bật mỗi lần AdMob refresh, và không log lại `ads_request`/`ads_available` mỗi lần refresh.
  - `ShowBanner` lúc đang có fullscreen ad (hoặc banner load xong đúng lúc đó) không còn đè lên interstitial/rewarded/AppOpen — banner được hoãn và hiện khi ad đóng.
  - Banner bị chặn bởi điều kiện (`RefreshBannerVisibility`, `AddCondition`) chỉ bị ẩn, không mất yêu cầu — điều kiện thoả lại thì lần load sau tự hiện.
  - `HideBanner` của collapsible native banner ẩn luôn banner thường đã thay chỗ nó.
- **2.1.0 — Ad revenue đủ format và đúng mediation cho MMP (AppsFlyer lẫn Adjust).**
  - MAX **Banner** và **App Open** trước đây không đăng ký `OnAdRevenuePaidEvent` nên doanh thu hai format này không tới Firebase/AppsFlyer/Adjust/AppMetrica. Nay đã có, như Interstitial/Rewarded.
  - `AdImpressionData.Mediation` mới: mỗi nguồn (AdMob, MAX, LevelPlay, Native Overlay) ghi rõ mediation đã phục vụ. Trước đây mediation bị suy từ `AdNetwork`, mà LevelPlay đặt `AdNetwork` là ad network con (vd `applovin`, `google`) → AppsFlyer nhận sai `MediationNetwork` và Adjust nhận sai source (`applovin_max_sdk` thay vì `ironsource_sdk`).
  - AdMob collapsible native banner trên **Android** không đăng ký `setOnPaidEventListener` (`NativeBannerManager.java`) nên doanh thu không bao giờ được gửi — bản iOS và native fullscreen đã có từ trước. Nay đã thêm.
  - MAX gửi `AdNetwork` = ad network thực sự (`AdInfo.NetworkName`) thay vì chữ "MAX".
  - Firebase `ad_impression`: `ad_platform` là tên mediation (`AdMob` / `AppLovin` / `ironSource`) thay vì chuỗi cố định `"mediation"`.
- **Doanh thu AdMob dùng đúng tiền tệ.** `OnAdPaid` trước đây bỏ `AdValue.CurrencyCode` và luôn gửi USD (sai khi tài khoản AdMob dùng tiền tệ khác), lại nhân với hằng `float` nên mất độ chính xác. Nay chia `1_000_000d` và truyền currency xuống Firebase `ad_impression`, AppsFlyer, Adjust, AppMetrica.
- **Nút mở cửa sổ Setup trong Setup Dependencies hoạt động lại.** `ExecuteMenuItem("GameUp SDK/Setup")` sai đường dẫn nên bấm xong chỉ đóng cửa sổ; nay dùng chung hằng `GameUpDependenciesWindow.SetupWindowMenuPath` với `[MenuItem]` của `GameUpSetupWindow`.
- `AppsFlyerUtils`: sửa comment lỗi encoding, đổi `Debug.Log` sang `GULogger`, bản singleton trùng không còn đụng tới `AppsFlyerObject`.

- **2.0.1 — `appOpenOnColdStart` và `nativeCtaClickRate` chỉnh được trong Editor.** Hai field của `GameUpAdsConfig` trước đây không được vẽ ở đâu (`GameUpAdsConfigEditor` ghi đè `OnInspectorGUI` chỉ vẽ 3 tab mạng; cửa sổ Setup chỉ có `mediationPriority`) nên muốn tắt/bật App Open lúc cold start phải sửa tay file `.asset`. Nay có mục **Cài đặt chung** (`NetworkEditorUI.DrawGeneralSection`) ở đầu Inspector của asset và trong tab `GameUp → SDK → Setup` đổi tên thành **"Cài đặt chung & Thứ tự ưu tiên"**. Không đổi runtime, asset cũ giữ nguyên giá trị.
- **Bỏ `MobileAds.RaiseAdEventsOnUnityMainThread` (obsolete từ Google Mobile Ads 10.7) và tự marshal callback.** Cờ này trước đây gánh việc đưa mọi callback AdMob về main thread; bỏ đi mà không sửa gì thì callback quay lại thread native và mọi thao tác Unity API trong đó sẽ ném exception. Đã bọc lại các chỗ trước đây dựa vào nó:
  - `AdmobNetwork`: toàn bộ thân callback `MobileAds.Initialize` chuyển vào `MobileAdsEventExecutor.ExecuteInUpdate` — trước đây chỉ nửa sau nằm trong, còn dòng log dùng `Time.realtimeSinceStartup` nằm ngoài (sẽ ném `UnityException: can only be called from the main thread` ngay lần init đầu).
  - `AdmobAdFormat`: thân callback `Load(...)` của Interstitial/Rewarded/AppOpen (`HandleLoadSuccess`/`HandleLoadFailed`, ghi `_ads`, `_expireTimes`) đẩy qua `MainThreadDispatcher` — cũng khiến các Dictionary chỉ bị đụng từ một thread.
  - `AdmobAdFormat`: 4 handler `OnAdPaid` (3 fullscreen + banner) đọc `adValue` ngay trên thread native rồi chỉ đẩy `TrackRevenue` về main thread, tránh giữ tham chiếu native qua frame.
- **Luồng UMP không còn đọc/ghi cờ `done` xuyên thread.** `RequestUmpCoroutine` spin `while (!done)` trên main thread trong khi callback `ConsentInformation.Update` / `ConsentForm.LoadAndShowConsentFormIfRequired` set cờ từ thread native — race không có memory barrier, và `LoadAndShowConsentFormIfRequired` lại là lệnh dựng UI. Thân các callback UMP (kể cả `ShowPrivacyOptionsForm`) nay đi qua `MainThreadDispatcher`.

### Removed

- **`ScreenshotCapture` / `ScreenshotCaptureEditor` chuyển sang GameUp Core** (`GameUp.Core` / `GameUp.Core.Editor`, xem CHANGELOG của Core 0.5.0) — công cụ chụp màn hình không liên quan tới ads/analytics. `.meta` đi kèm nên prefab/scene không mất reference; code gọi thẳng theo namespace `GameUp.SDK` phải đổi sang `GameUp.Core`.

- **Gỡ dependencies không còn để sót Scripting Define Symbols.** Auto-sync define dựa vào `IsAssemblyLoaded`, nhưng assembly của SDK vừa gỡ vẫn còn trong AppDomain tới lần domain reload kế tiếp — nên `compilationFinished` ngay sau khi xóa file lại set đúng những define vừa clear, kéo theo `GameUp.SDK.Runtime` compile code trong `#if` của SDK đã mất (lỗi compile khiến installer không load được để tự sửa). Nay trạng thái dependency đọc theo asset trên disk (+ asmdef còn trong project), auto-sync bị chặn trong lúc installer đang gỡ, và `ProjectSettings.asset` được lưu ngay sau khi clear define.
- **Gỡ lẻ một package cũng clear define trước khi xóa file** (trước đây chỉ nút "Gỡ toàn bộ" làm việc này), kèm dọn define do chính SDK third-party ghi: `gameanalytics_*` (GameAnalytics), `APPMETRICA_FEATURES_*` (AppMetrica).
- **Gỡ toàn bộ dependencies không còn xóa `Assets/Plugins/Android`.** Danh sách residual từng liệt kê nguyên thư mục này, tức là xóa cả `mainTemplate.gradle`, `settingsTemplate.gradle`, `gradleTemplate.properties` và mọi `.aar` của plugin khác trong project. Nay chỉ xóa đúng file thuộc SDK; thêm chốt chặn `s_neverDeleteExactPaths` cấm xóa các thư mục dùng chung (`Assets/Plugins`, `Assets/Resources`, `Assets/Editor`, …) kể cả khi có entry sai trong danh sách. Cũng bỏ `Assets/SDK` khỏi danh sách vì tên quá chung.
- **"Cài tất cả" không còn chết giữa chừng khi Unity reload domain.** Scope được lưu vào `SessionState`, sau mỗi lần compile/reload phần còn thiếu tự chạy tiếp (tối đa 3 lượt), có nút hủy và log rõ khi dừng.
- **Tự xóa `Assets/FacebookSDK/Examples` giờ mới thực sự chạy.** Trước đây cleanup gọi ngay sau `AssetDatabase.ImportPackage` (bất đồng bộ) nên thư mục chưa tồn tại; nay chạy trong `importPackageCompleted`, và chạy bù sau domain reload nếu callback bị cắt ngang.
- **Lỗi cài không còn bị nuốt.** `RefreshStatus` từng xóa `InstallError` của mọi package mỗi lần chạy (rất thường xuyên) nên HelpBox lỗi hầu như không kịp hiện; nay chỉ xóa khi package đã cài được.
- Trạng thái "đang cài" bám theo `importPackageCompleted` thay vì đánh dấu "đã cài" ngay khi vừa gọi import, kèm timeout 5 phút để không kẹt cờ.
- `HasDefine` so khớp từng symbol thay vì `string.Contains` (tránh khớp nhầm khi một define là chuỗi con của define khác).
- Callback "Cập nhật bản AdMob mới nhất" kiểm tra window đã đóng trước khi thao tác; package không có URL tải không còn treo cờ "đang cài"; package `ScopedRegistry` đi đúng nhánh sửa manifest thay vì bị đẩy vào hàng đợi Git URL.

### Changed

- **Primary Mediation mặc định là AdMob** (trước là IronSource LevelPlay): project chưa có define mediation nào sẽ được set `GAMEUP_PRIMARY_MEDIATION_ADMOB`, bộ pack "Cài tất cả" mặc định gồm Google Mobile Ads + 2 adapter bắt buộc, và "Gỡ toàn bộ dependencies" cũng reset về AdMob. Mặc định `mediationPriority` đổi thành `Admob → Max → IronSource` (asset/prefab đã lưu giữ nguyên giá trị cũ).
- Mục **Công cụ & xử lý sự cố** có thêm "Define symbols của SDK đã gỡ": liệt kê define còn sót của SDK không còn trong project (vd sau khi xóa folder bằng tay) và nút dọn.
- Gỡ lẻ từng package dọn đủ hơn: Firebase kèm `Editor Default Resources/Firebase`, `GeneratedLocalRepo/Firebase`, `Plugins/iOS|tvOS/Firebase`; AdMob kèm `GoogleMobileAdsPlugin.androidlib`, `googlemobileads-unity.aar`, `GADUAdNetworkExtras.h`; GameAnalytics kèm `Resources/GameAnalytics`. EDM4U (dùng chung) vẫn chỉ dọn khi gỡ toàn bộ.
- Mô tả package khớp với cờ `Required` (chỉ Facebook là bắt buộc; Firebase là "khuyến nghị mạnh", AdMob "cần khi Primary Mediation = AdMob").
- Cửa sổ **Setup Dependencies** vẽ lại: toolbar chuyển tab + tiến độ, cột trái là 2 bước có đánh số (chọn mediation → cài), cột phải là danh sách package với vạch trạng thái và bộ lọc "chỉ hiện mục chưa cài", footer cố định dẫn sang cửa sổ cấu hình. Tự chuyển 1 cột khi cửa sổ hẹp.
- Cửa sổ **GameUp SDK Setup** chuyển sang dạng sidebar trái (nhóm Quảng cáo / Analytics & dịch vụ) + panel chi tiết bên phải, thanh nút Lưu/Tạo SDK luôn hiển thị.
- Dọn code chết trong installer: `StartInstall`, `EnqueueGitInstall`, `StartDownloadAndImport`, `GetBundledPackagePath` và các field download không còn dùng.

## [1.3.0] — 2026-08-06

### Summary

Toàn bộ dữ liệu cấu hình chuyển từ **prefab** sang **ScriptableObject** nằm trong project: `GameUpAdsConfig.asset` (ads) và `GameUpSdkConfig.asset` (AppsFlyer, AppMetrica, Remote Config defaults), cùng ở `Assets/_MainProject/Resources/GameUpSDK/`. Package cài qua Git UPM là read-only nên để cấu hình trong prefab của package là bế tắc — nay **không tab Setup nào còn ghi vào prefab**, project chỉ cần mở Setup, điền key, Save là chạy.

### Added

- **`GameUpAdsConfig` (ScriptableObject)** — nguồn cấu hình ads duy nhất, gồm 3 nhánh `admob` / `max` / `ironSource`, mỗi nhánh có `AdUnitConfigSet` (banner, interstitial, rewarded, appOpen, nativeAd). Load runtime qua `Resources.Load("GameUpSDK/GameUpAdsConfig")`, cache trong `GameUpAdsConfig.Instance`.
- **`AdPlacementIds`** — một placement gộp cả 3 tầng eCPM (`idHigh` / `idMedium` / `idAll`) + thiết lập banner, thay cho list phẳng "mỗi floor một dòng" của v1. UI và runtime dùng chung một cấu trúc nên không còn khâu gom/tách nhóm.
- **`configOverride`** trên `AdmobNetwork` / `MaxNetwork` / `IronSourceNetwork`: để trống = dùng asset chung, gán asset khác = bộ ID riêng cho scene/biến thể build.
- **Migrate tool** — menu **GameUp → SDK → Migrate Ads Config (Prefab → ScriptableObject)** và nút migrate trong cửa sổ Setup khi phát hiện ID còn nằm trong prefab. Tự chạy lần đầu khi asset được tạo.
- **Custom Inspector cho `GameUpAdsConfig`** (toolbar AdMob / MAX / IronSource) và inspector rút gọn cho 3 network — sửa ID ở Setup window, ở asset hay ở prefab đều ghi vào cùng một chỗ.
- `AdPlacementGenerator` tách khỏi `GameUpSetupWindow`, đọc placement từ asset thay vì mở từng prefab bằng `LoadPrefabContents`.
- **`GameUpSdkConfig` (ScriptableObject)** — `appsFlyer` (devKey, appIdIOS, isDebug, getConversionData), `appMetrica` (apiKey, enableLogs, enableEventLogging), `remoteConfig` (7 key mặc định + `extraData`). Có `configOverride` trên `AppsFlyerUtils`, `AppMetricaActivator`, `FirebaseRemoteConfigUtils`; custom Inspector cảnh báo khi asset nằm ngoài `Resources`.
- **Migrate SDK Config** — menu **GameUp → SDK → Migrate SDK Config (Prefab → ScriptableObject)**; đọc `AppsFlyerObjectScript` qua reflection nên chạy được cả khi chưa cài AppsFlyer SDK.
- `AdsManager.mediationPriority` và `nativeCtaClickRate` chuyển vào `GameUpAdsConfig`, đọc lúc `Awake`.
- Mục **Nâng cao** trong cửa sổ Setup: clone prefab (giờ là tuỳ chọn) và migrate lại dữ liệu.

### Changed

- **Không tab Setup nào còn yêu cầu clone prefab** (`SetupTabBase.RequiresWritablePrefab = false` cho tất cả). Luồng clone prefab + vá link nested prefab chuyển xuống mục Nâng cao, chỉ dùng khi muốn sửa cấu trúc prefab.
- `AppsFlyerUtils.Awake` ghi devKey / appID / isDebug từ asset sang `AppsFlyerObjectScript` trước khi `Start()` của nó init SDK — không phải sửa prefab hay code của AppsFlyer. Chuỗi rỗng trong asset không ghi đè giá trị đang có trên prefab.
- `FirebaseRemoteConfigUtils` copy default từ asset vào field cùng tên lúc `Awake`, giữ nguyên cơ chế bind Remote Config theo tên field — asset không bị ghi đè lúc runtime.
- Prefab `AppsFlyerObject` trong package: xoá chuỗi rác trong `devKey` (trước đây project mới migrate sẽ nuốt phải giá trị này).
- UI cấu hình ads vẽ trực tiếp trên `SerializedProperty` của asset: bỏ lớp mirror `AdUnitConfigData` / `PlacementGroup` cùng cặp `Load`/`Save` tra field theo chuỗi ⇒ có sẵn Undo, tự đánh dấu dirty, và sai tên field là lỗi biên dịch chứ không im lặng.
- `AdUnitConfig` giữ nguyên API runtime (`GetEntry`, `ResolveUnitId`, `GetAllPlacements`, `WhereByKey`) nên `BaseAdFormat` và các format Admob/MAX/LevelPlay không đổi; chỉ đổi cách lưu trữ bên trong.
- `GetAllWhere()` trả về danh sách đã loại trùng (trước đây trả cả bản trùng theo từng floor).
- Việc so khớp placement không còn phụ thuộc `AdType` của từng entry — trước đây entry sai `AdType` sẽ âm thầm rơi về ID mặc định.

### Fixed

- **ID App Open của MAX chưa bao giờ được lưu/đọc:** setup window tra field `"appOpenConfig"` trong khi `MaxNetwork` khai báo `appOpenAdConfig`, `FindProperty` trả null và bị các guard `if (p != null)` nuốt mất. Tool migrate đọc đúng field cũ nên dữ liệu (nếu có) không mất.

### Migration

Dự án đang dùng bản cũ: mở **GameUp → SDK → Setup** → bấm **Migrate dữ liệu từ Prefab → ScriptableObject** → **Save Configuration**. Field cũ trong prefab được giữ lại (ẩn khỏi Inspector) để migrate; runtime không đọc chúng nữa.

## [1.2.7] — 2026-07-29

### Summary

Đồng bộ `sdk-gameup` từ `7bbc1ba` → `65c47c5` (8 commit, 2026-07-21 → 2026-07-22): CTA click-bait rate cho Native Ads (overlay trap), kênh log từ native về Unity Console, delay đóng ad sau khi click CTA.

### Added

- **Native CTA click rate** (`NativeAdConfigBridge`): đẩy tỉ lệ `ctaClickRate` (0–100%) xuống Android (`NativeBannerManager.setCtaClickRate`, `UnityNativeFullScreen.setCtaClickRate`) và iOS (`NativeBanner_SetCtaRate`, `_iosSetNativeFullScreenCtaRate`). Theo quy ước template: đặt trong namespace `GameUp.SDK`, log qua `GULogger`.
- `AdsManager.nativeCtaClickRate` (`[Range(0,100)]`, mặc định 30) — áp dụng sau khi privacy flow xong; `AdsManager.UpdateNativeCtaClickRate(float)` để chỉnh lúc runtime (nhận giá trị 0..1).
- `FirebaseRemoteConfigUtils.native_cta_click_rate` (mặc định `0.3f`, đơn vị 0..1) — key Remote Config tương ứng. Khác upstream: template tự đẩy giá trị này xuống native trong `OnRemoteConfigFetched` nên Remote Config điều khiển được tỉ lệ CTA thật sự (fetch lỗi → giữ default 0.3).
- **Overlay trap trong native layout** (Android/iOS): theo tỉ lệ `ctaClickRate`, phủ một view trong suốt full-size làm `CallToActionView` (vô hiệu nút close / blur background); ngược lại giữ setup thường (CTA là nút CTA, close/blur đóng ad).
- **Kênh log native → Unity**: `AdCallback.onLog(String)` (Android), callback `onLog` trong `NativeBanner_SetCallbacks` / `_iosLoadNativeAd` (iOS); C# in ra Console với prefix `[GameUp-NativeBanner]` / `[GameUp-FullScreenNative]`. `FullScreenNativeAdManager.OnAdLogEvent` cho phép UI lắng nghe.
- `[Preserve]` (`UnityEngine.Scripting`) trên các `AndroidJavaProxy` và method callback — chống IL2CPP/managed stripping làm mất callback native.

### Changed

- Native Banner: sau khi Google SDK báo `onAdClicked`, delay 1.5s rồi mới đóng layout (nhường tài nguyên cho hiệu ứng mở Store) và bắn `onClicked` + `onClosed`.
- Di chuyển `FullScreenNativeAdManager.cs` từ `Scripts/Runtime/Ads/` sang `Scripts/Runtime/Ads/Refactor/Admob/` (theo upstream, giữ nguyên GUID).

### Fixed

- **Thứ tự init ads: chờ consent xong mới initialize network** (khôi phục hành vi upstream `3177b03`). Trước đây `AdsManager.Start()` gọi `BeginPrivacyFlow(SetConsent)` (coroutine ATT → UMP, chạy nhiều frame) rồi `InitializeAll()` **ngay dòng sau** → network init xong trước khi có consent. Nay `InitializeAll` + `SetGlobalCtaClickRate` nằm trong callback của `BeginPrivacyFlow`, đúng thứ tự **ATT (iOS) → UMP → SetConsent → Initialize**. Quan trọng vì `MaxSdk.SetHasUserConsent` và `LevelPlay.SetConsent` phải được gọi *trước* khi init SDK; init trước rồi set sau làm mất tín hiệu personalized ads (giảm eCPM) và sai luồng GDPR/ATT.
- Bỏ block `AdsManager.Instance.SetConsent(...)` trong `PrivacyManager.RunPrivacyFlowCoroutine` — thừa (callback `_onCompleted` đã gọi `SetConsent`) và do `MonoSingleton.Instance` tự tạo GameObject nên có thể sinh ra một `AdsManager (Singleton)` rỗng nếu scene không có AdsManager. `PrivacyManager` giờ khớp upstream.

### Notes

- Không port `NativeAdTest.cs` của upstream: file này gọi `setLogListener` / interface `NativeBannerManager$LogListener` và `NativeBanner_SetLogCallback` — không tồn tại trong plugin Android/iOS, chạy sẽ ném exception. Kênh log đã được thay bằng `onLog` ở trên.
- Giá trị `native_cta_click_rate` trên Firebase console phải theo đơn vị **0..1** (`0.3` = 30%), không phải phần trăm — `UpdateNativeCtaClickRate` nhân 100 rồi clamp 0–100.

## [1.2.5] — 2026-07-20

### Summary

Đồng bộ toàn bộ logic + tài nguyên từ `sdk-gameup` v1.2.5 (≈90 commit sau v1.2.4): kiến trúc AdsManager mới (waterfall đa network), Native Ads bridge (Android/iOS), capping rules, ECPM floor, native banner/fullscreen.

### Added

- **Bật/tắt eCPM Waterfall Floor** (đồng bộ `sdk-gameup@06c76fe`): `AdUnitConfig.enableWaterfallFloor` + `GetActiveFloors()`. Tắt (mặc định) → chỉ dùng 1 ad unit ID (`_All`); bật → chạy 3 tầng High → Medium → All. Mọi `IsAvailable`/`Show`/`Load` của Admob/IronSource/MAX đọc theo `GetActiveFloors()` thay vì luôn duyệt hết enum `EcpmFloor`.
- **Custom Inspector cho các Network** (`Editor/Networks/`): `AdmobNetworkEditor`, `IronSourceNetworkEditor`, `MaxNetworkEditor` + `NetworkEditorUI` — cấu hình ad unit ID ngay trên prefab network, dùng chung UI với cửa sổ SDK Setup (`SetupTabBase.DrawConfigDataUI` ủy quyền sang `NetworkEditorUI`). UI tự ẩn ô High/Medium khi tắt waterfall; Banner luôn tắt waterfall.
- `AdmobNetwork.showMediationInspector` — mở AdMob Ad Inspector ngay sau khi init để debug mediation.
- `BaseAdFormat.WhereByKey(key)` — helper tra placement theo key.

- **Kiến trúc ads mới** `Scripts/Runtime/Ads/Refactor/`: `AdsManager` (waterfall theo `mediationPriority`), `IAdNetwork`/`INetwork`, `AdmobNetwork` + `AdmobAdFormat` (ECPM floor, native banner/collapsible, native fullscreen), `IronsourceNetwork`, `MaxNetwork`, `AdsTracker`, `AdUnitConfig`/`AdUnitIdEntry` (ad unit theo platform), `TimerHelper`, Dummy AOA/native.
- **AdsRules**: `AdCappingManager`, `CappingTimeCondition`, `IAdCondition` — điều kiện hiển thị + capping time theo loại ad.
- **Native Ads bridge**: `Plugins/Android/GameUpNativeAds.androidlib` (layout/drawable/values), `NativeBannerManager.java`, `UnityNativeFullScreen.java`; iOS: `NativeBannerManager.mm`, `UnityiOSNativeFullScreen.mm`; C#: `AdmobNativeBannerBridge`, `FullScreenNativeAdManager`, `RuntimeCollapsibleUI`.
- **AdHistoryTracker** — theo dõi thời điểm đóng ad để bỏ qua AOA ngay sau ad khác.
- **Analytics**: `AppMetricaEvent`, `AppMetricaUtils`, `VideoAdsAppMetricaTracker` (track video ads qua AppMetrica).
- **Editor**: `Editor/Setup/` (SetupTabBase + tab Admob/Max/IronSource/AppsFlyer/AppMetrica/FirebaseRC/Facebook/GameAnalytics, generate `AdPlacement`), `GameUpAndroidBuildProcessor` (tự thêm proguard rules cho native ads).
- `GameUtils.cs` (runtime helpers).

### Changed

- `PrivacyManager`: chạy UMP trước khi initialize networks (`BeginPrivacyFlow` từ `AdsManager.Start`).
- `AdsEvent`, `AdsExample`, `AppMetricaActivator`, `GameUpAnalytics`: đồng bộ theo v1.2.5.
- Installer `GameUpDependenciesWindow`: chuyển sang enum `MediationProvider` (thay `AdsManager.PrimaryMediation`); giữ policy template — AdMob primary tự cài adapter Unity Ads + IronSource, hỗ trợ "Cài tất cả" với MAX, URL tải từ `ohze/gameup-unity-template` releases.
- Prefabs `SDK`, `AdmobAds`, `IronSourceAds`, `MaxAds`, `AppmetricaObject`: cấu trúc mới theo network refactor.
- `GameUp.SDK.Runtime.asmdef`: thêm reference `UnityEngine.UI` (RuntimeCollapsibleUI).
- Giữ quy ước template: namespace `GameUp.SDK`, `GULogger`/`MonoSingleton` từ GameUp Core, tích hợp `RemoveAdsSetting` vào AdsManager mới (chặn inter/banner/AOA/native khi mua Remove Ads; Rewarded vẫn cho phép).

### Removed

- Kiến trúc ads cũ: `AdmobAds`, `IronSourceAds`, `MaxAds`, `UnityAds`, `IAds`/`IShowAds`/`IRequestAds`/`IInitialAds`/`ICheckValidAds`, `AdsRules.cs`, `AdsManager` cũ, `AdsTester`, `AdMobMediationConsentBridge` (upstream bỏ forward consent tới adapter), prefab `UnityAds`.
- `Editor/GameUpSetupWindow.cs` cũ (thay bằng `Editor/Setup/GameUpSetupWindow.cs`).

## [1.2.4] — 2026-05-19

### Added

- **AppLovin MAX** (`MaxAds`, `GAMEUP_PRIMARY_MEDIATION_MAX`, `MAXSDK_DEPENDENCIES_INSTALLED`) — mediation thứ ba, cài qua Setup Dependencies.
- **AppMetrica** (`AppMetricaActivator`, `APPMETRICA_DEPENDENCIES_INSTALLED`) — analytics tùy chọn.
- **RemoteExtraData** ScriptableObject — cấu hình remote bổ sung (vd `wave_start_show_inters`).
- Prefab `MaxAds`, `AppmetricaObject`.

### Changed

- Đồng bộ logic từ `sdk-gameup` v1.2.4: installer, Setup window, ads/analytics runtime; giữ namespace `GameUp.SDK`, `GULogger`, `MonoSingleton` từ GameUp Core và `RemoveAdsSetting` của template.

## [1.1.3] — 2026-04-02

### Summary

- **GameAnalytics**: luồng cài đặt, asmdef runtime (`Ensure GameAnalytics runtime asmdef`), define `GAMEANALYTICS_DEPENDENCIES_INSTALLED`, Setup / scene SDK và analytics level–wave được coi là **hoàn thiện** cho consumer.
- **Facebook SDK**: tích hợp trong installer & Setup, define `FACEBOOK_DEPENDENCIES_INSTALLED`, bootstrap/analytics phía GameUp — **hoàn thiện** cùng bản này.

### Changed

- `package.json`: phiên bản **1.1.3**; mô tả & keywords cập nhật (Facebook).

## [1.1.1] — 2026-04-01

### Changed

- **GameAnalytics**: `GameUpAnalytics` gửi **progression events** (Start / Complete / Fail) theo [GA Unity — Progression](https://docs.gameanalytics.com/event-tracking-and-integrations/sdks-and-collection-api/game-engine-sdks/unity/event-tracking); hierarchy cố định `main` → số level → wave (`w{n}`).
- **`GameAnalyticsUtils`**: gọi trực tiếp API `GameAnalyticsSDK`; thêm assembly definition `GameAnalyticsSDK` (`Assets/GameAnalytics/Plugins`) và reference từ `GameUpSDK.Runtime` (không dùng reflection).
- `package.json`: phiên bản **1.1.1** (consumer cập nhật qua Package Manager / Git).

## [1.1.0] — 2026-04-01

### Added

- Tích hợp **GameAnalytics** (tùy chọn): cài qua **GameUp SDK → Setup Dependencies**, define `GAMEANALYTICS_DEPENDENCIES_INSTALLED`, mirror tiến trình **level / wave** qua design events (`gameup:`) trong `GameUpAnalytics`.
- `GameAnalyticsUtils` — gọi GameAnalytics (assembly `GameAnalyticsSDK`); khi chưa bật define GA thì no-op.
- Phát hiện GameAnalytics khi dùng **.unitypackage** cổ điển (type trong `Assembly-CSharp`), không chỉ assembly `GameAnalyticsSDK` (UPM).

### Changed

- `GameUpDependenciesWindow`: thêm package GameAnalytics (hosted `GA_SDK_UNITY.unitypackage`), đưa vào batch cài theo Primary Mediation; `IsGameAnalyticsSdkPresent()` cho define & UI.
- `GameUpDefineSymbolsAutoSync`: đồng bộ `GAMEANALYTICS_DEPENDENCIES_INSTALLED`.
- `GUDefinetion`: `GameAnalyticsDepsInstalled`.

### Fixed

- Trạng thái “chưa cài” GameAnalytics dù đã import `Assets/GameAnalytics` (sai tên assembly so với UPM).

## [1.0.1] — trước đó

- Bản ổn định trước GameAnalytics / cập nhật installer trên.

## [1.0.0]

- Phát hành ban đầu GameUp SDK (Ads + Firebase/AppsFlyer, Setup Dependencies).

[1.1.3]: https://github.com/DuyOhze119/sdk-gameup/compare/v1.1.2...v1.1.3
[1.1.1]: https://github.com/DuyOhze119/sdk-gameup/compare/v1.1.0...v1.1.1
[1.1.0]: https://github.com/DuyOhze119/sdk-gameup/compare/v1.0.1...v1.1.0
[1.0.1]: https://github.com/DuyOhze119/sdk-gameup/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/DuyOhze119/sdk-gameup/releases/tag/v1.0.0
