# 樂子裁決所

**下課去哪？** 選個預算，抽一張臺中地點卡。到了附近，打開 AR 跟樂子徽章合照。

[看 AR 互動預覽](Docs/AR-Preview.mp4)　·　[看完整操作](Docs/FunCourt.mp4)　·　[備用辨識圖卡](Docs/AR-Target.pdf)

<img src="Docs/home.png" alt="首頁 AR 到訪" width="24%"> <img src="Docs/ar.png" alt="GPS 到訪" width="24%"> <img src="Docs/near.png" alt="Unity 模擬進入感應範圍" width="24%"> <img src="Docs/viewfinder.png" alt="圖卡模擬" width="24%">

## AR 到訪

打開「附近 AR」，走進收錄地點的 **150 公尺** 內，手機相機畫面會顯示最近地點的 3D 徽章，離開後自動隱藏。無須掃描圖卡。也可從地點頁只查看指定地點。

- **GPS 模式**　使用手機定位和相機，在畫面中央疊加徽章。涵蓋 67 個地點，略過個人已排除地點。定位誤差超過 50 公尺或超過 30 秒未更新時暫停顯示。徽章隨鏡頭移動，沒有固定在實體招牌上。
- **圖卡模式**　選「改用圖卡辨識」，在支援 ARCore 的手機上對準寬 18 公分的專用圖卡，3D 徽章會跟著圖卡移動。
- **Unity 展示**　按「預覽 GPS 到訪」，再按「走近地點」或「離開範圍」。另可預覽圖卡的旋轉、移開與放回。影片取自編輯器模擬，沒有使用真實定位或鏡頭。手機定位、拍攝、ARCore 追蹤仍待實機驗證。

## 用 Unity 開啟

1. 在 Unity Hub 加入本專案根目錄，使用 **Unity 6000.3.18f1**。首次開啟需連網下載套件。
2. 等待匯入完成，在預設的空白場景按 **Play** 會載入 [Main.unity](Assets/FunCourt/Scenes/Main.unity)。若已開啟其他場景，選 **Fun Court → 開啟主場景並播放**。手機預覽可選 **Fun Court → Design → Portrait 1080 x 2160**。
3. 試試「嶺東周邊」3 公里、文藝、勾選費用待確認。全新清單有 4 個候選，排除彩虹村後剩 3 個。從「我的」恢復後會回到 4 個。

[文字對比檢查](Docs/contrast.md) · 在 Unity 選 **Fun Court → Validate text contrast** 可重跑 28 項配色檢查。

## 六人套件下載

