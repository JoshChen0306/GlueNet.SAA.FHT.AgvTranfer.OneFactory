using System;
using System.Collections.Generic;
using System.Linq;

namespace HikAGVWebAPI.App_Start
{
    /// <summary>
    /// 多顆 PLC 的庫位 SENSOR 監控（T31）：一顆 PLC 一個 StockSensorLinkManager（各自執行緒、RUN 檢查與 Log），
    /// 其中一顆斷線或停機只影響自己的站點。
    /// </summary>
    public sealed class StockSensorLinkGroup
    {
        private readonly List<StockSensorLinkManager> _managers;

        /// <summary>任一顆 PLC 的站點因 Sensor OFF 清空時觸發（參數：StationNo）。</summary>
        public event Action<string> StockCleared;

        public StockSensorLinkGroup(IEnumerable<StockSensorLinkManager> managers)
        {
            _managers = managers.ToList();
            if (_managers.Count == 0)
            {
                throw new ArgumentException("至少需要一顆 PLC", nameof(managers));
            }

            foreach (var manager in _managers)
            {
                manager.StockCleared += stationNo => StockCleared?.Invoke(stationNo);
            }
        }

        public void Start() => _managers.ForEach(m => m.Start());

        /// <summary>先通知全部停止再逐一等待，等待前一顆時其他顆不會繼續掃描。</summary>
        public void Stop()
        {
            _managers.ForEach(m => m.RequestStop());
            _managers.ForEach(m => m.Stop());
        }

        /// <summary>登記空搬偵測：交給監控該目的站的 PLC；都沒有監控時由第一顆回覆（無 sensor／站號空白並記 Log）。</summary>
        public ArrivalWatchResult WatchArrival(string endStation, string taskCode, string beginStation, DateTime endTime)
        {
            var owner = _managers.FirstOrDefault(m => m.MonitorsStation(endStation)) ?? _managers[0];
            return owner.WatchArrival(endStation, taskCode, beginStation, endTime);
        }
    }

    /// <summary>多顆 PLC 的三色燈輸出（T31）：一顆 PLC 一個 RackStatusOutputManager，互不影響。</summary>
    public sealed class RackStatusOutputGroup
    {
        private readonly List<RackStatusOutputManager> _managers;

        public RackStatusOutputGroup(IEnumerable<RackStatusOutputManager> managers)
        {
            _managers = managers.ToList();
        }

        public void Start() => _managers.ForEach(m => m.Start());

        public void Stop()
        {
            _managers.ForEach(m => m.RequestStop());
            _managers.ForEach(m => m.Stop());
        }
    }
}
