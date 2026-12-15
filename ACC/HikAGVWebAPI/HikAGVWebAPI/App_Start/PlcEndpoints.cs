using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;

namespace HikAGVWebAPI.App_Start
{
    /// <summary>一顆 PLC 的連線設定（T31）：編號對應 oPortPlc.PlcNo，站號為 MX Component Logical Station Number（非 IP）。</summary>
    public sealed class PlcEndpoint
    {
        public int No { get; }
        public string Name { get; }
        public int StationNumber { get; }
        /// <summary>三色燈用的站號；PLC 清單一律與 StationNumber 相同（共用一條連線），只有舊設定檔可能不同。</summary>
        public int LampStationNumber { get; }
        /// <summary>CPU 運行狀態 word 位址（T30）；空白＝不檢查。</summary>
        public string RunStatusAddress { get; }

        public PlcEndpoint(int no, int stationNumber, string runStatusAddress, string name = null, int? lampStationNumber = null)
        {
            No = no;
            StationNumber = stationNumber;
            RunStatusAddress = runStatusAddress;
            Name = name;
            LampStationNumber = lampStationNumber ?? stationNumber;
        }

        public override string ToString() => $"PLC {No}{(string.IsNullOrWhiteSpace(Name) ? "" : "（" + Name.Trim() + "）")} 站號 {StationNumber}";
    }

    /// <summary>PLC 清單與設定問題說明。</summary>
    public sealed class PlcEndpointSet
    {
        public IReadOnlyList<PlcEndpoint> Endpoints { get; }
        public IReadOnlyList<string> Warnings { get; }

        public PlcEndpointSet(IReadOnlyList<PlcEndpoint> endpoints, IReadOnlyList<string> warnings)
        {
            Endpoints = endpoints;
            Warnings = warnings;
        }
    }

    /// <summary>決定要連哪幾顆 PLC，以及 oPortPlc 的站點屬於哪一顆（T31）。</summary>
    public static class PlcEndpointResolver
    {
        /// <summary>舊設定檔、舊資料表與設定檔 SensorMap 備援都屬於 PLC 1（迅得）。</summary>
        public const int DefaultPlcNo = 1;

        /// <summary>
        /// 讀設定檔 SectionPlc；整段缺失（舊設定檔）或格式錯誤時，沿用 SensorClear／LampOutput 的單一 StationNumber。
        /// </summary>
        public static PlcEndpointSet Load(Configuration config)
        {
            var sensor = (config.GetSection(nameof(SectionSensorClear)) as SectionSensorClear)?.SensorClearSettings;
            var lamp = (config.GetSection(nameof(SectionLampOutput)) as SectionLampOutput)?.LampOutputSettings;
            int legacyStation = sensor?.StationNumber ?? lamp?.StationNumber ?? 1;
            var legacy = new PlcEndpoint(DefaultPlcNo, legacyStation, sensor?.RunStatusAddress ?? "", null, lamp?.StationNumber ?? legacyStation);

            List<PlcEndpoint> configured;
            try
            {
                var raw = config.GetSection(nameof(SectionPlc));
                var section = raw as SectionPlc;
                if (raw != null && section == null)
                {
                    // .NET 對未宣告的區段回傳 DefaultSection、不丟例外，整段會被默默忽略
                    return SinglePlc(legacy, "設定檔有 SectionPlc 但 configSections 漏了宣告");
                }
                configured = section?.Plcs.Cast<PlcElement>()
                    .Select(e => new PlcEndpoint(e.No, e.StationNumber, e.RunStatusAddress, e.Name))
                    .ToList();
            }
            catch (ConfigurationErrorsException ex)
            {
                // 設定打錯不可拖垮 ACC 啟動，也不可讓既有 PLC 1 停止監控
                return SinglePlc(legacy, $"SectionPlc 設定錯誤（{ex.Message}）");
            }

            return Resolve(configured, legacy);
        }

        private static PlcEndpointSet SinglePlc(PlcEndpoint legacy, string reason, IEnumerable<string> others = null)
            => new PlcEndpointSet(new[] { legacy },
                (others ?? new string[0]).Concat(new[] { $"{reason}，只連單一 PLC（站號 {legacy.StationNumber}），其他 PLC 的站點不運作" }).ToList());

