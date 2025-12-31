// NeuCharBox Edge LED - .NET nanoFramework 版本
// LED 显示 WebServer - 提供 HTTP API 控制数码管

using System;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Threading;
using nanoFramework.Json;
using EdgeLed.Nano.Services;

namespace EdgeLed.Nano.WebServer
{
    /// <summary>
    /// LED 显示 Web 服务器
    /// 提供 HTTP API 用于远程控制 TM1637 数码管
    /// </summary>
    public class LedWebServer : IDisposable
    {
        private readonly TM1637DisplayService _displayService;
        private readonly int _port;
        private HttpListener _listener;
        private Thread _listenerThread;
        private bool _isRunning = false;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="displayService">显示服务实例</param>
        /// <param name="port">HTTP 服务端口</param>
        public LedWebServer(TM1637DisplayService displayService, int port = 80)
        {
            _displayService = displayService;
            _port = port;
        }

        /// <summary>
        /// 启动 Web 服务器
        /// </summary>
        public void Start()
        {
            if (_isRunning)
            {
                Debug.WriteLine("Web服务器已在运行中");
                return;
            }

            try
            {
                _listener = new HttpListener("http", _port);
                _listener.Start();
                _isRunning = true;

                Debug.WriteLine($"Web服务器启动成功，监听端口: {_port}");

                _listenerThread = new Thread(ListenerLoop);
                _listenerThread.Start();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Web服务器启动失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 停止 Web 服务器
        /// </summary>
        public void Stop()
        {
            _isRunning = false;
            
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Close();
                _listener = null;
            }

            Debug.WriteLine("Web服务器已停止");
        }

        /// <summary>
        /// 监听循环
        /// </summary>
        private void ListenerLoop()
        {
            while (_isRunning)
            {
                try
                {
                    HttpListenerContext context = _listener.GetContext();
                    ProcessRequest(context);
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                    {
                        Debug.WriteLine($"处理请求时出错: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 处理 HTTP 请求
        /// </summary>
        private void ProcessRequest(HttpListenerContext context)
        {
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;

            string path = request.RawUrl.Split('?')[0];
            Debug.WriteLine($"收到请求: {request.HttpMethod} {path}");

            try
            {
                string responseContent;
                string contentType = "application/json";

                switch (path.ToLower())
                {
                    case "/":
                    case "/index":
                        responseContent = GetIndexHtml();
                        contentType = "text/html";
                        break;

                    case "/api/led/status":
                        responseContent = HandleGetStatus();
                        break;

                    case "/api/led/number":
                        responseContent = HandleDisplayNumber(request);
                        break;

                    case "/api/led/text":
                        responseContent = HandleDisplayText(request);
                        break;

                    case "/api/led/time":
                        responseContent = HandleDisplayTime(request);
                        break;

                    case "/api/led/temperature":
                        responseContent = HandleDisplayTemperature(request);
                        break;

                    case "/api/led/hex":
                        responseContent = HandleDisplayHex(request);
                        break;

                    case "/api/led/brightness":
                        responseContent = HandleSetBrightness(request);
                        break;

                    case "/api/led/clear":
                        responseContent = HandleClear();
                        break;

                    default:
                        response.StatusCode = 404;
                        responseContent = CreateJsonResponse(false, "接口不存在", null);
                        break;
                }

                byte[] buffer = Encoding.UTF8.GetBytes(responseContent);
                response.ContentLength64 = buffer.Length;
                response.ContentType = contentType;
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"处理请求异常: {ex.Message}");
                response.StatusCode = 500;
                string errorResponse = CreateJsonResponse(false, ex.Message, null);
                byte[] buffer = Encoding.UTF8.GetBytes(errorResponse);
                response.ContentLength64 = buffer.Length;
                response.ContentType = "application/json";
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            finally
            {
                response.Close();
            }
        }

        /// <summary>
        /// 获取首页 HTML
        /// </summary>
        private string GetIndexHtml()
        {
            return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1'>
    <title>NeuCharBox Edge LED</title>
    <style>
        body { font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; }
        h1 { color: #333; text-align: center; }
        .btn { display: block; width: 100%; padding: 15px; margin: 10px 0; font-size: 18px; 
               border: none; border-radius: 5px; cursor: pointer; }
        .btn-primary { background: #2196F3; color: white; }
        .btn-secondary { background: #607D8B; color: white; }
        .btn-danger { background: #f44336; color: white; }
        .display { font-family: monospace; font-size: 48px; text-align: center; 
                   background: #000; color: #0f0; padding: 20px; border-radius: 10px; margin: 15px 0; }
        .input-group { margin: 10px 0; }
        .input-group label { display: block; margin-bottom: 5px; }
        .input-group input, .input-group select { width: 100%; padding: 10px; box-sizing: border-box; }
        .row { display: flex; gap: 10px; }
        .row > * { flex: 1; }
    </style>
</head>
<body>
    <h1>🔢 NeuCharBox Edge LED</h1>
    <div class='display' id='display'>----</div>
    
    <div class='input-group'>
        <label>显示数字:</label>
        <input type='number' id='number' value='1234' min='-999' max='9999'>
    </div>
    <button class='btn btn-primary' onclick='showNumber()'>显示数字</button>
    
    <div class='input-group'>
        <label>显示文本 (0-9, A-F):</label>
        <input type='text' id='text' value='ABCD' maxlength='4'>
    </div>
    <button class='btn btn-primary' onclick='showText()'>显示文本</button>
    
    <div class='row'>
        <div class='input-group'>
            <label>小时:</label>
            <input type='number' id='hours' value='12' min='0' max='23'>
        </div>
        <div class='input-group'>
            <label>分钟:</label>
            <input type='number' id='minutes' value='30' min='0' max='59'>
        </div>
    </div>
    <button class='btn btn-secondary' onclick='showTime()'>显示时间</button>
    
    <div class='input-group'>
        <label>温度 (°C):</label>
        <input type='number' id='temp' value='25.5' step='0.1'>
    </div>
    <button class='btn btn-secondary' onclick='showTemp()'>显示温度</button>
    
    <div class='input-group'>
        <label>亮度 (0-7):</label>
        <input type='range' id='brightness' value='7' min='0' max='7'>
    </div>
    <button class='btn btn-secondary' onclick='setBrightness()'>设置亮度</button>
    
    <button class='btn btn-danger' onclick='clear()'>清空显示</button>
    
    <script>
        function updateDisplay() {
            fetch('/api/led/status')
                .then(r => r.json())
                .then(d => {
                    document.getElementById('display').textContent = d.data.currentDisplay || '----';
                });
        }
        function showNumber() {
            fetch('/api/led/number?value=' + document.getElementById('number').value)
                .then(() => updateDisplay());
        }
        function showText() {
            fetch('/api/led/text?value=' + document.getElementById('text').value)
                .then(() => updateDisplay());
        }
        function showTime() {
            let h = document.getElementById('hours').value;
            let m = document.getElementById('minutes').value;
            fetch('/api/led/time?hours=' + h + '&minutes=' + m)
                .then(() => updateDisplay());
        }
        function showTemp() {
            fetch('/api/led/temperature?value=' + document.getElementById('temp').value)
                .then(() => updateDisplay());
        }
        function setBrightness() {
            fetch('/api/led/brightness?value=' + document.getElementById('brightness').value)
                .then(() => updateDisplay());
        }
        function clear() {
            fetch('/api/led/clear').then(() => updateDisplay());
        }
        updateDisplay();
        setInterval(updateDisplay, 2000);
    </script>
</body>
</html>";
        }

        /// <summary>
        /// 处理获取状态请求
        /// </summary>
        private string HandleGetStatus()
        {
            var status = new DisplayStatus
            {
                CurrentDisplay = _displayService.GetCurrentDisplay(),
                Segments = _displayService.GetCurrentSegments()
            };
            return CreateJsonResponse(true, "成功", status);
        }

        /// <summary>
        /// 处理显示数字请求
        /// </summary>
        private string HandleDisplayNumber(HttpListenerRequest request)
        {
            int value = GetQueryInt(request.RawUrl, "value", 0);
            _displayService.DisplayNumber(value);
            return CreateJsonResponse(true, $"已显示数字: {value}", null);
        }

        /// <summary>
        /// 处理显示文本请求
        /// </summary>
        private string HandleDisplayText(HttpListenerRequest request)
        {
            string value = GetQueryString(request.RawUrl, "value", "");
            _displayService.Show(value);
            return CreateJsonResponse(true, $"已显示文本: {value}", null);
        }

        /// <summary>
        /// 处理显示时间请求
        /// </summary>
        private string HandleDisplayTime(HttpListenerRequest request)
        {
            int hours = GetQueryInt(request.RawUrl, "hours", 12);
            int minutes = GetQueryInt(request.RawUrl, "minutes", 0);
            _displayService.ShowTime(hours, minutes);
            return CreateJsonResponse(true, $"已显示时间: {hours:D2}:{minutes:D2}", null);
        }

        /// <summary>
        /// 处理显示温度请求
        /// </summary>
        private string HandleDisplayTemperature(HttpListenerRequest request)
        {
            string valueStr = GetQueryString(request.RawUrl, "value", "0");
            double value = 0;
            
            // 简单的 double 解析
            try
            {
                bool negative = valueStr.StartsWith("-");
                if (negative) valueStr = valueStr.Substring(1);
                
                string[] parts = valueStr.Split('.');
                int intPart = int.Parse(parts[0]);
                int decPart = parts.Length > 1 ? int.Parse(parts[1].Substring(0, 1)) : 0;
                
                value = intPart + decPart / 10.0;
                if (negative) value = -value;
            }
            catch { }
            
            _displayService.DisplayTemperature(value);
            return CreateJsonResponse(true, $"已显示温度: {value}°C", null);
        }

        /// <summary>
        /// 处理显示十六进制请求
        /// </summary>
        private string HandleDisplayHex(HttpListenerRequest request)
        {
            int value = GetQueryInt(request.RawUrl, "value", 0);
            _displayService.ShowHex(value);
            return CreateJsonResponse(true, $"已显示十六进制: {value:X4}", null);
        }

        /// <summary>
        /// 处理设置亮度请求
        /// </summary>
        private string HandleSetBrightness(HttpListenerRequest request)
        {
            int value = GetQueryInt(request.RawUrl, "value", 7);
            _displayService.SetBrightness(value);
            return CreateJsonResponse(true, $"亮度已设置为: {value}", null);
        }

        /// <summary>
        /// 处理清空显示请求
        /// </summary>
        private string HandleClear()
        {
            _displayService.Clear();
            return CreateJsonResponse(true, "显示已清空", null);
        }

        /// <summary>
        /// 从 URL 获取整数查询参数
        /// </summary>
        private int GetQueryInt(string url, string key, int defaultValue)
        {
            string value = GetQueryString(url, key, null);
            if (value != null)
            {
                if (int.TryParse(value, out int result))
                    return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// 从 URL 获取字符串查询参数
        /// </summary>
        private string GetQueryString(string url, string key, string defaultValue)
        {
            int queryIndex = url.IndexOf('?');
            if (queryIndex >= 0)
            {
                string queryString = url.Substring(queryIndex + 1);
                string[] pairs = queryString.Split('&');
                foreach (string pair in pairs)
                {
                    string[] kv = pair.Split('=');
                    if (kv.Length == 2 && kv[0] == key)
                    {
                        return UrlDecode(kv[1]);
                    }
                }
            }
            return defaultValue;
        }

        /// <summary>
        /// URL 解码
        /// </summary>
        private string UrlDecode(string s)
        {
            // 简单的 URL 解码
            return s.Replace("%20", " ")
                    .Replace("%2B", "+")
                    .Replace("%2F", "/")
                    .Replace("%3A", ":")
                    .Replace("%3D", "=")
                    .Replace("%26", "&");
        }

        /// <summary>
        /// 创建 JSON 响应
        /// </summary>
        private string CreateJsonResponse(bool success, string message, object data)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"success\":");
            sb.Append(success ? "true" : "false");
            sb.Append(",\"message\":\"");
            sb.Append(EscapeJson(message));
            sb.Append("\"");

            if (data != null)
            {
                sb.Append(",\"data\":");
                sb.Append(JsonConvert.SerializeObject(data));
            }
            else
            {
                sb.Append(",\"data\":null");
            }

            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// 转义 JSON 字符串
        /// </summary>
        private string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "";
            
            return s.Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\r")
                    .Replace("\t", "\\t");
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Stop();
        }
    }

    /// <summary>
    /// 显示状态
    /// </summary>
    public class DisplayStatus
    {
        public string CurrentDisplay { get; set; }
        public byte[] Segments { get; set; }
    }
}
