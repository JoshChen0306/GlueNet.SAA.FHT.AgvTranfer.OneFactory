using System.Configuration;

namespace HikAGVWebAPI
{
    #region DB Config
    public class SectionDB : ConfigurationSection
    {
        [ConfigurationProperty(nameof(DBSettings))]
        public DBSettings DBSettings
        {
            get
            {
                return (DBSettings)this[nameof(DBSettings)];
            }
            set
            {
                this[nameof(DBSettings)] = value;
            }
        }
    }

    public class DBSettings : ConfigurationElement
    {
        [ConfigurationProperty(nameof(DBIP), DefaultValue = "127.0.0.1", IsRequired = true)]
        public string DBIP
        {
            get
            {
                return (string)this[nameof(DBIP)];
            }
            set
            {
                this[nameof(DBIP)] = value;
            }
        }

        [ConfigurationProperty(nameof(DBName), DefaultValue = "", IsRequired = true)]
        public string DBName
        {
            get
            {
                return (string)this[nameof(DBName)];
            }
            set
            {
                this[nameof(DBName)] = value;
            }
        }

        [ConfigurationProperty(nameof(UserID), DefaultValue = "mcs", IsRequired = true)]
        public string UserID
        {
            get
            {
                return (string)this[nameof(UserID)];
            }
            set
            {
                this[nameof(UserID)] = value;
            }
        }

        [ConfigurationProperty(nameof(Password), DefaultValue = "Zz123456", IsRequired = true)]
        public string Password
        {
            get
            {
                return (string)this[nameof(Password)];
            }
            set
            {
                this[nameof(Password)] = value;
            }
        }
    }
    #endregion DB Config

    #region Log Config
    public class SectionLog : ConfigurationSection
    {
        [ConfigurationProperty(nameof(LogSettings))]
        public LogSettings LogSettings
        {
            get
            {
                return (LogSettings)this[nameof(LogSettings)];
            }
            set
            {
                this[nameof(LogSettings)] = value;
            }
        }
    }

    public class LogSettings : ConfigurationElement
    {
        [ConfigurationProperty(nameof(LogPath), DefaultValue = "C:\\Logs\\", IsRequired = true)]
        public string LogPath
        {
            get
            {
                return (string)this[nameof(LogPath)];
            }
            set
            {
                this[nameof(LogPath)] = value;
            }
        }

        [ConfigurationProperty(nameof(KeepDate), DefaultValue = "60")]
        public int KeepDate
        {
            get
            {
                return (int)this[nameof(KeepDate)];
            }
            set
            {
                this[nameof(KeepDate)] = value;
            }
        }
    }
    #endregion Log Config

    #region FHt Config
    public class SectionFHt : ConfigurationSection
    {
        [ConfigurationProperty(nameof(FHtSettings))]
        public FHtSettings FHtSettings
        {
            get
            {
                return (FHtSettings)this[nameof(FHtSettings)];
            }
            set
            {
                this[nameof(FHtSettings)] = value;
            }
        }
    }

    public class FHtSettings : ConfigurationElement
    {
        [ConfigurationProperty(nameof(ContentType), DefaultValue = "application/x-www-form-urlencoded", IsRequired = true)]
        public string ContentType
        {
            get
            {
                return (string)this[nameof(ContentType)];
            }
            set
            {
                this[nameof(ContentType)] = value;
            }
        }

        [ConfigurationProperty(nameof(WebURL), DefaultValue = "http://172.16.10.21//API//TeamService.ashx?ask=postMessage", IsRequired = true)]
        public string WebURL
        {
            get
            {
                return (string)this[nameof(WebURL)];
            }
            set
            {
                this[nameof(WebURL)] = value;
            }
        }

        [ConfigurationProperty(nameof(Teamcode), DefaultValue = "291", IsRequired = true)]
        public string Teamcode
        {
            get
            {
                return (string)this[nameof(Teamcode)];
            }
            set
            {
                this[nameof(Teamcode)] = value;
            }
        }

        [ConfigurationProperty(nameof(APIAccount), DefaultValue = "va_2fd8dfef3c1d4c5293", IsRequired = true)]
        public string APIAccount
        {
            get
            {
                return (string)this[nameof(APIAccount)];
            }
            set
            {
                this[nameof(APIAccount)] = value;
            }
        }

        [ConfigurationProperty(nameof(APIKey), DefaultValue = "fd337716-fb34-4ee8-9f3a-55aec9a37fad", IsRequired = true)]
        public string APIKey
        {
            get
            {
                return (string)this[nameof(APIKey)];
            }
            set
            {
                this[nameof(APIKey)] = value;
            }
        }

