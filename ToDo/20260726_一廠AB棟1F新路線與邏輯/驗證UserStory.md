# 驗證 User Story — 一廠 AB 棟 1F 新增搬運路線與邏輯

> 建立日期：2026-10-08｜依據：`spec.md` 驗收標準、`工作計畫.md`（2026-10-08 排程調整後）、`區域代碼對照表.md`、`中光電儲位API介接流程.md`
> 用途：各任務 Gate 3（Acceptance）逐項核對；完成一項就勾選並填驗證日期與證據。
> 站號（T1 草案）：中光電 A/B/C/D = O1/P1/Z1/D1；迅得 1 = B1（既有）；迅得 2～4 = E1～E3；迅得 5～7 = F1～F3。

## 狀態標記

| 標記 | 意義 |
|------|------|
| `[ ]` | 未驗證 |
| `[-]` | 驗證中 |
| `[x]` | 已通過 |
| `[!]` | 驗證失敗／阻塞 |
| `[?]` | 待外部確認（條件未定，先以 mock 或暫定值驗證） |

## 進度總覽

| 階段 | Story | 對應任務 | 情境數 | 已通過 | 狀態 |
|------|-------|---------|-------|-------|------|
| P0 | US-1 新貨架站點建置 | T1、T2、T3 | 5 | 4 | [-] |
| P1 | US-2 儲位設定頁維護新貨架 | T11 | 2 | 0 | [ ] |
| P1 | US-3 中光電貨架有貨自動派車（R1、R4） | T6、T25 | 9 | 8 | [-] |
| P1 | US-4 既有 M→K 自動派車不受影響 | T6 | 2 | 2 | [x] |
| P1 | US-5 人員派發 R2、R3 | T5、T7、T9、T10 | 5 | 0 | [ ] |
| P1 | US-6 搬運完成物料資料跟著走 | T20（T8 取消） | 4 | 1 | [-] |
| P1 | US-7 中光電儲位 API 同步 | T25、T13 | 6 | 3 | [-] |
| P1 | US-8 sensor 讀取擴充到新貨架 | T13 | 2 | 0 | [ ] |
| P1 | US-9 貨架狀態顏色顯示 | T14、T15 | 3 | 0 | [ ] |
| P2 | US-10 三色燈跟著貨架狀態變 | T16、T17、T18 | 5 | 4 | [-] |
| P2 | US-11 空搬偵測 | T19 | 3 | 2 | [-] |
| P2 | US-12 系統內全流程 | T20 | 4 | 1 | [-] |
| P3 | US-13 地圖正確顯示 AB 棟 | T4、T12 | 3 | 0 | [ ] |
| P3 | US-14 現場對測、聯測與上線 | T22、T23、T24 | 3 | 0 | [ ] |
| | **合計** | | **56** | **25** | |

---

## P0 基礎資料

### US-1 新貨架站點建置（T1、T2、T3）

> **身為**系統管理者，**我想要**把 AB 棟 11 個貨架建進系統，**以便**派車系統認得這些站點。

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [x] | 1-1 | 執行站點建置 SQL 後，oPort 新增 D1、E1～E3、F1～F3、O1、P1、Z1 共 10 筆；B1 沿用既有資料 | SQL 查詢 oPort，數量與 Block 都正確 | 2026-10-12 | 測試庫 agvDB_1400004_1：oPort 27→37 筆，D1/E3/F3/O1/P1/Z1 各區數量正確，既有 A/B/C/K/L/M 不變 |
| [x] | 1-2 | 同一支 SQL 連跑兩次，資料不重複、不報錯 | 跑兩次後再查 oPort，結果一樣 | 2026-10-12 | 第二次新增 0 筆、總數仍 37；全表 StationNo 重複查詢 0 筆 |
| [x] | 1-3 | 新 Block（D/E/F/O/P/Z）不跟既有 A/B/C/K/L/M 及電梯點 U～Y 衝突 | 比對對照表與 oPort | 2026-10-12 | `SCP.Tests/Config/AppSettingsAreaConfigTests.cs`（TestCategory=ABBuilding1F）5/5 通過：每個區域只屬一個樓層、單一字母、不與電梯點同名；測試庫 oPort Block 與 appsettings FloorSettings 一致 |
| [-] | 1-4 | ACC 判斷得出新站點在 1F | 檢查 `StationFloorMapping`；ACC Log 無樓層判斷錯誤 | 2026-10-12 | 設定已加 `D/E/F/O/P/Z:1F`，`ElevatorPathCalculator.GetFloor` 取站號首字查表、12 個鍵不重複；ACC Log 待測試環境派車時確認 |
| [x] | 1-5 | 座標、MapCode、地圖邊界先填暫定值 | 只確認欄位有值，不驗位置（P3 由 US-13 驗） | 2026-10-12 | `Deploy_oPort_ABBuilding1F.sql` 暫定座標 X 200000～209000、Y 196800，皆在 `AgvSetting:FHT1-1F` 邊界內；MapCode 沿用 1F `AA` |

