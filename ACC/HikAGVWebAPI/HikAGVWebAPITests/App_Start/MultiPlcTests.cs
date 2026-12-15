using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HikAGVWebAPI.App_Start;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HikAGVWebAPITests.App_Start
{
    /// <summary>
    /// T31 ACC 支援兩顆 PLC（ToDo/20260726_一廠AB棟1F新路線與邏輯，spec.md AC-5b）。
    /// PLC 1＝迅得、PLC 2＝中光電；oPortPlc.PlcNo 決定站點屬於哪顆；每顆 PLC 只開一條連線（sensor 與三色燈共用）。
    /// </summary>
    [TestClass]
    public class MultiPlcTests
    {
        private static readonly int[] Plc12 = { 1, 2 };

        private static oPortPlcModel Row(string station, string sensor, int? plcNo, string useFlag = "Y", string lampUseFlag = "N",
            string green = null, string yellow = null, string red = null)
            => new oPortPlcModel
            {
                StationNo = station, SensorAddress = sensor, SensorUseFlag = useFlag, PlcNo = plcNo,
                LampGreen = green, LampYellow = yellow, LampRed = red, LampUseFlag = lampUseFlag,
            };

        private static SensorMappingLoad Sensors(int plcNo, params oPortPlcModel[] rows)
            => StockSensorLinkBootstrap.ResolveSensorMappings(() => rows.ToList(), "M10:B1", _ => false, plcNo, Plc12);

        // ── 點位依 PlcNo 分組 ───────────────────────────────

        [TestMethod]
        public void SensorMappings_SplitByPlcNo_SameAddressAllowedAcrossPlcs()
        {
            var rows = new[] { Row("B1", "M10", 1), Row("O1", "M10", 2), Row("P1", "M11", 2) };

            var plc1 = Sensors(1, rows);
            var plc2 = Sensors(2, rows);

            CollectionAssert.AreEqual(new[] { "B1" }, plc1.Mappings.Select(m => m.StationNo).ToArray());
            CollectionAssert.AreEqual(new[] { "O1", "P1" }, plc2.Mappings.Select(m => m.StationNo).ToArray());
            Assert.AreEqual(0, plc1.Warnings.Count + plc2.Warnings.Count);
        }

        [TestMethod]
        public void SensorMappings_DuplicateWithinSamePlc_KeepsFirstAndWarns()
        {
            var load = Sensors(2, Row("B1", "M10", 1), Row("O1", "M10", 2), Row("P1", "M010", 2));

            Assert.AreEqual("O1", load.Mappings.Single().StationNo);
            StringAssert.Contains(load.Warnings.Single(), "P1");
        }

        [TestMethod]
        public void LampMappings_SplitByPlcNo_SensorConflictOnlyWithinSamePlc()
        {
            // PLC 2 的燈 M10 與 PLC 1 的 sensor M10 是不同顆的點位，不算衝突
            var rows = new List<oPortPlcModel>
            {
                Row("B1", "M10", 1, lampUseFlag: "Y", green: "M200", yellow: "M201", red: "M202"),
                Row("O1", "M50", 2, lampUseFlag: "Y", green: "M10", yellow: "M201", red: "M202"),
            };

            var plc1 = RackStatusOutputBootstrap.ResolveLampMappings(() => rows, _ => false, 1, Plc12);
            var plc2 = RackStatusOutputBootstrap.ResolveLampMappings(() => rows, _ => false, 2, Plc12);

            Assert.AreEqual("B1", plc1.Mappings.Single().StationNo);
            Assert.AreEqual("O1", plc2.Mappings.Single().StationNo);
            Assert.AreEqual(0, plc1.Warnings.Count + plc2.Warnings.Count);
        }

        [TestMethod]
        public void SelectRows_ColumnMissing_AllRowsBelongToPlc1AndWarnOnce()
        {
            // 新版 ACC 先上線、DB 尚未加 PlcNo 欄位：B1 監控不可停擺
            var rows = new[] { Row("B1", "M10", null), Row("O1", "M11", null, useFlag: "N") };

            var plc1 = PlcEndpointResolver.SelectRows(rows, 1, Plc12, out var w1);
            var plc2 = PlcEndpointResolver.SelectRows(rows, 2, Plc12, out var w2);

            Assert.AreEqual(2, plc1.Count);
            Assert.AreEqual(0, plc2.Count);
            StringAssert.Contains(w1.Single(), "PlcNo");
            Assert.AreEqual(0, w2.Count);
        }

        [TestMethod]
        public void SelectRows_UnknownPlcNo_SkippedAndWarnedOnlyOnceForEnabledStation()
        {
            var rows = new[] { Row("B1", "M10", 1), Row("O1", "M11", 3), Row("P1", "M12", 3, useFlag: "N") };

            var plc1 = PlcEndpointResolver.SelectRows(rows, 1, Plc12, out var w1);
            PlcEndpointResolver.SelectRows(rows, 2, Plc12, out var w2);

            Assert.AreEqual("B1", plc1.Single().StationNo);
            StringAssert.Contains(w1.Single(), "O1");
            Assert.AreEqual(0, w2.Count, "同一警告不可每顆 PLC 各報一次");
        }

        [TestMethod]
        public void SensorMappings_OldConfigWithoutPlcList_Plc2StationsNotReadFromPlc1()
        {
            // 設定檔沒有 PLC 清單（只知道 PLC 1）時，PLC 2 的站略過，不可拿其位址去讀 PLC 1
            var rows = new List<oPortPlcModel> { Row("B1", "M10", 1), Row("O1", "M11", 2) };

            var load = StockSensorLinkBootstrap.ResolveSensorMappings(() => rows, "M10:B1", _ => false, 1, new[] { 1 });

            Assert.AreEqual("B1", load.Mappings.Single().StationNo);
            StringAssert.Contains(load.Warnings.Single(), "O1");
        }

        [TestMethod]
        public void SensorMappings_ConfigFallback_OnlyForPlc1()
        {
            Func<List<oPortPlcModel>> missing = () => throw new InvalidOperationException("208");

            var plc1 = StockSensorLinkBootstrap.ResolveSensorMappings(missing, "M10:B1", _ => true, 1, Plc12);
            var plc2 = StockSensorLinkBootstrap.ResolveSensorMappings(missing, "M10:B1", _ => true, 2, Plc12);

            Assert.AreEqual("B1", plc1.Mappings.Single().StationNo);
            Assert.AreEqual(0, plc2.Mappings.Count);
            Assert.IsFalse(plc2.Retry);
        }

        // ── PLC 清單設定 ─────────────────────────────────────

        private static readonly PlcEndpoint Legacy = new PlcEndpoint(1, 1, "SD203");

        [TestMethod]
        public void Resolve_NoList_UsesLegacySinglePlc()
        {
            var legacy = new PlcEndpoint(1, 5, "SD203", lampStationNumber: 6);

            var set = PlcEndpointResolver.Resolve(new PlcEndpoint[0], legacy);

            var only = set.Endpoints.Single();
            Assert.AreEqual(1, only.No);
            Assert.AreEqual(5, only.StationNumber);
            Assert.AreEqual(6, only.LampStationNumber);
        }

        [TestMethod]
        public void Resolve_TwoPlcs_KeepsBoth()
        {
            var set = PlcEndpointResolver.Resolve(new[] { new PlcEndpoint(1, 1, "SD203"), new PlcEndpoint(2, 2, "SD203") }, Legacy);

            CollectionAssert.AreEqual(new[] { 1, 2 }, set.Endpoints.Select(e => e.No).ToArray());
            Assert.AreEqual(0, set.Warnings.Count);
        }

        [TestMethod]
        public void Resolve_DuplicateNoOrStationNumber_KeepsFirstAndWarns()
        {
            // 兩個編號指到同一站號＝同一顆 PLC：位址重複檢查會失效，必須擋下
            var set = PlcEndpointResolver.Resolve(new[]
            {
                new PlcEndpoint(1, 1, "SD203"), new PlcEndpoint(1, 3, "SD203"), new PlcEndpoint(2, 1, "SD203"),
            }, Legacy);

            Assert.AreEqual(1, set.Endpoints.Single().No);
            Assert.AreEqual(1, set.Endpoints.Single().StationNumber);
            Assert.AreEqual(2, set.Warnings.Count);
        }

        [TestMethod]
        public void Resolve_Plc1StationDiffersFromLegacySetting_Warns()
        {
            // 客戶端合併設定檔時，原本的 StationNumber 與清單不一致 → 提示（以清單為準）
            var set = PlcEndpointResolver.Resolve(new[] { new PlcEndpoint(1, 1, "SD203") }, new PlcEndpoint(1, 3, "SD203"));

            Assert.AreEqual(1, set.Endpoints.Single().StationNumber);
            Assert.AreEqual(1, set.Warnings.Count);
        }

        private static PlcEndpointSet LoadConfig(string plcSectionDeclaration, string plcSection)
        {
            string path = Path.Combine(Path.GetTempPath(), "T31_" + Guid.NewGuid().ToString("N") + ".config");
            File.WriteAllText(path, $@"<?xml version=""1.0"" encoding=""utf-8"" ?>
<configuration>
  <configSections>
    <section name=""SectionSensorClear"" type=""HikAGVWebAPI.SectionSensorClear, HikAGVWebAPI""/>
    {plcSectionDeclaration}
  </configSections>
  <SectionSensorClear><SensorClearSettings Enable=""true"" StationNumber=""1"" SensorMap=""M10:B1"" RunStatusAddress=""SD203"" /></SectionSensorClear>
  {plcSection}
</configuration>", Encoding.UTF8);
            try
            {
                return PlcEndpointResolver.Load(ConfigurationManager.OpenMappedExeConfiguration(
                    new ExeConfigurationFileMap { ExeConfigFilename = path }, ConfigurationUserLevel.None));
            }
            finally
            {
                File.Delete(path);
            }
        }

        private const string PlcDeclaration = @"<section name=""SectionPlc"" type=""HikAGVWebAPI.SectionPlc, HikAGVWebAPI""/>";

        [TestMethod]
        public void Load_ConfigFileWithTwoPlcs_ParsesList()
        {
            var set = LoadConfig(PlcDeclaration, @"<SectionPlc>
                <add No=""1"" Name=""迅得"" StationNumber=""1"" RunStatusAddress=""SD203"" />
                <add No=""2"" Name=""中光電"" StationNumber=""2"" RunStatusAddress="""" />
              </SectionPlc>");

            Assert.AreEqual(2, set.Endpoints.Count);
            Assert.AreEqual("中光電", set.Endpoints[1].Name);
            Assert.AreEqual(2, set.Endpoints[1].StationNumber);
            Assert.AreEqual(2, set.Endpoints[1].LampStationNumber);
            Assert.AreEqual("", set.Endpoints[1].RunStatusAddress);
        }

        [TestMethod]
        public void Load_OldConfigFile_UsesSinglePlc()
        {
            var set = LoadConfig("", "");

            Assert.AreEqual(1, set.Endpoints.Single().StationNumber);
            Assert.AreEqual("SD203", set.Endpoints.Single().RunStatusAddress);
            Assert.AreEqual(1, set.Warnings.Count);
        }

        [TestMethod]
        public void Load_PlcSectionNotDeclared_UsesSinglePlcWithWarning()
        {
            // 現場合併設定只貼了 SectionPlc、漏了 configSections 宣告
            var set = LoadConfig("", @"<SectionPlc><add No=""2"" StationNumber=""2"" /></SectionPlc>");

            Assert.AreEqual(1, set.Endpoints.Single().No);
            StringAssert.Contains(set.Warnings.Single(), "configSections");
        }

        [TestMethod]
        public void Resolve_OtherPlcTypoUsesSameStation_Plc1Kept()
        {
            var set = PlcEndpointResolver.Resolve(new[] { new PlcEndpoint(2, 1, "SD203"), new PlcEndpoint(1, 1, "SD203") }, Legacy);

            Assert.AreEqual(1, set.Endpoints.Single().No);
            Assert.AreEqual(1, set.Warnings.Count);
        }

        [TestMethod]
        public void Resolve_RunStatusAddressDiffersFromLegacy_Warns()
        {
            var set = PlcEndpointResolver.Resolve(new[] { new PlcEndpoint(1, 1, "") }, Legacy);

            StringAssert.Contains(set.Warnings.Single(), "RunStatusAddress");
        }

        [TestMethod]
        public void Load_MalformedPlcList_FallsBackToSinglePlcWithWarning()
        {
            // 設定打錯不可拖垮 ACC 啟動，也不可讓 B1 停止監控
            var set = LoadConfig(PlcDeclaration, @"<SectionPlc><add No=""abc"" StationNumber=""1"" /></SectionPlc>");

            Assert.AreEqual(1, set.Endpoints.Single().No);
            Assert.AreEqual(1, set.Warnings.Count);
        }

        // ── 共用連線 ─────────────────────────────────────────

        private class FakePlc : IPlcDevice
        {
            private int _active;
            public int MaxConcurrency;
            public bool Offline { get; set; }
            public bool Disposed { get; private set; }
            public ApartmentState CreatedApartment { get; } = Thread.CurrentThread.GetApartmentState();
            public int CreatedThread { get; } = Thread.CurrentThread.ManagedThreadId;
            public HashSet<int> CallThreads { get; } = new HashSet<int>();
            public ConcurrentDictionary<string, bool> Bits { get; } = new ConcurrentDictionary<string, bool>();
            public short RunStatus { get; set; }
            public int StatusReads;
            public int WriteAttempts;
            public bool LastOpenFailed { get; private set; }

            private void Enter()
            {
                MaxConcurrency = Math.Max(MaxConcurrency, Interlocked.Increment(ref _active));
                CallThreads.Add(Thread.CurrentThread.ManagedThreadId);
                Thread.Sleep(1);
                LastOpenFailed = Offline;
                Interlocked.Decrement(ref _active);
            }

            public bool TryReadBit(string address, out bool on) { Enter(); Bits.TryGetValue(address, out on); return !Offline; }
            public bool TryReadWord(string address, out short value) { Enter(); Interlocked.Increment(ref StatusReads); value = RunStatus; return !Offline; }
            public bool TryWriteBit(string address, bool on) { Enter(); Interlocked.Increment(ref WriteAttempts); if (!Offline) Bits[address] = on; return !Offline; }
            public void Dispose() => Disposed = true;
        }

        [TestMethod]
        public void Pool_SameStation_SharesOneDeviceOnStaThreadAndSerializesCalls()
        {
            var pool = new PlcConnectionPool();
            var created = new List<FakePlc>();
            Func<IPlcDevice> factory = () => { var d = new FakePlc(); created.Add(d); return d; };

            using (var sensor = pool.Acquire(2, factory))
            using (var lamp = pool.Acquire(2, factory))
            {
                Task.WaitAll(
                    Task.Run(() => { for (int i = 0; i < 20; i++) sensor.TryReadBit("M10", out _); }),
                    Task.Run(() => { for (int i = 0; i < 20; i++) lamp.TryWriteBit("M200", true); }));

                var device = created.Single();
                Assert.AreEqual(ApartmentState.STA, device.CreatedApartment);
                Assert.AreEqual(1, device.MaxConcurrency);
                Assert.AreEqual(device.CreatedThread, device.CallThreads.Single());
                Assert.IsTrue(lamp.TryReadBit("M200", out bool on) && on);
            }
        }

        [TestMethod]
        public void Pool_DeviceClosedOnlyAfterLastLeaseReleased_ThenReacquireCreatesNew()
        {
            var pool = new PlcConnectionPool();
            var created = new List<FakePlc>();
            Func<IPlcDevice> factory = () => { var d = new FakePlc(); created.Add(d); return d; };
            var a = pool.Acquire(1, factory);
            var b = pool.Acquire(1, factory);

            a.Dispose();
            a.Dispose();   // 重複 Dispose 不可多扣一次
            Assert.IsFalse(created[0].Disposed);
            Assert.IsTrue(b.TryReadBit("M10", out _));
            Assert.IsFalse(a.TryReadBit("M10", out _), "已釋放的連線不可再讀");

            b.Dispose();
            Assert.IsTrue(created[0].Disposed);

            using (pool.Acquire(1, factory)) { }
            Assert.AreEqual(2, created.Count);
        }

        [TestMethod]
        public void Pool_DifferentStations_IndependentDevicesAndConnectionState()
        {
            var pool = new PlcConnectionPool();
            using (var plc1 = pool.Acquire(1, () => new FakePlc()))
            using (var plc2 = pool.Acquire(2, () => new FakePlc { Offline = true }))
            {
                Assert.IsTrue(plc1.TryReadBit("M10", out _));
                Assert.IsFalse(plc2.TryReadBit("M10", out _));
                Assert.IsFalse(plc1.LastOpenFailed);
                Assert.IsTrue(plc2.LastOpenFailed);
            }
        }

        [TestMethod]
        public void Pool_FactoryFails_ThrowsAndCanRetry()
        {
            var pool = new PlcConnectionPool();

            Assert.ThrowsException<InvalidOperationException>(() => pool.Acquire(1, () => throw new Exception("COM 未註冊")));
            using (var ok = pool.Acquire(1, () => new FakePlc()))
            {
                Assert.IsTrue(ok.TryReadBit("M10", out _));
            }
        }

        [TestMethod]
        public void Pool_OneStationCreationHangs_OtherStationStillAvailable()
        {
            var pool = new PlcConnectionPool { CreateTimeoutMs = 500 };
            using (var unblock = new ManualResetEventSlim(false))
            using (var started = new ManualResetEventSlim(false))
            {
                var hung = new FakePlc();
                var stuck = Task.Run(() => pool.Acquire(2, () => { started.Set(); unblock.Wait(); return hung; }));
                Assert.IsTrue(started.Wait(3000));

                using (var plc1 = pool.Acquire(1, () => new FakePlc()))
                {
                    Assert.IsTrue(plc1.TryReadBit("M10", out _));
                    Assert.IsFalse(stuck.IsCompleted, "PLC 1 不需等 PLC 2 建立完成");
                }

                var error = Assert.ThrowsException<AggregateException>(() => stuck.Wait());
                Assert.IsInstanceOfType(error.InnerException, typeof(InvalidOperationException));
                unblock.Set();
                Assert.IsTrue(WaitFor(() => hung.Disposed), "逾時後才建立完成的連線要關閉");
            }
        }

        // ── 共用連線：一方失敗對另一方的影響 ──────────────────

        private class FakeAct : PlcDevice.IActAdapter
        {
            public HashSet<string> BadAddresses { get; } = new HashSet<string>();
            public Dictionary<string, short> Values { get; } = new Dictionary<string, short>();
            public bool LinkDown { get; set; }
            public int Opens;
            public int Closes;

            public int Open() { Interlocked.Increment(ref Opens); return LinkDown ? 1 : 0; }
            public int Close() { Interlocked.Increment(ref Closes); return 0; }
            public int GetDevice2(string device, out short data) { Values.TryGetValue(device, out data); return LinkDown || BadAddresses.Contains(device) ? 1 : 0; }
            public int SetDevice2(string device, short data) => LinkDown || BadAddresses.Contains(device) ? 1 : 0;
        }

        [TestMethod]
        public void SharedConnection_BadLampAddress_DoesNotKeepResettingSensorConnection()
        {
            var act = new FakeAct();
            act.BadAddresses.Add("M99999");
            act.Values["M10"] = 1;
            var pool = new PlcConnectionPool();
            using (var sensor = pool.Acquire(1, () => new PlcDevice(1, act)))
            using (var lamp = pool.Acquire(1, () => new PlcDevice(1, act)))
            {
                for (int i = 0; i < 10; i++)
                {
                    Assert.IsTrue(sensor.TryReadBit("M10", out bool on) && on);
                    Assert.IsFalse(lamp.TryWriteBit("M99999", true));
                    Assert.IsFalse(lamp.LastOpenFailed);
                }

                Assert.AreEqual(1, act.Closes, "只有第一次失敗重置連線");
                Assert.AreEqual(2, act.Opens);
            }
        }

        [TestMethod]
        public void SharedConnection_LinkDownWhileBadAddressExists_StillReconnects()
        {
            var act = new FakeAct();
            act.BadAddresses.Add("M99999");
            using (var plc = new PlcDevice(1, act))
            {
                for (int i = 0; i < 3; i++) { plc.TryReadBit("M10", out _); plc.TryWriteBit("M99999", true); }

                act.LinkDown = true;
                Assert.IsFalse(plc.TryReadBit("M10", out _));   // 重置
                Assert.IsFalse(plc.TryReadBit("M10", out _));
                Assert.IsTrue(plc.LastOpenFailed);

                act.LinkDown = false;
                Assert.IsTrue(plc.TryReadBit("M10", out _));
                Assert.IsFalse(plc.LastOpenFailed);
            }
        }

        [TestMethod]
        public void SharedConnection_LastOpenFailed_TrackedPerUser()
        {
            var device = new FakePlc { Offline = true };
            var pool = new PlcConnectionPool();
            using (var sensor = pool.Acquire(1, () => device))
            using (var lamp = pool.Acquire(1, () => device))
            {
                sensor.TryReadBit("M10", out _);
                device.Offline = false;
                lamp.TryWriteBit("M200", true);

                Assert.IsTrue(sensor.LastOpenFailed);
                Assert.IsFalse(lamp.LastOpenFailed);
            }
        }

        // ── 兩顆 PLC 同時運作 ────────────────────────────────

        private class OccupiedPorts : IPortStateReader
        {
            public oPortModel GetPort(string stationNo) => new oPortModel { StationNo = stationNo, HaveFlag = "3", WorkOrder = "WO1" };
        }

        private class SpyClearer : IStockClearer
        {
            public List<string> Cleared { get; } = new List<string>();
            public void ClearStock(string stationNo) { lock (Cleared) Cleared.Add(stationNo); }
        }

        private static StockSensorLinkManager Manager(FakePlc plc, string address, string station, IStockClearer clearer)
            => new StockSensorLinkManager(new List<SensorMapping> { new SensorMapping(address, station) }, () => plc, clearer,
                new OccupiedPorts(), null, pollIntervalMs: 10, confirmCount: 3)
            { RunStatusAddress = "SD203", RunResumeGraceRounds = 0 };

        private static bool WaitFor(Func<bool> condition) => SpinWait.SpinUntil(condition, 3000);

        [DataTestMethod]
        [DataRow(true, (short)0)]    // PLC 2 斷線
        [DataRow(false, (short)2)]   // PLC 2 STOP
        public void Group_Plc2Unavailable_Plc1KeepsWorkingAndPlc2StationNotCleared(bool offline, short runStatus)
        {
            var clearer = new SpyClearer();
            var released = new List<string>();
            var plc2 = new FakePlc { Offline = offline, RunStatus = runStatus };
            var sut = new StockSensorLinkGroup(new[]
            {
                Manager(new FakePlc(), "M10", "B1", clearer),
                Manager(plc2, "M10", "O1", clearer),
            });
            sut.StockCleared += s => { lock (released) released.Add(s); };

            sut.Start();
            bool b1Cleared = WaitFor(() => { lock (released) return released.Contains("B1"); });
            bool plc2Scanned = WaitFor(() => Volatile.Read(ref plc2.StatusReads) >= 6);   // 遠超過 ConfirmCount=3 輪仍不可清
            sut.Stop();

            Assert.IsTrue(b1Cleared);
            Assert.IsTrue(plc2Scanned);
            CollectionAssert.DoesNotContain(clearer.Cleared, "O1");
            CollectionAssert.DoesNotContain(released, "O1");
        }

        [TestMethod]
        public void Group_Plc2StationCleared_RaisesStockCleared()
        {
            var plc1 = new FakePlc();
            plc1.Bits["M10"] = true;   // B1 貨架在位
            var released = new List<string>();
            var sut = new StockSensorLinkGroup(new[]
            {
                Manager(plc1, "M10", "B1", new SpyClearer()),
                Manager(new FakePlc(), "M10", "O1", new SpyClearer()),
            });
            sut.StockCleared += s => { lock (released) released.Add(s); };

            sut.Start();
            bool o1Released = WaitFor(() => { lock (released) return released.Contains("O1"); });
            sut.Stop();

            Assert.IsTrue(o1Released);
            CollectionAssert.DoesNotContain(released, "B1");
        }

        [TestMethod]
        public void Group_WatchArrival_RoutedToOwningPlc()
        {
            var first = new StockSensorLinkManager(new List<SensorMapping> { new SensorMapping("M10", "B1") }, new FakePlc(), null, null, null, 1000, 1);
            var second = new StockSensorLinkManager(new List<SensorMapping> { new SensorMapping("M10", "P1") }, new FakePlc(), null, null, null, 1000, 1);
            var empty = new List<string>();
            first.EmptyTransferDetected += i => empty.Add("PLC1:" + i.EndStation);
            second.EmptyTransferDetected += i => empty.Add("PLC2:" + i.EndStation);
            var sut = new StockSensorLinkGroup(new[] { first, second });

            Assert.AreEqual(ArrivalWatchResult.Watching, sut.WatchArrival(" P1 ", "T1", "B1", DateTime.Now));
            Assert.AreEqual(ArrivalWatchResult.NoSensor, sut.WatchArrival("F1", "T2", "O1", DateTime.Now));
            Assert.AreEqual(ArrivalWatchResult.InvalidStation, sut.WatchArrival(" ", "T3", "O1", DateTime.Now));
            for (int i = 0; i < 3; i++) { first.ScanOnce(); second.ScanOnce(); }

            Assert.AreEqual("PLC2:P1", empty.Single());
        }

        private class FullFlags : IHaveFlagReader
        {
            public IDictionary<string, string> GetHaveFlags(IList<string> stationNos) => stationNos.ToDictionary(s => s, s => "3");
        }

        [TestMethod]
        public void LampGroup_EachPlcWritesOwnStations_EvenIfOtherOffline()
        {
            var plc1 = new FakePlc { Offline = true };
            var plc2 = new FakePlc();
            var sut = new RackStatusOutputGroup(new[]
            {
                new RackStatusOutputManager(new List<LampMapping> { new LampMapping("B1", "M200", "M201", "M202") }, plc1, new FullFlags(), null, 10),
                new RackStatusOutputManager(new List<LampMapping> { new LampMapping("O1", "M200", "M201", "M202") }, plc2, new FullFlags(), null, 10),
            });

            sut.Start();
            bool written = WaitFor(() => plc2.CallThreads.Count > 0 && plc2.Bits.TryGetValue("M202", out bool on) && on);
            sut.Stop();

            Assert.IsTrue(written);
            Assert.IsTrue(plc1.WriteAttempts > 0, "PLC 1 有嘗試輸出但離線");
        }
    }
}