        [ConfigurationProperty(nameof(LowBattery), DefaultValue = "40,25", IsRequired = true)]
        public string LowBattery
        {
            get
            {
                return (string)this[nameof(LowBattery)];
            }
            set
            {
                this[nameof(LowBattery)] = value;
            }
        }

        [ConfigurationProperty(nameof(TestMode), DefaultValue = "false", IsRequired = false)]
        public string TestMode
        {
            get
            {
                return (string)this[nameof(TestMode)];
            }
            set
            {
                this[nameof(TestMode)] = value;
            }
        }
    }
    #endregion Log Config

    #region Elevator Config
    public class SectionElevator : ConfigurationSection
    {
        [ConfigurationProperty(nameof(ElevatorSettings))]
        public ElevatorSettings ElevatorSettings
        {
            get { return (ElevatorSettings)this[nameof(ElevatorSettings)]; }
            set { this[nameof(ElevatorSettings)] = value; }
        }
    }

    public class ElevatorSettings : ConfigurationElement
    {
        [ConfigurationProperty(nameof(CustomerElevatorFloors), DefaultValue = "1F,2F,3F")]
        public string CustomerElevatorFloors
        {
            get { return (string)this[nameof(CustomerElevatorFloors)]; }
            set { this[nameof(CustomerElevatorFloors)] = value; }
        }

        [ConfigurationProperty(nameof(CustomerElevatorWaitPoints), DefaultValue = "1F:U1,2F:V1,3F:W1")]
        public string CustomerElevatorWaitPoints
        {
            get { return (string)this[nameof(CustomerElevatorWaitPoints)]; }
            set { this[nameof(CustomerElevatorWaitPoints)] = value; }
        }

        [ConfigurationProperty(nameof(CustomerElevatorInsidePoints), DefaultValue = "1F:U2,2F:V2,3F:W2")]
        public string CustomerElevatorInsidePoints
        {
            get { return (string)this[nameof(CustomerElevatorInsidePoints)]; }
            set { this[nameof(CustomerElevatorInsidePoints)] = value; }
        }

        [ConfigurationProperty(nameof(FreightElevatorFloors), DefaultValue = "3F,4F")]
        public string FreightElevatorFloors
        {
            get { return (string)this[nameof(FreightElevatorFloors)]; }
            set { this[nameof(FreightElevatorFloors)] = value; }
        }

        [ConfigurationProperty(nameof(FreightElevatorWaitPoints), DefaultValue = "3F:X1,4F:Y1")]
        public string FreightElevatorWaitPoints
        {
            get { return (string)this[nameof(FreightElevatorWaitPoints)]; }
            set { this[nameof(FreightElevatorWaitPoints)] = value; }
        }

        [ConfigurationProperty(nameof(FreightElevatorInsidePoints), DefaultValue = "3F:X2,4F:Y2")]
        public string FreightElevatorInsidePoints
        {
            get { return (string)this[nameof(FreightElevatorInsidePoints)]; }
            set { this[nameof(FreightElevatorInsidePoints)] = value; }
        }

        [ConfigurationProperty(nameof(StationFloorMapping), DefaultValue = "A:1F,B:1F,C:1F,D:1F,E:1F,G:1F,H:2F,I:3F,J:3F,K:4F,L:4F,M:2F,N:2F,O:2F,P:2F,Q:2F,R:2F,S:2F,T:2F")]
        public string StationFloorMapping
        {
            get { return (string)this[nameof(StationFloorMapping)]; }
            set { this[nameof(StationFloorMapping)] = value; }
        }
    }
    #endregion Elevator Config

    #region SensorClear Config
    /// <summary>中光電儲位 API 介接（T25）</summary>
    public class SectionCgdWcs : ConfigurationSection
    {
        [ConfigurationProperty(nameof(CgdWcsSettings))]
        public CgdWcsSettings CgdWcsSettings
        {
            get { return (CgdWcsSettings)this[nameof(CgdWcsSettings)]; }
            set { this[nameof(CgdWcsSettings)] = value; }
        }
    }

    public class CgdWcsSettings : ConfigurationElement
    {
        // 總開關：false 或整段缺失 → 不呼叫中光電
        [ConfigurationProperty(nameof(Enable), DefaultValue = "false", IsRequired = false)]
        public string Enable
        {
            get { return (string)this[nameof(Enable)]; }
            set { this[nameof(Enable)] = value; }
        }

