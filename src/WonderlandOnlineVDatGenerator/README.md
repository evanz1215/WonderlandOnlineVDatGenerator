# WonderlandOnlineVDatGenerator

Wonderland Online V.Dat 產生器 — 讀取 Item.Dat 計算版本號，產出對應伺服器的 V.Dat。

## 專案結構

```
WonderlandOnlineVDatGenerator/
├── VDatGenerator.csproj    (.NET 8 WPF)
├── App.xaml + App.xaml.cs  (暗色主題樣式)
├── MainWindow.xaml         (UI 界面)
├── MainWindow.xaml.cs      (邏輯)
└── VDatBuilder.cs          (核心編碼/解碼)
```

## 功能

- **選擇伺服器** → 下拉選單切換台服 / 港服 / 來源版本
- **選擇 Item.Dat** → 自動分析檔案大小、物品數量、版本字串
- **分析結果面板** — 顯示檔案大小、物品數（`fileSize / 451`）、版本號
- **Hex 預覽** — 顯示 V.Dat 的二進位結構分析
- **一鍵產生** — 自動備份既有檔案為 `.Bak`

## 支援的伺服器

| 伺服器 | Magic | Flags | 輸出檔名 | 遊戲路徑範例 |
|--------|-------|-------|----------|-------------|
| 台服 (Taiwan) | `WL` (0x57 0x4C) | 0x8B 0x05 | `V_tw.Dat` | `C:\Program Files (x86)\Chinesegamer\WLOnline` |
| 港服 (HK Rhodes) | `WR` (0x57 0x52) | 0xB1 0x04 | `V_WR.Dat` | `C:\Program Files\980x\WLROnline` |

## V.Dat 格式

所有伺服器使用相同的二進位結構，僅 magic bytes 和 flags 不同：

```
偏移   大小   說明
[0:2]  2B     Magic bytes（依伺服器不同）
[2:4]  2B     Flags（依伺服器不同）
[4]    1B     Payload length（版本字串長度）
[5]    1B     Random XOR key（隨機金鑰，1~255）
[6..]  nB     Version ^ key（XOR 加密的版本字串）
```

## 原理

官方客戶端 `aLogin.exe` 透過讀取 `Data\Item.Dat` 的檔案大小作為版本識別。
每筆物品記錄為 451 bytes，檔案大小即為 `物品數量 × 451`。

V.Dat 將此檔案大小以 ASCII 字串形式存放，並使用隨機 XOR 金鑰加密。

### 範例

| 伺服器 | Item.Dat 大小 | 版本字串 | 物品數量 |
|--------|-------------|---------|---------|
| 台服 | 2,897,675 bytes | `"2897675"` | 6,425 |
| 港服 | 3,446,091 bytes | `"3446091"` | 7,641 |