        /// <summary>檢查清單；編號或站號重複時保留第一筆（兩個編號指到同一站號會讓位址重複檢查失效），
        /// 但一律先處理 No=1，避免其他項目的筆誤擠掉 B1 所在的 PLC 1。沒有可用項目時用 legacy。</summary>
        public static PlcEndpointSet Resolve(IEnumerable<PlcEndpoint> configured, PlcEndpoint legacy)
        {
            var endpoints = new List<PlcEndpoint>();
            var warnings = new List<string>();

            foreach (var plc in (configured ?? new PlcEndpoint[0]).OrderBy(p => p.No == DefaultPlcNo ? 0 : 1))
            {
                string problem =
                    plc.No <= 0 ? "編號 No 必須大於 0"
                    : plc.StationNumber < 0 ? "站號 StationNumber 不可為負數"
                    : endpoints.Any(e => e.No == plc.No) ? "編號 No 重複"
                    : endpoints.Any(e => e.StationNumber == plc.StationNumber) ? "站號 StationNumber 與其他 PLC 重複"
                    : null;
                if (problem != null)
                {
                    warnings.Add($"SectionPlc 略過 {plc}：{problem}");
                    continue;
                }
                endpoints.Add(plc);
            }

            if (endpoints.Count == 0)
            {
                return SinglePlc(legacy, "設定檔沒有可用的 SectionPlc 清單", warnings);
            }

            var first = endpoints.FirstOrDefault(e => e.No == DefaultPlcNo);
            if (first == null)
            {
                warnings.Add($"SectionPlc 沒有 No={DefaultPlcNo}：PlcNo={DefaultPlcNo} 的站點不會運作");
            }
            else if (first.StationNumber != legacy.StationNumber || first.StationNumber != legacy.LampStationNumber)
            {
                warnings.Add($"SectionPlc 的 {first} 與 SensorClearSettings（{legacy.StationNumber}）／LampOutputSettings（{legacy.LampStationNumber}）的 StationNumber 不同，以 SectionPlc 為準，請確認");
            }

            string oldRunStatus = legacy.RunStatusAddress?.Trim();
            if (first != null && !string.IsNullOrEmpty(oldRunStatus)
                && !string.Equals(oldRunStatus, first.RunStatusAddress?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"SectionPlc 的 {first} RunStatusAddress=\"{first.RunStatusAddress}\" 與 SensorClearSettings（{oldRunStatus}）不同，以 SectionPlc 為準，請確認");
            }

            return new PlcEndpointSet(endpoints, warnings);
        }

        /// <summary>
        /// 取出屬於 plcNo 的列。PlcNo 為 null（DB 尚無此欄位）視為 PLC 1。
        /// PlcNo 不在設定清單的啟用站：略過並提示，不可改由其他 PLC 代讀（同位址在另一顆是別的點位，會誤清庫位）。
        /// 提示只由編號最小的 PLC 回報，避免每顆各記一次。
        /// </summary>
        public static List<oPortPlcModel> SelectRows(IEnumerable<oPortPlcModel> rows, int plcNo, ICollection<int> knownPlcNos, out List<string> warnings)
        {
            warnings = new List<string>();
            var all = (rows ?? new oPortPlcModel[0]).Where(r => r != null).ToList();

            if (plcNo == knownPlcNos.Min())
            {
                if (all.Count > 0 && all.All(r => r.PlcNo == null))
                {
                    warnings.Add($"oPortPlc 沒有 PlcNo 欄位，全部站點視為 PLC {DefaultPlcNo}，請執行 Deploy_oPortPlc_ABBuilding1F.sql");
                }

                foreach (var row in all.Where(r => !knownPlcNos.Contains(r.PlcNo ?? DefaultPlcNo) && (IsYes(r.SensorUseFlag) || IsYes(r.LampUseFlag))))
                {
                    warnings.Add($"oPortPlc {row.StationNo?.Trim()} 的 PlcNo={row.PlcNo ?? DefaultPlcNo} 不在設定檔 SectionPlc，略過該站（sensor 與三色燈都不運作）");
                }
            }

            return all.Where(r => (r.PlcNo ?? DefaultPlcNo) == plcNo).ToList();
        }

        private static bool IsYes(string flag) => string.Equals(flag?.Trim(), "Y", StringComparison.OrdinalIgnoreCase);
    }
}
