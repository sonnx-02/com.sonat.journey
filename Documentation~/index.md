# Sonat Journey

> English: [index.en.md](index.en.md)

Journey chia đường level thành các **episode** (mỗi episode một landmark, một background Home và một phần thưởng),
gom thành các **journey**. Tiến độ chính là level của người chơi, không lưu bản sao.

## Khái niệm

| | |
|---|---|
| **Journey** | Chặng lớn (vd. "Forest Retreat"), gồm nhiều episode. Xong episode cuối thì mở journey kế tiếp. |
| **Episode** | Một đoạn level liên tiếp (vd. "Cozy Beginnings", Level 1–20) có thumbnail, background và phần thưởng. |
| **Khoảng level** | Cộng dồn qua mọi journey theo thứ tự: episode N bắt đầu ngay sau episode N−1. |

Trạng thái episode (`JourneyEpisodeState`), với `beaten` = số level đã thắng:

| Trạng thái | Khi |
|---|---|
| `Locked` | level đầu của episode còn ở phía trước |
| `Current` | đang chơi các level của episode |
| `Claimable` | đã thắng level cuối (`LastLevel ≤ beaten`), chưa nhận thưởng |
| `Claimed` | đã nhận thưởng (hoặc đã xong trước khi có tính năng) |

## Gắn vào game

1. **Level**: đăng ký một service `IJourneyLevelProvider` trả về số level đã thắng (0 với lần cài mới). Không có
   provider ⇒ Journey không khả dụng và log lỗi.
2. **Dữ liệu**: tạo `Resources/JourneyData` (**Create > Sonat > Journey > Journey Data**). Xem [data.md](data.md).
3. **Home flow** (đọc `ServiceLocator.Get<IJourneyService>()`):
   - `Claimable` / `FirstClaimable` → `TryClaim(index, out rewards)` (hoặc `ClaimAll`): thưởng vào inventory dưới dạng
     *pending grant* với source `journey`; popup thưởng của game settle chúng (`SettleAllFrom("journey")`).
   - `PendingNewJourney` → popup "New Journey unlocked", đóng thì `MarkJourneySeen(id)`.
   - `PendingUnlock` → popup "Episode Unlocked!", đóng thì `MarkUnlockSeen(id)`.
   - `CurrentEpisode.Data.background` cho background Home; `CurrentEpisodeIndex` (reactive) để đổi khi lên episode.
   - `OnChanged` báo mọi thay đổi view cần vẽ lại; `OnEpisodeCompleted` khi vừa thắng level cuối của một episode.
4. **LiveOps** (nếu có `com.sonat.liveops`): `LiveOpsJourneyService` tự đăng ký ở order 10 với key `journey`.

## Lớp UI (`Sonat.Journey.UI`)

- **Hợp đồng popup**: `IJourneyMapPopup` (bind `IJourneyService`), `IJourneyRewardsPopup` (`JourneyRewardRequest`),
  `IJourneyNewJourneyPopup` (`JourneyNewJourneyAnnouncement`, đặt `Explore` khi người chơi trượt),
  `IJourneyEpisodeUnlockedPopup` (`JourneyEpisodeAnnouncement`), và `IJourneyEpisodeCard` cho thẻ episode trên map.
- **`JourneyFlow`**: `AnnounceOverMapAsync` là luồng về Home sau một episode theo thiết kế: mở map, rồi lần lượt
  Rewards → New Journey → Episode Unlocked đè lên, và xong khi người chơi đóng map. `HasAnnouncements` cho biết có
  gì để chạy; `OpenMapAsync` cho widget. Từng bước cũng gọi riêng được (`ClaimAndPresentAsync`,
  `ShowNewJourneyAsync`, `ShowEpisodeUnlockedAsync`).
- **`JourneyRewardPresenter`** (`IJourneyRewardPresenter`): mở popup thưởng, đóng thì settle grant `journey`. Game có
  thể thay bằng presenter riêng (đăng ký order cao hơn).
- **Thiếu view**: popup nào chưa có prefab thì log cảnh báo; thưởng vẫn được cộng, thông báo giữ nguyên pending.
- **Text**: `JourneyText` (key `journey.*`, title trong data là key). Có `com.sonat.localization` thì dịch, không thì
  dùng tiếng Anh của thiết kế. `journey.level_range` dùng `{[from]}` và `{[to]}`.

## Lần chạy đầu (người chơi cũ)

Lần đầu service có level và có episode, nó chụp **baseline**: mọi episode đã xong được đánh dấu `Claimed` và đã
xem, **không thưởng**; episode và journey đang chơi coi như đã thông báo. Vì vậy lần cài mới không có popup nào, và
người chơi cập nhật lên phiên bản có Journey không bị dồn popup/thưởng. Baseline chụp sau khi áp manifest LiveOps
đã cache, và chỉ chụp một lần (`JourneyState.initialized`). `JourneyService.ResetState()` (cho cheat/test) xoá state
và chụp lại.

## Tùy biến

- Kế thừa `LiveOpsJourneyService` (hoặc `JourneyService` khi không có LiveOps) và đăng ký
  `[Service(typeof(IJourneyService), 20)]`.
- `ComposePatch` để chồng override của game (remote config) lên payload LiveOps; `FindCachedAsset` để thêm nguồn
  dự phòng; `IsDataReady` để hoãn baseline khi dữ liệu chưa về đủ.

## Trang khác

- [data.md](data.md) — dữ liệu, payload LiveOps `journey`, append/override, snapshot default.
- [analytics.md](analytics.md) — sự kiện.
- [package-center.md](package-center.md) — quy tắc phát hành.