        // 中光電 WCS Base URL（例：http://10.0.0.1:8080）
        [ConfigurationProperty(nameof(BaseUrl), DefaultValue = "http://localhost:5080", IsRequired = false)]
        public string BaseUrl
        {
            get { return (string)this[nameof(BaseUrl)]; }
            set { this[nameof(BaseUrl)] = value; }
        }

        // 單次呼叫逾時（毫秒）
        [ConfigurationProperty(nameof(TimeoutMs), DefaultValue = 5000, IsRequired = false)]
        public int TimeoutMs
        {
            get { return (int)this[nameof(TimeoutMs)]; }
            set { this[nameof(TimeoutMs)] = value; }
        }

        // release／Mapping 失敗重試間隔（秒，逗號分隔）
        [ConfigurationProperty(nameof(RetryDelaysSec), DefaultValue = "5,15,60", IsRequired = false)]
        public string RetryDelaysSec
        {
            get { return (string)this[nameof(RetryDelaysSec)]; }
            set { this[nameof(RetryDelaysSec)] = value; }
        }

        // 我方站號:中光電 binCode，逗號分隔
        [ConfigurationProperty(nameof(BinCodeMap), DefaultValue = "", IsRequired = false)]
        public string BinCodeMap
        {
            get { return (string)this[nameof(BinCodeMap)]; }
            set { this[nameof(BinCodeMap)] = value; }
        }

        // 需查 status 補資料的來源站（R1 物料，例：D1；R4 空盤不查）
        [ConfigurationProperty(nameof(StatusStations), DefaultValue = "", IsRequired = false)]
        public string StatusStations
        {
            get { return (string)this[nameof(StatusStations)]; }
            set { this[nameof(StatusStations)] = value; }
        }

        // 補資料輪詢間隔（毫秒）
        [ConfigurationProperty(nameof(StatusPollMs), DefaultValue = 10000, IsRequired = false)]
        public int StatusPollMs
        {
            get { return (int)this[nameof(StatusPollMs)]; }
            set { this[nameof(StatusPollMs)] = value; }
        }
    }

    public class SectionSensorClear : ConfigurationSection
    {
        [ConfigurationProperty(nameof(SensorClearSettings))]
        public SensorClearSettings SensorClearSettings
        {
            get { return (SensorClearSettings)this[nameof(SensorClearSettings)]; }
            set { this[nameof(SensorClearSettings)] = value; }
        }
    }

    public class SensorClearSettings : ConfigurationElement
    {
        // 總開關：false 或整段缺失 → 不啟動庫位 SENSOR 監控
        [ConfigurationProperty(nameof(Enable), DefaultValue = "true", IsRequired = false)]
        public string Enable
        {
            get { return (string)this[nameof(Enable)]; }
            set { this[nameof(Enable)] = value; }
        }

        // MX Component 的 Logical Station Number（非 IP）
        [ConfigurationProperty(nameof(StationNumber), DefaultValue = 1, IsRequired = true)]
        public int StationNumber
        {
            get { return (int)this[nameof(StationNumber)]; }
            set { this[nameof(StationNumber)] = value; }
        }

        // 輪詢間隔（毫秒）
        [ConfigurationProperty(nameof(PollIntervalMs), DefaultValue = 1000, IsRequired = false)]
        public int PollIntervalMs
        {
            get { return (int)this[nameof(PollIntervalMs)]; }
            set { this[nameof(PollIntervalMs)] = value; }
        }

        // 連續確認輪數（去抖）：bit=OFF 且庫位仍佔用，連續達此次數才清空
        [ConfigurationProperty(nameof(ConfirmCount), DefaultValue = 3, IsRequired = false)]
        public int ConfirmCount
        {
            get { return (int)this[nameof(ConfirmCount)]; }
            set { this[nameof(ConfirmCount)] = value; }
        }

        // 中光電來源站（逗號分隔，例：D1,O1）：Sensor ON 且 HaveFlag=0 時寫 HaveFlag=1；Sensor OFF 清空時刪除未派出的 oNeed
        [ConfigurationProperty(nameof(SensorOnStations), DefaultValue = "", IsRequired = false)]
        public string SensorOnStations
        {
            get { return (string)this[nameof(SensorOnStations)]; }
            set { this[nameof(SensorOnStations)] = value; }
        }

        // "PLC位址:庫位StationNo"，逗號分隔可多筆，例：M10:B1,M11:B2
        [ConfigurationProperty(nameof(SensorMap), DefaultValue = "M10:B1", IsRequired = true)]
        public string SensorMap
        {
            get { return (string)this[nameof(SensorMap)]; }
            set { this[nameof(SensorMap)] = value; }
        }

