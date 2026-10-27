using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SCP.Helpers;
using SCP.Models;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace SCP.Controllers
{
    // 整個 controller 需登入：RegisterLot／ClearLot／Release 等會改 oPort／oNeed 的 API 只給 Dispatch 頁面用，不開放匿名
    [Authorize]
    public class DispatchController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly agvDB_1400004Context _DBContext;
        public DispatchController(IConfiguration configuration, agvDB_1400004Context DBContext)
        {
            _DBContext = DBContext;
            _configuration = configuration;

        }
        public IActionResult Index()
        {
            var areas = _configuration.GetSection("Area").Get<Dictionary<string, string>>();
            var areaList = new List<SelectListItem>();
            IEnumerable<KeyValuePair<string, string>> filterAreas = areas;
            string groupId = User.FindFirst(ClaimTypes.Role)?.Value;
            string userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // 使用路線權限過濾區域（新機制）
            var userRoutes = _DBContext.pUserRoute
                .Where(ur => ur.UserId == userId)
                .Join(_DBContext.pRoute.Where(r => r.ControlFlag == "Y"),
                      ur => ur.RouteId,
                      r => r.RouteId,
                      (ur, r) => r)
                .ToList();

            // 儲存允許的起點區域（用於過濾派送起點）
            List<string> allowedSourceAreas = new List<string>();
            // 儲存允許的所有區域（包含起點和終點，用於樓層過濾）
            List<string> allowedAllAreas = new List<string>();

            if (userRoutes.Any())
            {
                // 使用者有設定路線權限，使用新機制
                // 只取得「一般派送」(DISPATCH) 路線的起點區域作為可選派送區域
                // RELEASE 類型路線不顯示在派送頁面
                allowedSourceAreas = userRoutes
                    .Where(r => !string.IsNullOrEmpty(r.SourceAreas) && 
                                (r.DispatchMode == "DISPATCH" || string.IsNullOrEmpty(r.DispatchMode)))
                    .SelectMany(r => r.SourceAreas.Split(',').Select(a => a.Trim()))
                    .Distinct()
                    .ToList();

                // 取得所有路線的起點區域，用於樓層過濾
                // 注意：只使用 SourceAreas，不包含 TargetAreas
                // 這樣使用者只能看到他可以操作的樓層，而不是所有相關樓層
                allowedAllAreas = allowedSourceAreas.ToList();


            // ★★★ 新增：計算允許的 Release 區域 ★★★
            List<string> allowedReleaseAreas = new List<string>();
            if (userRoutes.Any())
            {
                allowedReleaseAreas = userRoutes
                    .Where(r => !string.IsNullOrEmpty(r.SourceAreas) && r.DispatchMode == "RELEASE")
                    .SelectMany(r => r.SourceAreas.Split(',').Select(a => a.Trim()))
                    .Distinct()
                    .ToList();
            }

            // 將權限資訊傳遞給前端
            ViewBag.AllowedSourceAreas = allowedSourceAreas;
            ViewBag.AllowedReleaseAreas = allowedReleaseAreas; // 新增

            // 只使用「一般派送」起點區域過濾派送區域選單
            filterAreas = areas.Where(item => allowedSourceAreas.Contains(item.Value));
            }
            else
            {
                // 使用者無路線權限設定，使用舊的 switch-case 邏輯（相容舊資料）
                switch (groupId)
                {
                    case "2":
                        filterAreas = areas.Where(item => item.Value == "A");
                        break;
                    case "5":
                    case "6":
                        // 群組 5、6 原本對應舊專案的 F 區與 C、D 區，一廠派送選單沒有這些區域
                        filterAreas = Enumerable.Empty<KeyValuePair<string, string>>();
                        break;
                }
                // 舊機制：所有區域都是允許的
                allowedAllAreas = filterAreas.Select(a => a.Value).ToList();
            }

            foreach (var item in filterAreas)
            {
                areaList.Add(new SelectListItem { Value = item.Value, Text = item.Key });
            }

            ViewBag.AreaList = areaList;
            ViewBag.Site = _DBContext.oPort.Where(p => p.UseFlag == "Y").Select(p => new SelectListItem { Value = p.StationNo, Text = p.MachineName });
            ViewBag.Role = groupId;

            // 樓層選擇器 - 從 FloorSettings 設定動態讀取
            var floorSettings = _configuration.GetSection("FloorSettings").GetChildren();
            
            // 建立樓層區域對應字典
            var floorArea = floorSettings.ToDictionary(
                x => x.Key,
                x => x.GetSection("Areas").Get<string[]>() ?? Array.Empty<string>()
            );
            
            // 樓層顯示名稱對應
            var floorDisplayNames = floorSettings.ToDictionary(
                x => x.Key,
                x => x.GetSection("DisplayName").Value ?? x.Key
            );
            
            // 根據路線權限過濾樓層（只使用起點區域）
            var allowedAreasSet = allowedAllAreas.Any() ? allowedAllAreas.ToHashSet() : filterAreas.Select(a => a.Value).ToHashSet();
            var filteredFloorArea = new Dictionary<string, string[]>();
            var filteredFloorList = new List<SelectListItem>();

            foreach (var floor in floorArea)
            {
                // 檢查該樓層的區域是否有使用者可用的區域
                var matchedAreas = floor.Value.Where(a => allowedAreasSet.Contains(a)).ToArray();
                if (matchedAreas.Any())
                {
                    filteredFloorArea[floor.Key] = matchedAreas;
                    // 使用 FloorSettings 中的 DisplayName 作為顯示文字
                    var displayName = floorDisplayNames.ContainsKey(floor.Key) ? floorDisplayNames[floor.Key] : floor.Key;
                    filteredFloorList.Add(new SelectListItem { Value = floor.Key, Text = displayName });
                }
            }

            ViewBag.FloorList = filteredFloorList;
            ViewBag.FloorArea = filteredFloorArea;
            
            // 設定預設樓層（使用者可用的第一個樓層）
            ViewBag.DefaultFloor = filteredFloorList.FirstOrDefault()?.Value ?? "";

            // 傳遞路線資訊給前端（用於驗證完整路線）
            ViewBag.UserRoutes = userRoutes.Select(r => new {
                r.RouteId,
                r.RouteName,
                r.SourceAreas,
                r.TargetAreas
            }).ToList();
            
            // 傳遞路線 ID 清單（用於前端權限過濾，如 V Cut 物料權限）
            ViewBag.UserRouteIds = userRoutes.Select(r => r.RouteId).ToList();

            // 物料登記畫面是否顯示「貨架條碼」欄位（預設 true 顯示；關閉時前端隱藏欄位、送出固定帶 -1 哨兵值通過後端必填驗證）
            ViewBag.ShowRackIdField = _configuration.GetValue("MyConfig:ShowRackIdField", true);

            // 地圖可點選區域與回送區（前端 window.areaRules）
            // 鍵名明確寫成 camelCase：本專案 JSON 序列化不轉換大小寫，前端以 camelCase 讀取
            var areaRules = new AreaRuleProvider(_configuration);
            ViewBag.AreaRules = new
            {
                registerAreas = areaRules.RegisterAreas,
                releaseAreas = areaRules.ReleaseAreas,
                clickableAreas = areaRules.ClickableAreas,
                dispatchRoutes = areaRules.DispatchRoutes
            };

            return View();
        }

        public IActionResult UpdateDispatch()
        {
            ViewBag.Dispatchs = _DBContext.oRequire
                .ToList()
                .Select(item => new
                {
                    item.TaskDateTime,
                    item.BeginStation,
                    item.EndStation,
                    WorkOrder = item.WorkOrder.Split('^').Length > 3 ? item.WorkOrder.Split('^')[3] : string.Empty,
                    TaskType = item.TaskSource == "CROSS_FLOOR_DISPATCH" ? "跨樓層預調度" : item.TaskSource == "IDLE_RETURN" ? "歸位" : "一般搬運",
                    Status = item.AssignFlag == "Y" && item.OkFlag == "R" ? "執行中" : item.AssignFlag == "Y" ? "已派車" : item.AssignFlag == "C" ? "取消" : "異常",
                    TextColor = item.AssignFlag == "Y" && item.OkFlag == "R" ? "text-primary" : item.AssignFlag == "Y" ? "text-success" : item.AssignFlag == "C" ? "text-secondary" : "text-danger"
                });
            ViewBag.Role = User.FindFirst(ClaimTypes.Role)?.Value;
            return PartialView("_DispatchPartial");
        }

        public IActionResult InsertoNeed([FromBody] Dictionary<string, string> need)
        {

            string objStation = need["BegingStation"];
            string endStation = need["EndStation"];
            string rackId = need["RackId"];
            string workOrder = need["WorkOrder"];
            string assignFlag = "";

            // 修正：當 WorkOrder 為空時，從起點站的 oPort 表讀取
            // 這是為了處理工廠1樓層（FHT1-1F, FHT1-3F）隱藏 WorkOrder 欄位的情況
            if (string.IsNullOrEmpty(workOrder))
            {
                workOrder = _DBContext.oPort
                    .Where(p => p.StationNo == objStation)
                    .FirstOrDefault()?.WorkOrder ?? "";
            }
            // 移除 ^DONE 加工完成標記：只用於派送判斷，不可經 oMission 帶到中光電 Mapping 的 itemCode
            workOrder = WorkOrderMarker.Strip(workOrder);

            // AreaRules.DispatchRoutes 列管的起點區（R2 E→Z、R3 B→P）：後端檢查起點有貨、終點為允許目的區的空位
            // 其他區域（A→K、L→B）維持原流程，不做以下檢查
            var areaRules = new AreaRuleProvider(_configuration);
            var sourceArea = string.IsNullOrEmpty(objStation) ? "" : objStation.Substring(0, 1).ToUpper();
            if (areaRules.IsDispatchRouteArea(sourceArea))
            {
                var rejectMessage = ValidateDispatchRoute(areaRules, sourceArea, objStation, endStation);
                if (rejectMessage != null)
                {
                    LogMgt.Logger?.Warn($"[InsertoNeed] 拒絕派送：ObjStation={objStation}, EndStation={endStation}, 原因={rejectMessage}");
                    return BadRequest(new { message = rejectMessage });
                }
            }

            if (string.IsNullOrEmpty(endStation)) return BadRequest(new { message = "暫存區無空架" });

            string sql = "INSERT INTO oNeed (ObjStation,RackId,WorkOrder,EndStation,TaskSource,TaskDateTime,AssignFlag) VALUES({0},{1},{2},{3},{4},{5},{6})";
            try
            {
                _DBContext.Database.ExecuteSqlRaw(sql, objStation, rackId, workOrder, endStation, "Web", DateTime.Now.ToString("yyyyMMddHHmmssffffff"), assignFlag);
            }
            catch (Exception ex)
            {
                // 維持原流程（仍回 Ok），僅補記錄以免寫入失敗無跡可查
                LogMgt.Logger?.Warn($"[InsertoNeed] 寫入 oNeed 失敗：ObjStation={objStation}, EndStation={endStation}, Error={ex.Message}");
            }

            return Ok();
        }

        /// <summary>
        /// DispatchRoutes 人工派送檢查；通過回傳 null，否則回傳給操作人員看的原因。
        /// </summary>
        private string? ValidateDispatchRoute(AreaRuleProvider areaRules, string sourceArea, string objStation, string endStation)
        {
            var targetAreas = areaRules.GetDispatchTargets(sourceArea);
            var targetLabel = string.Join("、", targetAreas.Select(areaRules.GetAreaLabel));

            if (string.IsNullOrEmpty(endStation))
            {
                return $"{targetLabel}沒有可放置的空位";
            }

            var source = _DBContext.oPort.FirstOrDefault(p => p.StationNo == objStation);
            if (source == null)
            {
                return $"起點 {objStation} 不存在";
            }
            if (source.HaveFlag != "3")
            {
                return $"起點 {objStation} 沒有物料，請重新選擇";
            }
            if (StationAvailability.IsPendingAsBegin(_DBContext, objStation))
            {
                return $"起點 {objStation} 已有進行中的派送任務";
            }

            var endArea = endStation.Substring(0, 1).ToUpper();
            if (!targetAreas.Contains(endArea))
            {
                return $"終點 {endStation} 不在可派送區域（{targetLabel}）";
            }

            var target = _DBContext.oPort.FirstOrDefault(p => p.StationNo == endStation);
            if (target == null)
            {
                return $"終點 {endStation} 不存在";
            }
            if (!StationAvailability.IsEmptySlot(target))
            {
                return $"終點 {endStation} 已有貨架或不可使用，請重新選擇";
            }
            if (StationAvailability.IsPendingAsEnd(_DBContext, endStation))
            {
                return $"終點 {endStation} 已被其他任務指派，請重新選擇";
            }
            return null;
        }

        public IActionResult DeleteoNeed([FromBody] Dictionary<string, string> need)
        {
            string taskDateTime = need["taskDateTime"];

            try
            {
                using var transaction = _DBContext.Database.BeginTransaction();

                // 查詢被取消任務的 oMission（取得 ParentTaskDateTime 判斷關聯）
                var targetMission = _DBContext.oMission
                    .FirstOrDefault(m => m.TaskDateTime == taskDateTime);

                // 收集所有要取消的 TaskDateTime（含連動）
                var cancelList = new List<string> { taskDateTime };

                if (targetMission != null)
                {
                    if (!string.IsNullOrEmpty(targetMission.ParentTaskDateTime))
                    {
                        // 被取消的是預調度 → 連動取消其 MCS 父任務（MCS 先取消）
                        cancelList.Insert(0, targetMission.ParentTaskDateTime);
                    }

                    // 查詢以此任務為 Parent 的預調度任務（被取消的是 MCS → 連動取消預調度）
                    var childTasks = _DBContext.oMission
                        .Where(m => m.ParentTaskDateTime == taskDateTime)
                        .Select(m => m.TaskDateTime)
                        .ToList();
                    foreach (var childTDT in childTasks)
                    {
                        if (!cancelList.Contains(childTDT))
                            cancelList.Add(childTDT);
                    }
                }

                // 依序取消所有關聯任務（MCS 優先）
                foreach (var tdt in cancelList)
                {
                    _DBContext.oMission
                        .Where(m => m.TaskDateTime == tdt)
                        .ExecuteUpdate(setters => setters.SetProperty(m => m.OkFlag, "C"));

                    _DBContext.oRequire
                        .Where(r => r.TaskDateTime == tdt)
                        .ExecuteUpdate(setters => setters.SetProperty(r => r.OkFlag, "C"));
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DeleteoNeed] 取消任務失敗：TaskDateTime={taskDateTime}, Error={ex.Message}");
            }
            return Ok();
        }

        public IActionResult GetoNeed()
        {
            var result = _DBContext.oNeed;
            return Json(result);
        }

        /// <summary>
        /// 取得所有站點的最新資料（供前端即時查詢使用）
        /// </summary>
        [HttpGet]
        public IActionResult GetAllStations()
        {
            try
            {
                // 取得已有待處理任務的起點站，避免重複派送
                // 1. oNeed 中待處理的任務（AssignFlag 為空）
                var pendingFromONeed = _DBContext.oNeed
                    .Where(n => n.AssignFlag == null || n.AssignFlag == "")
                    .Select(n => n.ObjStation)
                    .ToList();

                // 2. oRequire 中進行中的任務（OkFlag 為空，表示尚未完成）
                var pendingFromORequire = _DBContext.oRequire
                    .Where(r => r.OkFlag == null || r.OkFlag == "" || r.OkFlag == "R")
                    .Select(r => r.BeginStation)
                    .ToList();

                // 3. oMission 中進行中的任務（OkFlag 為空或 R=執行中）
                var pendingFromOMission = _DBContext.oMission
                    .Where(m => m.OkFlag == null || m.OkFlag == "" || m.OkFlag == "Y" || m.OkFlag == "R")
                    .Select(m => m.BeginStation)
                    .ToList();

                // 合併所有進行中任務的起點站
                var allPendingBeginStations = pendingFromONeed
                    .Concat(pendingFromORequire)
                    .Concat(pendingFromOMission)
                    .Distinct()
                    .ToList();

                // 取得已有待處理任務的終點站，避免重複指派
                var pendingEndFromONeed = _DBContext.oNeed
                    .Where(n => n.AssignFlag == null || n.AssignFlag == "")
                    .Select(n => n.EndStation)
                    .ToList();

                var pendingEndFromORequire = _DBContext.oRequire
                    .Where(r => r.OkFlag == null || r.OkFlag == "" || r.OkFlag == "R")
                    .Select(r => r.EndStation)
                    .ToList();

                var pendingEndFromOMission = _DBContext.oMission
                    .Where(m => m.OkFlag == null || m.OkFlag == "" || m.OkFlag == "Y" || m.OkFlag == "R")
                    .Select(m => m.EndStation)
                    .ToList();

                // 合併所有進行中任務的終點站
                var allPendingEndStations = pendingEndFromONeed
                    .Concat(pendingEndFromORequire)
                    .Concat(pendingEndFromOMission)
                    .Distinct()
                    .ToList();

                // 合併所有不可選的站點（起點 + 終點）
                var allExcludedStations = allPendingBeginStations
                    .Concat(allPendingEndStations)
                    .Distinct()
                    .ToList();

                var stations = _DBContext.oPort
                    .Where(p => p.UseFlag == "Y" &&
                                !allExcludedStations.Contains(p.StationNo))  // 排除所有進行中任務的站點（起點和終點）
                    .Select(p => new
                    {
                        p.Area,
                        p.Port,
                        p.BgnToEnd,
                        Reserve = string.IsNullOrEmpty(p.BgnToEnd) ? "N" : "Y",  // 轉換 BgnToEnd 為 Reserve
                        p.StationNo,
                        p.Block,
                        p.HaveFlag,
                        p.WorkOrder,
                        p.RackId,
                        p.PutTime,
                        p.MachineName
                    })
                    .ToList()
                    .Select(p => new
                    {
                        p.Area,
                        p.Port,
                        p.BgnToEnd,
                        p.Reserve,
                        p.StationNo,
                        p.Block,
                        p.HaveFlag,
                        WorkOrder = WorkOrderMarker.Strip(p.WorkOrder),   // 畫面不顯示 ^DONE 標記
                        p.RackId,
                        p.PutTime,
                        p.MachineName
                    })
                    .ToList();

                return Json(stations);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "取得站點資料失敗", error = ex.Message });
            }
        }

        /// <summary>
        /// 登記帳料 - 在空架站點登記工單和貨架資訊
        /// </summary>
        [HttpPost]
        public IActionResult RegisterLot([FromBody] Dictionary<string, string> data)
        {
            try
            {
                string stationNo = data.ContainsKey("stationNo") ? data["stationNo"] : "";
                string workOrder = data.ContainsKey("workOrder") ? data["workOrder"] : "";
                string rackId = data.ContainsKey("rackId") ? data["rackId"] : "";

                if (string.IsNullOrEmpty(stationNo))
                {
                    return BadRequest(new { message = "請選擇站點" });
                }

                // 驗證：工單必填
                if (string.IsNullOrEmpty(workOrder))
                {
                    return BadRequest(new { message = "請輸入工單條碼" });
                }

                // 驗證：AreaRules.RackIdRequiredAreas 內的區域 RackId 必填
                var stationArea = stationNo.Substring(0, 1).ToUpper();
                if (new AreaRuleProvider(_configuration).IsRackIdRequired(stationArea) && string.IsNullOrEmpty(rackId))
                {
                    return BadRequest(new { message = "請輸入貨架條碼" });
                }

                // 檢查站點是否存在
                var port = _DBContext.oPort.FirstOrDefault(p => p.StationNo == stationNo);
                if (port == null)
                {
                    return BadRequest(new { message = "站點不存在" });
                }

                // 檢查該站點是否為待處理任務的終點（避免與 Release 回送任務衝突）
                var pendingAsEndTask = _DBContext.oNeed
                    .FirstOrDefault(n => n.EndStation == stationNo &&
                                         (n.AssignFlag == null || n.AssignFlag == "" || n.AssignFlag == "Y"));
                if (pendingAsEndTask != null)
                {
                    return BadRequest(new { message = $"此站點有待處理的回送任務（來自 {pendingAsEndTask.ObjStation}），請等待任務完成後再登記" });
                }

                // 檢查該站點是否為進行中任務的起點（不能修改有任務的站點物料）
                var hasPendingAsBegin =
                    _DBContext.oNeed.Any(n => n.ObjStation == stationNo && (n.AssignFlag == null || n.AssignFlag == "" || n.AssignFlag == "Y")) ||
                    _DBContext.oRequire.Any(r => r.BeginStation == stationNo && (r.OkFlag == null || r.OkFlag == "" || r.OkFlag == "R")) ||
                    _DBContext.oMission.Any(m => m.BeginStation == stationNo && (m.OkFlag == null || m.OkFlag == "" || m.OkFlag == "Y" || m.OkFlag == "R"));

                if (hasPendingAsBegin)
                {
                    return BadRequest(new { message = "此站點有進行中的派送任務，無法修改物料資訊" });
                }

                // 檢查站點狀態（僅記錄，不阻擋）
                if (port.HaveFlag != "0")
                {
                    // 站點不是空架，但仍允許覆蓋登記
                    // 可在此處記錄日誌
                }

                // 加工站區域（AreaRules:ProcessDoneAreas，例：迅得2/3/4）：人員加工後登記，附加 ^DONE 供 R2 自動派送判斷
                // 其他區域工單原樣保存（前置清理計畫 B6：不再增刪任何標記）
                if (new AreaRuleProvider(_configuration).IsProcessDoneArea(stationArea))
                {
                    // 條碼剛好是標記本身時，移除後沒有工單 → 視同未輸入（否則 R2 會派出無工單任務，中光電收不到 Mapping）
                    if (string.IsNullOrEmpty(WorkOrderMarker.Strip(workOrder)))
                    {
                        return BadRequest(new { message = "請輸入工單條碼" });
                    }
                    workOrder = WorkOrderMarker.MarkProcessDone(workOrder);
                }

                // 更新 oPort 表
                var putTimeStr = DateTime.Now.ToString("yyyyMMddHHmmssffffff");
                _DBContext.oPort
                    .Where(p => p.StationNo == stationNo)
                    .ExecuteUpdate(setters => setters
                        .SetProperty(p => p.HaveFlag, "3")           // 設為料盤
                        .SetProperty(p => p.WorkOrder, workOrder)     // 工單資訊
                        .SetProperty(p => p.RackId, rackId)           // 貨架編號
                        .SetProperty(p => p.PutTime, putTimeStr));    // 放置時間

                return Ok(new { message = "登記成功", stationNo = stationNo });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "登記失敗", error = ex.Message });
            }
        }

        /// <summary>
        /// 清除物料 - 將站點設為空架，清除工單和貨架資訊
        /// </summary>
        [HttpPost]
        public IActionResult ClearLot([FromBody] Dictionary<string, string> data)
        {
            try
            {
                string stationNo = data.ContainsKey("stationNo") ? data["stationNo"] : "";

                if (string.IsNullOrEmpty(stationNo))
                {
                    return BadRequest(new { message = "請選擇站點" });
                }

                // 檢查站點是否存在
                var port = _DBContext.oPort.FirstOrDefault(p => p.StationNo == stationNo);
                if (port == null)
                {
                    return BadRequest(new { message = "站點不存在" });
                }

                // 檢查該站點是否有進行中的派送任務（不能清除有任務的站點）
                var hasPendingTask =
                    _DBContext.oNeed.Any(n => n.ObjStation == stationNo && (n.AssignFlag == null || n.AssignFlag == "" || n.AssignFlag == "Y")) ||
                    _DBContext.oRequire.Any(r => r.BeginStation == stationNo && (r.OkFlag == null || r.OkFlag == "" || r.OkFlag == "R")) ||
                    _DBContext.oMission.Any(m => m.BeginStation == stationNo && (m.OkFlag == null || m.OkFlag == "" || m.OkFlag == "Y" || m.OkFlag == "R"));

                if (hasPendingTask)
                {
                    return BadRequest(new { message = "此站點有進行中的派送任務，無法清除物料" });
                }

                // 更新 oPort 表 - 清除物料資訊
                _DBContext.oPort
                    .Where(p => p.StationNo == stationNo)
                    .ExecuteUpdate(setters => setters
                        .SetProperty(p => p.HaveFlag, "1")      // 設為空板：清除物料時空平板留置原位，標 1 以免自動回送往此格疊板（RackId 仍清空）
                        .SetProperty(p => p.WorkOrder, "")      // 清除工單
                        .SetProperty(p => p.RackId, "")         // 清除貨架
                        .SetProperty(p => p.PutTime, ""));      // 清除放置時間

                return Ok(new { message = "清除成功", stationNo = stationNo });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "清除失敗", error = ex.Message });
            }
        }

        /// <summary>
        /// 標記空板 - 將站點從料盤(3)改為空板(1)，清除工單資訊
        /// </summary>
        [HttpPost]
        public IActionResult MarkEmptyTray([FromBody] Dictionary<string, string> data)
        {
            try
            {
                string stationNo = data.ContainsKey("stationNo") ? data["stationNo"] : "";

                if (string.IsNullOrEmpty(stationNo))
                {
                    return BadRequest(new { message = "請選擇站點" });
                }

                // 檢查站點是否存在
                var port = _DBContext.oPort.FirstOrDefault(p => p.StationNo == stationNo);
                if (port == null)
                {
                    return BadRequest(new { message = "站點不存在" });
                }

                // 檢查站點狀態是否為料盤
                if (port.HaveFlag != "3")
                {
                    return BadRequest(new { message = "站點狀態不是料盤，無法標記為空板" });
                }

                // 更新 oPort 表 - 標記為空板（保留 RackId）
                _DBContext.oPort
                    .Where(p => p.StationNo == stationNo)
                    .ExecuteUpdate(setters => setters
                        .SetProperty(p => p.HaveFlag, "1")      // 設為空板
                        .SetProperty(p => p.WorkOrder, ""));    // 清除工單（保留 RackId）

                return Ok(new { message = "標記成功", stationNo = stationNo });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "標記失敗", error = ex.Message });
            }
        }

        /// <summary>
        /// Release - 將空板回送到指定區域
        /// </summary>
        [HttpPost]
        public IActionResult Release([FromBody] Dictionary<string, string> data)
        {
            try
            {
                string stationNo = data.ContainsKey("stationNo") ? data["stationNo"] : "";

                if (string.IsNullOrEmpty(stationNo))
                {
                    return BadRequest(new { message = "請選擇站點" });
                }

                // 1. 取得站點區域
                var stationArea = stationNo.Length >= 1 ? stationNo.Substring(0, 1).ToUpper() : "";

                // ============================================
                // 權限檢查
                // ============================================
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {

                    // 2. 檢查是否有該區域的 Release 權限
                    // 邏輯：檢查使用者是否擁有「起點包含該區域」且「模式為 RELEASE」的路線權限
                    var hasPermission = _DBContext.pUserRoute
                        .Where(ur => ur.UserId == userId)
                        .Join(_DBContext.pRoute.Where(r => r.ControlFlag == "Y"),
                              ur => ur.RouteId,
                              r => r.RouteId,
                              (ur, r) => r)
                        .AsEnumerable() // 轉為記憶體操作以支援 Split
                        .Any(r => !string.IsNullOrEmpty(r.SourceAreas) &&
                                  r.DispatchMode == "RELEASE" &&
                                  r.SourceAreas.Split(',').Select(a => a.Trim()).Contains(stationArea));

                    if (!hasPermission)
                    {
                        // 若無設定任何 Release 權限，則假設開放所有（向前相容）
                        // 或者根據需求，若有設定 pUserRoute 但沒有 Release 權限，則禁止
                        // 這裡採取嚴格模式：如果使用者有設定任何路線權限，則必須明確擁有 Release 權限
                        var hasAnyRoute = _DBContext.pUserRoute.Any(ur => ur.UserId == userId);
                        if (hasAnyRoute)
                        {
                            return StatusCode(403, new { message = "您沒有此區域的回送權限" });
                        }
                    }
                }

                // 檢查站點是否存在
                var port = _DBContext.oPort.FirstOrDefault(p => p.StationNo == stationNo);
                if (port == null)
                {
                    return BadRequest(new { message = "站點不存在" });
                }

                // 檢查站點狀態是否為空板
                if (port.HaveFlag != "1")
                {
                    return BadRequest(new { message = "請先標記為空板" });
                }

                // 檢查是否已有待處理的派送任務（防止重複派送）
                var existingTask = _DBContext.oNeed
                    .FirstOrDefault(n => n.ObjStation == stationNo &&
                                         (n.AssignFlag == null || n.AssignFlag == ""));
                if (existingTask != null)
                {
                    return BadRequest(new { message = "此站點已有待處理的派送任務，終點：" + existingTask.EndStation });
                }

                // 取得已有待處理任務的終點站，避免重複指派到同一位置
                var pendingEndStations = _DBContext.oNeed
                    .Where(n => n.AssignFlag == null || n.AssignFlag == "")
                    .Select(n => n.EndStation)
                    .ToList();

                // 依 AreaRules.ReleaseRoutes 決定回送目的區（依設定順序找空位）
                var areaRules = new AreaRuleProvider(_configuration);
                var targetAreas = areaRules.GetReleaseTargets(stationArea);
                if (targetAreas.Count == 0)
                {
                    return BadRequest(new { message = "此區域未設定回送路線" });
                }

                oPort? emptySlot = null;
                foreach (var targetArea in targetAreas)
                {
                    emptySlot = _DBContext.oPort
                        .Where(p => p.Block == targetArea &&
                                    p.HaveFlag == "0" &&
                                    (p.BgnToEnd == null || p.BgnToEnd == "") &&
                                    p.UseFlag == "Y" &&
                                    !pendingEndStations.Contains(p.StationNo))
                        .OrderByDescending(p => p.Priority)
                        .ThenBy(p => p.Port)
                        .FirstOrDefault();

                    if (emptySlot != null) break;
                }

                if (emptySlot == null)
                {
                    return BadRequest(new { message = string.Join("、", targetAreas.Select(areaRules.GetAreaLabel)) + "沒有可放置的空位" });
                }

                // 建立派送任務 (oNeed) - 帶入起點站的 RackId
                string rackId = port.RackId ?? "";

                string sql = "INSERT INTO oNeed (ObjStation, RackId, WorkOrder, EndStation, TaskSource, TaskDateTime, AssignFlag) VALUES({0},{1},{2},{3},{4},{5},{6})";
                _DBContext.Database.ExecuteSqlRaw(sql,
                    stationNo,                                    // ObjStation (起點)
                    rackId,                                       // RackId (從起點站讀取)
                    "",                                           // WorkOrder (空板回送不帶工單)
                    emptySlot.StationNo,                          // EndStation (終點)
                    "Web",                                        // TaskSource
                    DateTime.Now.ToString("yyyyMMddHHmmssffffff"), // TaskDateTime
                    "");                                          // AssignFlag

                return Ok(new { message = "Release 成功", stationNo = stationNo, endStation = emptySlot.StationNo });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Release 失敗", error = ex.Message });
            }
        }
    }

}
