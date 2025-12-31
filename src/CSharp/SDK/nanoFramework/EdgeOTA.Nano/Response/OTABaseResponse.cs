// NeuCharBox Edge OTA - .NET nanoFramework 版本
// OTA 响应基类

namespace EdgeOTA.Nano.Response
{
    /// <summary>
    /// OTA响应基类（泛型版本）
    /// 注意：nanoFramework 不完全支持泛型，使用 object 类型替代
    /// </summary>
    public class OTABaseResponse
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 消息
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// 数据（使用 object 类型，需要手动转换）
        /// </summary>
        public object Data { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public OTABaseResponse()
        {
            Success = false;
            Message = string.Empty;
            Data = null;
        }

        /// <summary>
        /// 构造函数（无数据）
        /// </summary>
        public OTABaseResponse(bool success, string message)
        {
            Success = success;
            Message = message;
            Data = null;
        }

        /// <summary>
        /// 构造函数（带数据）
        /// </summary>
        public OTABaseResponse(bool success, string message, object data)
        {
            Success = success;
            Message = message;
            Data = data;
        }
    }

    /// <summary>
    /// 字符串数据响应
    /// </summary>
    public class OTAStringResponse : OTABaseResponse
    {
        /// <summary>
        /// 字符串数据
        /// </summary>
        public new string Data { get; set; }

        public OTAStringResponse() : base()
        {
            Data = string.Empty;
        }

        public OTAStringResponse(bool success, string message) : base(success, message)
        {
            Data = string.Empty;
        }

        public OTAStringResponse(bool success, string message, string data) : base(success, message, data)
        {
            Data = data;
        }
    }
}
