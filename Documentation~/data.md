# Dữ liệu và LiveOps

> English: [data.en.md](data.en.md)

`JourneyData` (`ServiceConfigAsset<IJourneyService>`). Game: `Resources/JourneyData`; không có thì dùng
`Resources/Sonat.Journey/DefaultJourneyData` của package. Payload LiveOps: static data key **`journey`**, schema
[`LiveOps/journey.schema.json`](../LiveOps/journey.schema.json).

```json
{
  "id": "journey",
  "enabled": true,
  "unlockLevel": 0,
  "journeysMode": "override",
  "journeys": [
    {
      "id": "forest_retreat",
      "title": "journey.forest_retreat",
      "episodes": [
        { "id": "cozy_beginnings", "title": "journey.episode.cozy_beginnings", "levelCount": 20,
          "thumbnail": "Journey/Thumbs/paris", "background": "Journey/Backgrounds/paris",
          "rewards": [ { "resource": "unlimited_lives", "amount": 3600 } ] }
      ]
    }
  ]
}
```

| Trường | Ý nghĩa |
|---|---|
| `id` | Luôn là `"journey"`; patch không đổi được. |
| `enabled` | Tắt ⇒ ẩn mọi thứ, giữ thưởng; tiến độ vẫn theo level nên bật lại thì episode đã xong thành claimable. |
| `unlockLevel` | Số level phải thắng trước khi Journey hiện; 0 = ngay từ đầu. |
| `journeysMode` | `override` (mặc định): thay danh sách. `append`: nối sau danh sách build; journey trùng id với journey build thì thêm các episode mới (theo id) vào cuối journey đó. Giá trị lạ ⇒ warning, coi như override. |
| `journeys[].id`, `episodes[].id` | Id ổn định. Claim và popup đã xem lưu theo id: **đổi id một episode đã xong sẽ làm nó claimable lại**. |
| `title` | Key localization; thiếu key thì hiện nguyên chuỗi. |
| `levelCount` | Số level của episode (≥ 1). |
| `thumbnail`, `background` | Địa chỉ Addressables (ảnh thẻ, background Home). |
| `rewards` | `resource` + `amount`; `unlimited_lives` tính bằng **giây** (3600 = 1 giờ). Resource inventory không biết ⇒ bỏ qua + warning. |

## Kiểm tra

- Journey không id / trùng id / không còn episode hợp lệ, episode không id / trùng id (trên mọi journey) /
  `levelCount ≤ 0` ⇒ bỏ entry + warning, các khoảng level phía sau vẫn liền nhau.
- Payload không parse được ⇒ giữ data build, log `Data patch rejected, keeping built-in data`.

## Patch và thứ tự áp

- Mọi patch bắt đầu từ data build: trường có trong patch thay giá trị build, trường thiếu giữ nguyên.
- Lúc khởi động, `LiveOpsJourneyService` áp manifest đã cache **trước** lần `Refresh` đầu tiên (baseline lần đầu
  dùng data đó). Manifest đồng bộ sau thay thế qua `Apply`. Asset giống hệt (so theo giá trị) không áp lại.
- Với `com.sonat.liveops` 2.0.0+, payload có thể là **JSON Patch** so với Default row (`JourneyData` như được upload);
  `LiveOpsPayload.Resolve` áp nó lên Default row rồi mới đưa qua `ComposePatch` / `ApplyDataPatch`. Patch không áp
  được ⇒ dùng data build (LiveOps log lý do).
- Thêm episode không cần build: JSON Patch `add` vào `/journeys/<i>/episodes/-`, hoặc payload đầy đủ với
  `journeysMode: append`.

## Đổi nội dung khi người chơi đang chơi

Tiến độ là level, nên đổi `levelCount` hay thứ tự sẽ dời người chơi sang episode khác. Claim giữ theo id: episode đã
nhận vẫn `Claimed`, episode mới (id mới) nằm trước level hiện tại sẽ thành `Claimable`. Cân nhắc khi chèn episode vào
giữa đoạn đường người chơi đã đi.

## Default-data snapshot

`JourneyData` là `ServiceConfigAsset<IJourneyService>` và service là `ILiveOpsFeature` key `journey`, nên công cụ
upload default-data của `com.sonat.liveops` gửi asset làm Default row sau mỗi build CI; patch override tính trên row đó.