---

## P1 核心派車、手動派任務、顏色顯示

### US-2 儲位設定頁維護新貨架（T11）

> **身為**現場操作人員，**我想要**在儲位設定頁看到並維護新貨架，**以便**手動修正貨架狀態。

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [ ] | 2-1 | 依樓層、區域篩選時，看得到 D/E/F/O/P/Z 六區的站點 | 操作 UI | | |
| [ ] | 2-2 | 可修改 HaveFlag、UseFlag、WorkOrder，存檔後寫入 DB | 操作 UI 後查 oPort | | |

### US-3 中光電貨架有貨自動派車（R1、R4；T6、T25 status 查詢）

> **身為**產線，**我希望**中光電 D/A 貨架一放上物料，系統就自動派 AGV 搬到迅得貨架，**以便**不需要人去下單。

| 狀態 | # | 情境 | 預期結果 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|------|---------|---------|---------|-----------|
| [-] | 3-1 | D1 Sensor ON（HaveFlag=1），status 回 code=0 與 itemCode；E 區有空位 | 補資料：D1 改 HaveFlag=3、WorkOrder=itemCode；派車：建一筆 oNeed，TaskSource=Auto，起點 D1，終點為 E 區空位，WorkOrder=itemCode | 單元測試＋測試環境查 oPort／oNeed | 2026-10-12 | 派車：Execute_R1SourceHaveFlag3WithWorkOrder_CarriesMaterialData；補資料：CgdWcsLinkTests.FillStatusOnce_D1為HaveFlag1_status成功_寫回工單（ACC `Update_oPortMaterial` 限定 HaveFlag='1'）；測試環境查 oPort／oNeed 待 T20（假中光電 Server） |
| [x] | 3-1b | D1 已補成 HaveFlag=3，但 E 區全滿 | 不再呼叫 status；E 區有空位時直接派車 | 單元測試（mock HTTP 呼叫次數） | 2026-10-12 | FillStatusOnce_D1為HaveFlag0或3_不呼叫status；R1 只認 3（AutoDispatchRoutes_R1OnlyHaveFlag3_R4OnlyHaveFlag1） |
| [x] | 3-2 | O1 Sensor ON（HaveFlag=1，空盤）、F 區有空位 | 不呼叫 status，直接建 oNeed（無工單） | 單元測試 | 2026-10-12 | FillStatusOnce_O1空盤不在StatusStations_不呼叫status；Execute_TwoRoutesSameRound_EachDispatchesIndependently（含 R4）；R4 只認 1 |
| [x] | 3-3 | E1～E3 有多個空位 | 依 Priority 由高到低、Port 由小到大取一個 | 單元測試 | 2026-10-12 | AutoDispatchRouteEngineTests.Execute_MultipleTargetSlots_PicksByPriorityThenPort |
| [x] | 3-4 | 目的區全滿，或空位都已被其他任務指派 | 不建任務、不拋例外，下一輪再試 | 單元測試 | 2026-10-12 | Execute_NoEmptyTargetSlot_…、Execute_TargetAlreadyAssignedAsEnd_…、Execute_TwoRoutesSharingTarget_SlotNotAssignedTwice |
| [x] | 3-5 | 起點已有進行中任務（oNeed/oRequire/oMission） | 不重複派車 | 單元測試 | 2026-10-12 | Execute_SourceHasPendingTask_ExcludesFromDispatch；M→K 快照 MToK_SourcePendingInNeedRequireOrMission_Excluded |
| [x] | 3-6 | HaveFlag 與登記狀態不一致（sensor 防呆） | 不派車，記 Warning Log | 單元測試＋查 Log | 2026-10-12 | Execute_SensorGuard…（來源 3 無工單、目的 0 有殘留）＋節流 10 分鐘 1 次；Log 寫入 C:\Logs\AMS（現場查 Log 待 T20） |
| [x] | 3-7 | （僅 R1）status 回 code≠0 或 itemCode 為空 | D1 維持 HaveFlag=1、不派車，記 Warning Log（10 分鐘節流），下一輪再查 | 單元測試（mock HTTP） | 2026-10-12 | FillStatusOnce_status回code2_不寫回_下一輪再查、_itemCode空_不寫回、_連線失敗_不寫回不拋例外；Warning 同站 10 分鐘節流（未另寫測試） |
| [x] | 3-8 | 規則設成 Enabled=false | 整條路線不派 | 單元測試 | 2026-10-12 | Execute_RouteDisabled_SkipsEntireRoute |

