// NeuCharBox Edge OTA - .NET nanoFramework 版本
// 检查更新响应类

namespace EdgeOTA.Nano.Response
{
    /// <summary>
    /// 检查更新响应
    /// </summary>
    public class CheckForUpdateResponse
    {
        /// <summary>
        /// 是否需要更新
        /// </summary>
        public bool IsNeedUpdate { get; set; }

        /// <summary>
        /// 当前版本
        /// </summary>
        public string CurrentVersion { get; set; }

        /// <summary>
        /// 远程版本
        /// </summary>
        public string RemoteVersion { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public CheckForUpdateResponse()
        {
            IsNeedUpdate = false;
            CurrentVersion = string.Empty;
            RemoteVersion = string.Empty;
        }
    }

    /// <summary>
    /// 检查更新响应（带 OTABaseResponse 包装）
    /// </summary>
    public class CheckForUpdateOTAResponse : OTABaseResponse
    {
        /// <summary>
        /// 检查结果数据
        /// </summary>
        public new CheckForUpdateResponse Data { get; set; }

        public CheckForUpdateOTAResponse() : base()
        {
            Data = new CheckForUpdateResponse();
        }

        public CheckForUpdateOTAResponse(bool success, string message) : base(success, message)
        {
            Data = new CheckForUpdateResponse();
        }

        public CheckForUpdateOTAResponse(bool success, string message, CheckForUpdateResponse data) 
            : base(success, message, data)
        {
            Data = data;
        }
    }
}
