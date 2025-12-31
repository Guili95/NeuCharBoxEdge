// NeuCharBox Edge OTA - .NET nanoFramework 版本
// OTA 远程服务器响应类

namespace EdgeOTA.Nano.Response
{
    /// <summary>
    /// 远程服务器返回的固件信息
    /// </summary>
    public class OTAResponse
    {
        /// <summary>
        /// 固件ID
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 设备池ID
        /// </summary>
        public string DevicePoolId { get; set; }

        /// <summary>
        /// 操作系统
        /// </summary>
        public string OperatingSystem { get; set; }

        /// <summary>
        /// 开发模式
        /// </summary>
        public string DevelopmentMode { get; set; }

        /// <summary>
        /// OTA模式
        /// </summary>
        public string OtaMode { get; set; }

        /// <summary>
        /// 固件类型
        /// </summary>
        public string FirmwareType { get; set; }

        /// <summary>
        /// 固件版本
        /// </summary>
        public string FirmwareVersion { get; set; }

        /// <summary>
        /// 固件包路径
        /// </summary>
        public string FirmwarePackage { get; set; }

        /// <summary>
        /// 固件大小（字节）
        /// </summary>
        public long FirmwareSize { get; set; }

        /// <summary>
        /// 更新描述
        /// </summary>
        public string UpdateDescription { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public OTAResponse()
        {
            Id = string.Empty;
            DevicePoolId = string.Empty;
            OperatingSystem = string.Empty;
            DevelopmentMode = string.Empty;
            OtaMode = string.Empty;
            FirmwareType = string.Empty;
            FirmwareVersion = string.Empty;
            FirmwarePackage = string.Empty;
            FirmwareSize = 0;
            UpdateDescription = string.Empty;
        }
    }
}