### US-4 既有 M→K 自動派車不受影響（T6 回歸）

> **身為**現場，**我要求**這次重構後，原本 M→K 的自動搬運行為完全不變。

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [x] | 4-1 | 與重構前相同的資料，派車結果一致 | 重構前先補行為測試，重構後重跑全綠 | 2026-10-12 | AutoDispatchLegacyMToKTests 8 個：重構前 8/8、重構後 8/8（commit 567d6aa 純搬移） |
| [x] | 4-2 | 既有測試全部通過 | 跑整套 SCP.Tests | 2026-10-12 | 96 個：88 通過、0 失敗、8 略過（T8/T19 骨架） |

### US-5 人員派發 R2、R3（T5、T7、T9、T10）

> **身為**現場人員，**我想要**在派送頁把迅得貨架上的物料派到中光電 C/B，**以便**依現場節奏送貨。

| 狀態 | # | 情境 | 預期結果 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|------|---------|---------|---------|-----------|
| [-] | 5-1 | 有權限的使用者開派送頁 | 看得到 E→Z（R2）、B→P（R3） | 操作 UI，比對 pRoute/pUserRoute | 2026-10-12 | T5 資料已建（admin 有 R2/R3 DISPATCH 權限，起點 E、B 皆在 `Area` 清單）；UI 待操作確認（T9 程式已完成） |
| [ ] | 5-2 | 沒有權限的使用者 | 看不到這兩條路線 | 換帳號操作 | | |
| [ ] | 5-3 | 選起點 E2 派送，Z1 是空的 | 建任務，終點自動選 Z1，WorkOrder 帶起點物料資料 | 查 oNeed | | |
| [-] | 5-4 | Z1 已有貨或已被指派 | 不建任務，畫面顯示明確原因 | 操作 UI | 2026-10-12 | 後端已擋（DispatchControllerManualDispatchTests：已有貨、已被指派、BgnToEnd、非允許區域皆回 400 附原因）；前端：終點自動選空位、無空位跳提示（T9）；後端 400 訊息以 alert 顯示，待操作確認 |
| [ ] | 5-5 | R2 的 E1～E3 有多筆物料可選 | 起點清單列出所有有貨站點，由人員自選；系統不排序、不預選 | 操作 UI | | 2026-10-08 定案：不做最舊優先 |

### US-6 搬運完成物料資料跟著走（T8 取消 → T20 驗證）

> 2026-10-12：ACC 既有回呼已實作——outbin `Update_oPortEmpty` 清空起點、end `Update_oPort` 寫入終點。以下情境改於 T20 測試環境／現場驗證；6-2～6-4 依 ACC 現有行為重新確認預期結果。

> **身為**系統，**我要**在 AGV 放下貨架時把物料資料從起點移到終點，**以便**畫面與 DB 反映貨的實際位置。

