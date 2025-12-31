// NeuCharBox Edge OTA - .NET nanoFramework 版本
// 边缘设备 OTA 配置实体类

namespace EdgeOTA.Nano.Entity
{
    /// <summary>
    /// 下属边缘设备OTA配置信息类
    /// </summary>
    public class OTAEdgeConfig
    {
        /// <summary>
        /// 固件类型（edge）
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
        /// 远程版本
        /// </summary>
        public string RemoteVersion { get; set; }

        /// <summary>
        /// 远程文件路径（相对于 wwwroot）
        /// </summary>
        public string RemoteFilePath { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public OTAEdgeConfig()
        {
            FirmwareType = string.Empty;
            DID = string.Empty;
            UID = string.Empty;
            RemoteVersion = string.Empty;
            RemoteFilePath = string.Empty;
        }
    }
}