        // T30：CPU 運行狀態 word 位址（iQ-R/Q/L 為 SD203，RUN=0）；非 RUN 或讀取失敗時暫停 sensor 判定。空白＝不檢查
        [ConfigurationProperty(nameof(RunStatusAddress), DefaultValue = "", IsRequired = false)]
        public string RunStatusAddress
        {
            get { return (string)this[nameof(RunStatusAddress)]; }
            set { this[nameof(RunStatusAddress)] = value; }
        }

        // T30：恢復 RUN 後再等幾輪才恢復判定（等 PLC 程式把 sensor M bit 寫回）
        [ConfigurationProperty(nameof(RunResumeGraceRounds), DefaultValue = 3, IsRequired = false)]
        public int RunResumeGraceRounds
        {
            get { return (int)this[nameof(RunResumeGraceRounds)]; }
            set { this[nameof(RunResumeGraceRounds)] = value; }
        }
    }
    #endregion SensorClear Config

    #region PLC Config（PLC 清單，T31）
    /// <summary>PLC 清單；整段缺失時沿用 SensorClearSettings／LampOutputSettings 的單一 StationNumber。</summary>
    public class SectionPlc : ConfigurationSection
    {
        [ConfigurationProperty("", IsDefaultCollection = true)]
        public PlcElementCollection Plcs
        {
            get { return (PlcElementCollection)this[""]; }
        }
    }

    [ConfigurationCollection(typeof(PlcElement))]
    public class PlcElementCollection : ConfigurationElementCollection
    {
        protected override ConfigurationElement CreateNewElement() => new PlcElement();

        // 每筆各自唯一：編號重複時不讓後者默默蓋掉前者，交由 PlcEndpointResolver 保留第一筆並提示
        protected override object GetElementKey(ConfigurationElement element) => ((PlcElement)element).Key;
    }

    public class PlcElement : ConfigurationElement
    {
        internal readonly System.Guid Key = System.Guid.NewGuid();

        // PLC 編號，對應 oPortPlc.PlcNo
        [ConfigurationProperty(nameof(No), IsRequired = true)]
        public int No
        {
            get { return (int)this[nameof(No)]; }
            set { this[nameof(No)] = value; }
        }

        // 顯示用名稱（Log）
        [ConfigurationProperty(nameof(Name), DefaultValue = "", IsRequired = false)]
        public string Name
        {
            get { return (string)this[nameof(Name)]; }
            set { this[nameof(Name)] = value; }
        }

        // MX Component 的 Logical Station Number（非 IP）
        [ConfigurationProperty(nameof(StationNumber), IsRequired = true)]
        public int StationNumber
        {
            get { return (int)this[nameof(StationNumber)]; }
            set { this[nameof(StationNumber)] = value; }
        }

        // CPU 運行狀態位址（T30）；漏設時預設 SD203（保護生效），空字串＝不檢查
        [ConfigurationProperty(nameof(RunStatusAddress), DefaultValue = "SD203", IsRequired = false)]
        public string RunStatusAddress
        {
            get { return (string)this[nameof(RunStatusAddress)]; }
            set { this[nameof(RunStatusAddress)] = value; }
        }
    }
    #endregion PLC Config

    #region LampOutput Config（三色燈輸出，T18）
    public class SectionLampOutput : ConfigurationSection
    {
        [ConfigurationProperty(nameof(LampOutputSettings))]
        public LampOutputSettings LampOutputSettings
        {
            get { return (LampOutputSettings)this[nameof(LampOutputSettings)]; }
            set { this[nameof(LampOutputSettings)] = value; }
        }
    }

    public class LampOutputSettings : ConfigurationElement
    {
        // 總開關：預設關閉；點位與各站啟用旗標在 DB oPortPlc（LampUseFlag）
        [ConfigurationProperty(nameof(Enable), DefaultValue = "false", IsRequired = false)]
        public string Enable
        {
            get { return (string)this[nameof(Enable)]; }
            set { this[nameof(Enable)] = value; }
        }

        // MX Component 的 Logical Station Number（非 IP）
        [ConfigurationProperty(nameof(StationNumber), DefaultValue = 1, IsRequired = false)]
        public int StationNumber
        {
            get { return (int)this[nameof(StationNumber)]; }
            set { this[nameof(StationNumber)] = value; }
        }

        // 輪詢 oPort 間隔（毫秒）
        [ConfigurationProperty(nameof(PollIntervalMs), DefaultValue = 2000, IsRequired = false)]
        public int PollIntervalMs
        {
            get { return (int)this[nameof(PollIntervalMs)]; }
            set { this[nameof(PollIntervalMs)] = value; }
        }
    }
    #endregion LampOutput Config
}