| 狀態 | # | 情境 | 預期結果 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|------|---------|---------|---------|-----------|
| [x] | 6-1 | 任務 end | 終點取得 RackId、WorkOrder，PutTime 更新；起點清空 | 單元測試＋測試環境查 oPort | 2026-10-20 | 本機整合：D1→E2 終點 WO-T20-R1C、PutTime=end 時間；outbin 後 D1 清空（HaveFlag 0） |
| [ ] | 6-2 | 起點資料已被清空 | 記 Warning Log，終點依現況更新 | 單元測試 | | |
| [ ] | 6-3 | 終點有殘留資料 | 覆寫並記 Warning Log | 單元測試 | | |
| [ ] | 6-4 | 轉寫途中 DB 出錯 | 記 Error Log，不留半套資料 | 單元測試 | | |

### US-7 中光電儲位 API 同步（T25、T13）

> **身為**中光電系統，**我需要**在貨架被取走、放上、清空時收到通知，**以便**兩邊物料資料一致。

| 狀態 | # | 情境 | 預期呼叫 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|------|---------|---------|---------|-----------|
| [-] | 7-1 | R1/R4 任務 outbin（貨架離開中光電） | POST `release` | mock HTTP 單元測試 | 2026-10-12 | 佇列：EnqueueRelease_中光電站_送出release並移出佇列；掛點 `CallBackAPI.UpdateOutBin` 待 T20 以假 Server 整合驗證 |
| [-] | 7-2 | R2/R3 任務 end（放到中光電） | POST `Mapping`，帶 itemCode | 同上 | 2026-10-12 | 佇列：EnqueueMapping_帶WorkOrder為itemCode；掛點 `CallBackAPI.UpdateEnd`（無工單記 Error）待 T20 整合驗證 |
| [-] | 7-3 | 中光電貨架 Sensor OFF | POST `release` | 同上 | 2026-10-12 | ScanOnce_OFF清空_觸發StockCleared供中光電release；Global.asax 掛 release 待 T20 整合驗證；D1/O1 PLC 位址待迅得 |
| [x] | 7-4 | 回傳 code=1 | release 視為成功；Mapping 記 Error Log 並通知人員，不自動 release 再 Mapping | 同上 | 2026-10-12 | ProcessDue_release回code1已釋放_視為成功、ProcessDue_Mapping回code1已佔用_不重試（記 Error） |
| [x] | 7-5 | Mapping／release 回傳 code=2 或逾時（單次 5 秒） | 背景隔 5s／15s／60s 重試，三次失敗記 Error Log；不卡住 RCS 回呼 | 同上＋量測回呼回應時間 | 2026-10-12 | ProcessDue_回code2_依5s15s60s重試_第四次失敗後放棄、_連線失敗或逾時_視同code2重試、_一筆重試中_不阻擋其他筆；回呼只排入佇列、由背景執行緒送出（回呼回應時間未實測，T20 補） |
| [x] | 7-6 | 我方 AGV 取貨：outbin 已清空 oPort 後 sensor 才 OFF | 只由 outbin 送一次 release；sensor 清空時因 oPort 已空而跳過；若時序顛倒重複送出，回 1 視為成功 | 同上 | 2026-10-12 | StockSensorLink 只清佔用中的庫位（ScanOnce_bitOFF但軟體已空_不清）＋release 回 1 視為成功 |

> 2026-10-08 定案：先以無認證實作，binCode 與 Base URL 放設定檔（暫定值）。驗證分兩層：單元測試用 mock HTTP；整合測試（US-12）連**假的中光電 Server**。實際連線於 US-14 聯測驗證。

### US-8 sensor 讀取擴充到新貨架（T13）

> **身為**系統，**我要**讀到新貨架的 sensor，**以便**自動派車與中光電同步有正確的觸發來源。

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [?] | 8-1 | 對應 PLC bit ON/OFF 後，該站 oPort HaveFlag 更新 | 先用暫定位址（M11 起）測，正式位址於 US-14 對測 | | 正式位址表待迅得提供（詢問 #2） |
| [ ] | 8-2 | 既有 B1（M10）行為不變 | 回歸測試 | | |

### US-9 貨架狀態顏色顯示（T14、T15）

