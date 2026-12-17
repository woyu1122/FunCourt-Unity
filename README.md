# 樂子裁決所

**下課去哪？** 在臺中選一個出發點，篩掉不合預算或不想去的地方，再抽一張地點卡。

<img src="Docs/home.png" alt="嶺東周邊探索" width="24%"> <img src="Docs/map.png" alt="道路地圖" width="24%"> <img src="Docs/draw.png" alt="隨機裁決" width="24%"> <img src="Docs/result.png" alt="抽選結果" width="24%">

[播放 36 秒操作展示](Docs/FunCourt.mp4) · Unity 編輯器實錄 · Android 0.3.1

[文字對比檢查](Docs/contrast.md) · 在 Unity 選 **Fun Court → Validate text contrast** 可重跑 26 項配色檢查。

## 開始體驗

1. 用 Unity Hub 開啟專案根目錄，使用 **Unity 6000.3.18f1**。首次開啟需連網下載套件。
2. 開啟 [Main.unity](Assets/FunCourt/Scenes/Main.unity)，選 **Fun Court → Design → Portrait 1080 x 2160**，再按 Play。
3. 選「嶺東周邊」，範圍設 3 公里，勾選費用待確認，類別選「文藝」。空白清單下有 4 個地點。排除彩虹村後剩 3 個，按「裁決」抽一個。到「我的」可恢復候選。

## 專案結構

| 內容 | Unity 資產 |
| --- | --- |
| 01　條件篩選與隨機抽選 | [Core.cs](Assets/FunCourt/Scripts/Core.cs) · [67 筆地點](Assets/FunCourt/Resources/places.json) |
| 02　品牌與介面 | [官方 Logo](Assets/FunCourt/Resources/BrandLogo.png) · [介面元件](Assets/FunCourt/Scripts/UiKit.cs) |
| 03　GPS 與地圖 | [道路地圖](Assets/FunCourt/Scripts/RoadMap.cs) · [地點照片](Assets/FunCourt/Resources/PlacePhotos) |
| 04　拍攝與動態 | [媒體拍攝](Assets/FunCourt/Scripts/MediaCapture.cs) · [雲端設定](Cloud/README.md) |
| 05　AR 到訪 | [圖卡追蹤](Assets/FunCourt/Scripts/ArVisitController.cs) · [列印圖卡，寬 18 公分](Assets/FunCourt/Resources/VisitTarget.png) |
| 06　主場景與整合 | [首頁與導覽列 Prefabs](Assets/FunCourt/Prefabs) · [操作流程](Assets/FunCourt/Scripts/ExploreView.cs) |

完整專案已含六個模組。個別匯出可選 **Fun Court → Export**。重新組裝後，選 **Fun Court → Validate assembled project** 檢查場景、圖卡及地點資料。

## 手機版

安裝 Android Build Support、SDK、NDK 與 OpenJDK，切換 Android 平台後選 **Fun Court → Build Android APK**。輸出位於 `Builds/FunCourt-0.3.1.apk`。支援目標為 Android 8 以上 ARM64，圖卡互動需支援 ARCore。

- GPS 可改用指定區域。依直線距離排序，每個合格地點的抽中機率相同。64 筆費用待確認，預算嚴格時可關閉未知費用。
- 「不喜歡」需本人按兩次確認。個人清單在手機分開保存，恢復前不參與抽選。暫無跨裝置會員同步。
- 公開原始碼預設只存本機草稿。手機 GPS、圖卡辨識、錄影與跨裝置發布仍待實機驗證。

[地點及照片來源](DataSources/README.md) · [照片署名](DataSources/photo-sources.json) · [字型授權](Assets/FunCourt/Resources/FONT-LICENSE.txt) · 地圖 © [OpenStreetMap 貢獻者](https://www.openstreetmap.org/copyright)

