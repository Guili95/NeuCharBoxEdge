// NeuCharBox Edge OTA - .NET nanoFramework 版本
// OTA 请求类

namespace EdgeOTA.Nano.Request
{
    /// <summary>
    /// OTA请求基类
    /// </summary>
    public class OTARequest
    {
        /// <summary>
        /// 应用Key
        /// </summary>
        public string AppKey { get; set; }

        /// <summary>
        /// 应用密钥
        /// </summary>
        public string AppSecret { get; set; }

        /// <summary>
        /// 用户ID
        /// </summary>
        public string UID { get; set; }

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DID { get; set; }

        /// <summary>
        /// 固件类型
        /// </summary>
        public string FirmwareType { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public OTARequest()
        {
            AppKey = string.Empty;
            AppSecret = string.Empty;
            UID = string.Empty;
            DID = string.Empty;
            FirmwareType = string.Empty;
        }
    }

    /// <summary>
    /// 获取远程版本信息请求
    /// </summary>
    public class GetRemoteVersionInfoRequest : OTARequest
    {
    }

    /// <summary>
    /// 检查更新请求
    /// </summary>
    public class CheckForUpdateRequest
    {
        /// <summary>
        /// 用户ID
        /// </summary>
        public string UID { get; set; }

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DID { get; set; }

        /// <summary>
        /// 固件类型
        /// </summary>
        public string FirmwareType { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public CheckForUpdateRequest()
        {
            UID = string.Empty;
            DID = string.Empty;
            FirmwareType = string.Empty;
        }
    }

    /// <summary>
    /// 下载更新请求
    /// </summary>
    public class DownloadUpdateRequest : CheckForUpdateRequest
    {
        /// <summary>
        /// 基础URL
        /// </summary>
        public string BaseUrl { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public DownloadUpdateRequest() : base()
        {
            BaseUrl = string.Empty;
        }
    }
}