> **身為**現場人員，**我想要**一眼從畫面顏色看出每個貨架的物料狀態。

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [ ] | 9-1 | 規格文件定好「狀態 ↔ 顏色」，經客戶確認 | 文件審閱 | | |
| [ ] | 9-2 | 地圖頁、儲位頁依 HaveFlag 等狀態顯示對應顏色 | 改 DB 狀態後看 UI 變色 | | |
| [ ] | 9-3 | 狀態改變後畫面自動更新 | SignalR 即時更新驗證 | | |

> 站點圖示的**位置**不在此驗（目前為暫定座標），延至 US-13。

---

## P2 三色燈與空搬偵測

### US-10 三色燈跟著貨架狀態變（T16、T17、T18）

> **身為**現場人員，**我想要**貨架旁的三色燈與系統狀態一致。

| 狀態 | # | 情境 | 預期結果 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|------|---------|---------|---------|-----------|
| [x] | 10-1 | 貨架狀態改變 | 寫入對應 PLC 位址一次 | IBitWriter mock 單元測試 | 2026-10-20 | RackStatusOutputManagerTests：先關兩燈再開目標燈 |
| [x] | 10-2 | 狀態沒變 | 不重複寫入 | 同上 | 2026-10-20 | 另每 30 輪全量重寫（PLC 重開機追上） |
| [x] | 10-3 | 寫入失敗 | 記 Warning Log，下一輪依最新狀態重寫 | 同上 | 2026-10-20 | 位址錯誤不影響其他站；連不上 PLC 才中止本輪 |
| [x] | 10-4 | 服務剛啟動 | 全部貨架寫一輪，燈號初始化 | 同上 | 2026-10-20 | ScanOnce_FirstRound 測試 |
| [?] | 10-5 | 燈號顏色與 SCP 畫面顏色一致 | 兩邊使用同一份狀態定義 | 實機於 US-14 對測 | | 位址表待迅得提供（詢問 #1） |

### US-11 空搬偵測（T19）

> **身為**維運人員，**我想要**AGV 到站時目的地 sensor 沒亮就記一筆 Log，**以便**追查是否有人介入。

| 狀態 | # | 情境 | 預期結果 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|------|---------|---------|---------|-----------|
| [x] | 11-1 | 任務完成，目的地 sensor ON | 不記錄 | 單元測試 | 2026-10-19 | ACC `EmptyTransferDetectionTests` Detect_TargetSensorOn_NoEmptyTransfer 通過 |
| [-] | 11-2 | 任務完成，目的地 sensor 非 ON | 記 Warning Log（任務號、起訖站、時間） | 單元測試＋查 Log | 2026-10-19 | 單元測試通過（連續 ConfirmCount 輪 OFF 才判定）；實際 Log 檔待 T20/T22 查 |
| [x] | 11-3 | 查不到目的站資料 | 記資料異常，不判成空搬 | 單元測試 | 2026-10-19 | 站號空 → InvalidStation、無 sensor → NoSensor，兩者皆不判定 |

> 2026-10-19：偵測改放 ACC 讀 PLC sensor（end 回呼會把 oPort 寫成有料，看 HaveFlag 無效）；目前只有 B1 有 sensor 可偵測。

> 不做畫面顯示（2026-07-26 確認）。