[依姓名找檔案](UnityPackages)　·　[下載全部六份 ZIP](https://github.com/woyu1122/FunCourt-Unity/releases/download/v0.3.2/FunCourt-UnityPackages-v0.3.2.zip)　·　[GitHub Releases](https://github.com/woyu1122/FunCourt-Unity/releases/tag/v0.3.2)

| 編號 | 姓名 | 模組 | 下載 |
| --- | --- | --- | --- |
| 01 | 王淯任 | 地點篩選與抽選 | [Unity 套件](https://github.com/woyu1122/FunCourt-Unity/raw/refs/heads/main/UnityPackages/01_%E7%8E%8B%E6%B7%AF%E4%BB%BB_%E5%9C%B0%E9%BB%9E%E7%AF%A9%E9%81%B8%E8%88%87%E6%8A%BD%E9%81%B8.unitypackage) |
| 02 | 陳彥佐 | 品牌美術與介面 | [Unity 套件](https://github.com/woyu1122/FunCourt-Unity/raw/refs/heads/main/UnityPackages/02_%E9%99%B3%E5%BD%A5%E4%BD%90_%E5%93%81%E7%89%8C%E7%BE%8E%E8%A1%93%E8%88%87%E4%BB%8B%E9%9D%A2.unitypackage) |
| 03 | 林宜葶 | GPS地圖與照片 | [Unity 套件](https://github.com/woyu1122/FunCourt-Unity/raw/refs/heads/main/UnityPackages/03_%E6%9E%97%E5%AE%9C%E8%91%B6_GPS%E5%9C%B0%E5%9C%96%E8%88%87%E7%85%A7%E7%89%87.unitypackage) |
| 04 | 劉宇皓 | 拍攝與地點動態 | [Unity 套件](https://github.com/woyu1122/FunCourt-Unity/raw/refs/heads/main/UnityPackages/04_%E5%8A%89%E5%AE%87%E7%9A%93_%E6%8B%8D%E6%94%9D%E8%88%87%E5%9C%B0%E9%BB%9E%E5%8B%95%E6%85%8B.unitypackage) |
| 05 | 宋皓宇 | AR圖卡與徽章 | [Unity 套件](https://github.com/woyu1122/FunCourt-Unity/raw/refs/heads/main/UnityPackages/05_%E5%AE%8B%E7%9A%93%E5%AE%87_AR%E5%9C%96%E5%8D%A1%E8%88%87%E5%BE%BD%E7%AB%A0.unitypackage) |
| 06 | 組長 邱泓霖 | 主場景整合 | [Unity 套件](https://github.com/woyu1122/FunCourt-Unity/raw/refs/heads/main/UnityPackages/06_%E7%B5%84%E9%95%B7_%E9%82%B1%E6%B3%93%E9%9C%96_%E4%B8%BB%E5%A0%B4%E6%99%AF%E6%95%B4%E5%90%88.unitypackage) |

完整專案已包含六個模組。個人繳交可直接下載自己姓名的 .unitypackage 檔案，無須解壓縮。

## 專案結構

| 內容 | Unity 資產 |
| --- | --- |
| 01　條件篩選與隨機抽選 | [Core.cs](Assets/FunCourt/Scripts/Core.cs) · [67 筆地點](Assets/FunCourt/Resources/places.json) |
| 02　品牌與介面 | [官方 Logo](Assets/FunCourt/Resources/BrandLogo.png) · [介面元件](Assets/FunCourt/Scripts/UiKit.cs) |
| 03　GPS 與地圖 | [道路地圖](Assets/FunCourt/Scripts/RoadMap.cs) · [地點照片](Assets/FunCourt/Resources/PlacePhotos) |
| 04　拍攝與動態 | [媒體拍攝](Assets/FunCourt/Scripts/MediaCapture.cs) · [雲端設定](Cloud/README.md) |
| 05　AR 到訪 | [圖卡追蹤](Assets/FunCourt/Scripts/ArVisitController.cs) · [3D 徽章](Assets/FunCourt/Scripts/VisitModel.cs) · [列印圖卡，寬 18 公分](Docs/AR-Target.pdf) |
| 06　主場景與整合 | [首頁與導覽列 Prefabs](Assets/FunCourt/Prefabs) · [操作流程](Assets/FunCourt/Scripts/ExploreView.cs) |

個別匯出可選 **Fun Court → Export**。重新組裝後，選 **Fun Court → Validate assembled project** 檢查場景、圖卡及地點資料。

## 手機版

安裝 Android Build Support、SDK、NDK 與 OpenJDK，切換 Android 平台後選 **Fun Court → Build Android APK**。輸出位於 `Builds/FunCourt-0.3.2.apk`。支援目標為 Android 8 以上 ARM64，圖卡互動需支援 ARCore。

- GPS 可改用指定區域。依直線距離排序，每個合格地點的抽中機率相同。64 筆費用待確認，預算嚴格時可關閉未知費用。
- 「不喜歡」需本人按兩次確認。個人清單在手機分開保存，恢復前不參與抽選。暫無跨裝置會員同步。
- 公開原始碼預設只存本機草稿。手機 GPS、圖卡辨識、錄影與跨裝置發布仍待實機驗證。

[地點及照片來源](DataSources/README.md) · [照片署名](DataSources/photo-sources.json) · [字型授權](Assets/FunCourt/Resources/FONT-LICENSE.txt) · 地圖 © [OpenStreetMap 貢獻者](https://www.openstreetmap.org/copyright)

## Q&A

**一定要印海報才能玩 AR 嗎？**

不用。選「開啟附近 AR」，走到已收錄的地點附近即可。想讓徽章跟著海報轉動，再選「改用圖卡辨識」。

**AR 和地圖各有什麼用？**

地圖幫你決定去哪裡。到現場後，可以把地點徽章和實景一起拍下來，留下照片或短片。

**靠近兩個地點時，會顯示哪一個？**

顯示 150 公尺內最近、且你沒有排除的地點。從地點頁開啟時，只看那個地點。GPS 模式不辨識路牌、店家招牌或吉祥物。

**附近沒資料，或不想開定位怎麼辦？**

找地點可以手選區域、調整距離。GPS 到訪只用手機當下的位置，手選區域不會觸發徽章。

**抽選是怎麼算的？**

先按距離、興趣和預算篩選，排除「不喜歡」，再從剩下的地點等機率抽一個。例如有 4 個候選，排除 1 個後，其餘 3 個各有三分之一的機會。沒有合格地點時就提示調整條件。

**「不喜歡」是誰決定的？**

由使用者按鈕確認，沒有使用 LLM。排除後不再出現在候選、抽選或附近 AR。到「我的 → 管理不喜歡清單」即可恢復。

**資料庫和會員系統在哪裡？**

[67 筆地點資料](Assets/FunCourt/Resources/places.json)隨 App 提供。收藏和排除清單依本機使用者分開儲存。可在同一支手機切換清單，尚未提供雲端會員登入和跨手機同步。

**Unity 按 Play 只有天空怎麼辦？**

停止播放，選「Fun Court → 開啟主場景並播放」。若剛匯入個人套件，請確認已備齊六個模組，或直接開啟完整專案。
