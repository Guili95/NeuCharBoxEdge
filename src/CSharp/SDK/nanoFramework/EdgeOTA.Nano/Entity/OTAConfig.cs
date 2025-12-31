// NeuCharBox Edge OTA - .NET nanoFramework 版本
// OTA 配置实体类

namespace EdgeOTA.Nano.Entity
{
    /// <summary>
    /// OTA配置信息类（本地设备版本管理）
    /// </summary>
    public class OTAConfig
    {
        /// <summary>
        /// 固件类型（backend/frontend）
        /// </summary>
        public string FirmwareType { get; set; }

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DID { get; set; }

        /// <summary>
        /// 用户ID
        /// </summary>
        public string UID { get; set; }

        /// <summary>
        /// 当前版本
        /// </summary>
        public string CurrentVersion { get; set; }

        /// <summary>
        /// 远程版本
        /// </summary>
        public string RemoteVersion { get; set; }

        /// <summary>
        /// 远程文件路径
        /// </summary>
        public string RemoteFilePath { get; set; }

        /// <summary>
        /// 忽略版本（用于跳过某个更新）
        /// </summary>
        public string IgnoreVersion { get; set; }

        /// <summary>
        /// 本地文件路径
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public OTAConfig()
        {
            FirmwareType = string.Empty;
            DID = string.Empty;
            UID = string.Empty;
            CurrentVersion = string.Empty;
            RemoteVersion = string.Empty;
            RemoteFilePath = string.Empty;
            IgnoreVersion = string.Empty;
            FilePath = string.Empty;
        }
    }
}