### US-12 系統內全流程（T20）

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [-] | 12-1 | R1、R4：sensor 登記 → 自動派車 → outbin 呼叫 release → 搬運 → end 轉寫物料 → 顏色與 PLC 輸出更新 | 測試環境模擬（中光電 API 連假的中光電 Server） | 2026-10-20 | R1：D1 HaveFlag=1 → 8 秒後 status 補 WO-T20-R1C → 派 D1→E2 一次 → outbin release CGD-D → end E2 寫工單；R4：O1→F3、release CGD-A；R5：A1/A2 滿時等待，A1 清空當秒派 F3→A1。⏳ sensor 以寫 DB 模擬（不連 PLC）；顏色／PLC 輸出待 T18 |
| [-] | 12-2 | R2、R3：~~人員派發~~ 自動派送（2026-10-19 改自動）→ 搬運 → end 轉寫物料並呼叫 Mapping | 同上 | 2026-10-20 | R3：B1→P1、Mapping CGD-B itemCode=LOT0005；R2：無 `^DONE` 的 E3 停留 6 分鐘未派，登記 `WO-T20-R2^DONE` 後 2 秒派 E2→Z1，Mapping CGD-C itemCode=WO-T20-R2（已去標記）。⏳ R3 前段 L→B 跨樓層未測；登記以 DB 模擬 RegisterLot 寫入；2026-10-27 另以 API 實打 RegisterLot 確認 `^DONE` 附加／不重複／純標記拒絕／非加工站原樣（API 實際未要求登入） |
| [ ] | 12-3 | 空搬情境有記 Log | 同上 | | 本機無 PLC（SensorClear 停用），無法整合驗證；單元測試已涵蓋（T19），留 T22 現場對測 |
| [x] | 12-4 | M→K 不受影響 | 同上 | 2026-10-20 | M2 有料 → 派 M2→K4（K1 有料、K2/K3 已被預約，正確跳過） |

> 2026-10-20 本機整合測試環境（使用者同意連本機測試庫）：ACC 副本（IIS Express，內建模擬 RCS；TestMode=true 擋外部推播、SensorClear 停用不連 PLC）＋ Dispatch 原始碼建置＋ SCP（環境變數開 R1～R5、輪詢 5 秒）＋假中光電 Server。模擬 RCS 只送 start/end，另以腳本補 outbin。測前 COPY_ONLY 整庫備份＋表格複本，測後還原 13 張表 checksum 與測前一致；pRoute/pUserRoute 保留部署結果（R5 路線）。

---

## P3 地圖校正、聯測、部署

### US-13 地圖正確顯示 AB 棟（T4、T12，等現場掃圖）

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [ ] | 13-1 | 1F 底圖含 AB 棟連廊與新貨架區，比例正確 | 看 UI | | |
| [ ] | 13-2 | 新站點依正式座標貼在正確位置 | 與 RCS 地圖比對 | | |
| [ ] | 13-3 | AGV 經過 AB 棟時即時位置正確，MapCode 反查無 NaN | 實機觀察 | | |

### US-14 現場對測、聯測與上線（T22、T23、T24）

| 狀態 | # | 驗收情境 | 驗證方式 | 驗證日期 | 證據／備註 |
|------|---|---------|---------|---------|-----------|
| [ ] | 14-1 | 與迅得對測 sensor 訊號、三色燈、斷線恢復後燈號自動追上 | 現場 | | |
| [ ] | 14-2 | 與中光電聯測 status、Mapping、release 實際交換 | 現場 | | |
| [ ] | 14-3 | 部署前 `/deployment-checklist` 5 項全數通過 | skill 報告 | | |

---

## 待外部確認對照

| 情境 | 等待內容 | 對象 | 來源 |
|------|---------|------|------|
| 8-1 | 新貨架 sensor 正式位址表 | 迅得 | 工作計畫詢問 #2 |
| 10-5 | 三色燈位址表與站號 | 迅得 | 工作計畫詢問 #1 |

## 驗證紀錄

| 日期 | 情境 | 結果 | 說明 |
|------|------|------|------|
| 2026-10-12 | 1-3、1-5 | 通過 | T3 設定檢查測試 5/5；SCP.Tests 全套 79 個：59 通過、0 失敗、20 略過（T6/T8/T19 未實作骨架） |
| 2026-10-12 | 1-1、1-2 | 通過 | 使用者同意連測試庫 DESKTOP-SVATTIQ/agvDB_1400004_1，SQL 連跑兩次：27→37 筆、第二次新增 0 筆 |
| 2026-10-12 | 驗證點 #1（P0→P1） | 通過 | P0 測試 5/5、全套 0 失敗；oPort 新 Block 與 appsettings、ACC StationFloorMapping 一致 |
| 2026-10-12 | 3-3～3-6、3-8、4-1、4-2 | 通過 | T6 規則引擎；SCP.Tests 96 個 88 通過 0 失敗 |
| 2026-10-12 | 1-4 | 部分 | 設定與程式比對完成，ACC Log 待測試環境確認 |
