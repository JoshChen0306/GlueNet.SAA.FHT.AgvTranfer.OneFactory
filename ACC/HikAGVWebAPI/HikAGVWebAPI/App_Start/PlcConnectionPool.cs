using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace HikAGVWebAPI.App_Start
{
    /// <summary>一條 PLC 連線的完整讀寫能力（PlcDevice 實作）。</summary>
    public interface IPlcDevice : IBitReader, IWordReader, IBitWriter, IPlcConnectionState, IDisposable
    {
    }

    /// <summary>
    /// 每個 MX Component 站號只開一條連線（T31）：sensor 監控與三色燈輸出各跑自己的執行緒，但共用同一個 PlcDevice，
    /// 避免 PLC 只開放一條連線時第二條連不上。
    /// PlcDevice（STA COM）由專屬 STA 執行緒建立與呼叫，各使用者的讀寫在該執行緒上依序執行。
    /// 最後一個使用者 Dispose 時才關閉連線。
    /// </summary>
    public sealed class PlcConnectionPool
    {
        /// <summary>ACC 執行期共用。</summary>
        public static PlcConnectionPool Default { get; } = new PlcConnectionPool();

        private readonly object _lock = new object();
        private readonly Dictionary<int, Worker> _workers = new Dictionary<int, Worker>();

        /// <summary>取得該站號的共用連線；尚未建立時以 deviceFactory 建立。建立失敗（例：COM 未註冊）丟 InvalidOperationException。</summary>
        public IPlcDevice Acquire(int stationNumber, Func<IPlcDevice> deviceFactory)
        {
            Worker worker;
            lock (_lock)
            {
                if (!_workers.TryGetValue(stationNumber, out worker))
                {
                    worker = new Worker(stationNumber, deviceFactory);
                    _workers[stationNumber] = worker;
                }
                worker.Users++;
            }

            try
            {
                worker.WaitCreated(CreateTimeoutMs);   // 在鎖外等：一顆 PLC 的 COM 建立卡住時不可連帶卡住另一顆
            }
            catch
            {
                Release(worker);
                throw;
            }
            return new Lease(this, worker);
        }

        /// <summary>等待 COM 元件建立的上限；逾時視為建立失敗。</summary>
        public int CreateTimeoutMs { get; set; } = 30000;

        private void Release(Worker worker)
        {
            lock (_lock)
            {
                if (--worker.Users > 0)
                {
                    return;
                }
                _workers.Remove(worker.StationNumber);
            }
            worker.Shutdown();
        }

        /// <summary>一個使用者持有的連線；LastOpenFailed 為該使用者自己最近一次讀寫的結果。</summary>
        private sealed class Lease : IPlcDevice
        {
            private readonly PlcConnectionPool _pool;
            private readonly Worker _worker;
            private int _disposed;

            public Lease(PlcConnectionPool pool, Worker worker)
            {
                _pool = pool;
                _worker = worker;
            }

            public bool LastOpenFailed { get; private set; }

            public bool TryReadBit(string address, out bool on)
            {
                bool value = false;
                bool ok = Run(d => d.TryReadBit(address, out value));
                on = ok && value;
                return ok;
            }

            public bool TryReadWord(string address, out short value)
            {
                short read = 0;
                bool ok = Run(d => d.TryReadWord(address, out read));
                value = ok ? read : (short)0;
                return ok;
            }

            public bool TryWriteBit(string address, bool on) => Run(d => d.TryWriteBit(address, on));

            private bool Run(Func<IPlcDevice, bool> operation)
            {
                if (Volatile.Read(ref _disposed) != 0)
                {
                    return false;
                }

                bool openFailed = false;
                bool ok = _worker.Invoke(d =>
                {
                    bool result = operation(d);
                    openFailed = d.LastOpenFailed;   // 與讀寫同一次排程取值，避免讀到其他使用者的結果
                    return result;
                });
                LastOpenFailed = openFailed;
                return ok;
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                {
                    _pool.Release(_worker);
                }
            }
        }

        /// <summary>擁有一個 PlcDevice 的 STA 執行緒。</summary>
        private sealed class Worker
        {
            private readonly BlockingCollection<Action<IPlcDevice>> _queue = new BlockingCollection<Action<IPlcDevice>>();
            private readonly Thread _thread;
            private readonly TaskCompletionSource<bool> _created = new TaskCompletionSource<bool>();

            public int StationNumber { get; }
            /// <summary>使用者數，以 pool 的鎖保護。</summary>
            public int Users { get; set; }

            public Worker(int stationNumber, Func<IPlcDevice> deviceFactory)
            {
                StationNumber = stationNumber;
                _thread = new Thread(() => Execute(deviceFactory)) { IsBackground = true, Name = "PLC station " + stationNumber };
                _thread.SetApartmentState(ApartmentState.STA);   // ActUtlType 為 STA COM
                _thread.Start();
            }

            /// <summary>等 PlcDevice 建立完成；失敗或逾時丟 InvalidOperationException。</summary>
            public void WaitCreated(int timeoutMs)
            {
                if (Task.WaitAny(new Task[] { _created.Task }, timeoutMs) < 0)
                {
                    throw new InvalidOperationException($"建立站號 {StationNumber} 的 PLC 連線元件逾時（{timeoutMs} ms）");
                }
                _created.Task.GetAwaiter().GetResult();
            }

            private void Execute(Func<IPlcDevice> deviceFactory)
            {
                IPlcDevice device;
                try
                {
                    device = deviceFactory();
                }
                catch (Exception ex)
                {
                    _created.SetException(new InvalidOperationException($"建立站號 {StationNumber} 的 PLC 連線元件失敗：{ex.Message}", ex));
                    return;
                }
                _created.SetResult(true);

                foreach (var action in _queue.GetConsumingEnumerable())
                {
                    action(device);
                }

                try
                {
                    device.Dispose();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning($"[PlcConnectionPool] 關閉站號 {StationNumber} 連線例外：{ex.Message}");
                }
            }

            /// <summary>在 STA 執行緒上執行並等待結果；例外丟回呼叫端，不會中止該執行緒。</summary>
            public bool Invoke(Func<IPlcDevice, bool> operation)
            {
                var done = new TaskCompletionSource<bool>();
                _queue.Add(device =>
                {
                    try
                    {
                        done.SetResult(operation(device));
                    }
                    catch (Exception ex)
                    {
                        done.SetException(ex);
                    }
                });
                return done.Task.GetAwaiter().GetResult();
            }

            /// <summary>處理完排隊中的讀寫後關閉連線；最多等 2 秒（Open 逾時中），不卡住 ACC 停止。</summary>
            public void Shutdown()
            {
                _queue.CompleteAdding();
                _thread.Join(2000);
            }
        }
    }
}
