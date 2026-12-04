# Analytics

> English: [analytics.en.md](analytics.en.md)

Chỉ khi có `com.sonat.analytics` (define `SONAT_ANALYTICS`). `IAnalyticsService` được tra lúc dùng; không có thì
warning một lần và không gửi. `level` đến từ ambient context provider của game, như các package khác.

| Sự kiện | Khi | Tham số |
|---|---|---|
| `journey_episode_complete` | vừa thắng level cuối của episode (không gửi cho phần baseline lần đầu, không gửi khi đổi data) | `journey_id`, `episode_id`, `episode_index` |
| `journey_reward_claim` | `TryClaim` / `ClaimAll` thành công (mỗi episode một sự kiện) | như trên + `rewards` (các cặp `resource:amount` nối bằng dấu gạch đứng) |
| `journey_new_unlocked` | thắng episode cuối của một journey nên journey kế tiếp mở | journey mới và episode đầu của nó |
