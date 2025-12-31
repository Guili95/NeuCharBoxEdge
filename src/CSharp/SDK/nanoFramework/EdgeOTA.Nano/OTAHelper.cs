// NeuCharBox Edge OTA - .NET nanoFramework 版本
// OTA 帮助类 - 用于固件更新检查和下载

using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using nanoFramework.Json;
using EdgeOTA.Nano.Entity;
using EdgeOTA.Nano.Request;
using EdgeOTA.Nano.Response;

namespace EdgeOTA.Nano
{
    /// <summary>
    /// OTA帮助类（适用于 .NET nanoFramework）
    /// </summary>
    public static class OTAHelper
    {
        /// <summary>
        /// 默认远程版本标识
        /// </summary>
        public const string DefaultRemoteVersion = "初始版本";

        /// <summary>
        /// 后端固件类型
        /// </summary>
        public const string FirmwareType_Backend = "backend";

        /// <summary>
        /// 前端固件类型
        /// </summary>
        public const string FirmwareType_Frontend = "frontend";

        /// <summary>
        /// 边缘设备固件类型
        /// </summary>
        public const string FirmwareType_Edge = "edge";

        // 文件存储路径（nanoFramework 使用内部存储）
        private const string VersionFileName = "I:\\OTAVersion.json";
        private const string VersionDownloadDir = "I:\\OTADownload";

        /// <summary>
        /// HTTP 请求超时时间（毫秒）
        /// </summary>
        public static int HttpTimeout = 60000;

        /// <summary>
        /// 获取版本文件路径
        /// </summary>
        public static string GetVersionFilePath()
        {
            return VersionFileName;
        }

        /// <summary>
        /// 获取下载目录路径
        /// </summary>
        public static string GetVersionDownloadDir()
        {
            return VersionDownloadDir;
        }

        /// <summary>
        /// 获取OTA配置（同步版本）
        /// </summary>
        /// <param name="uid">用户ID</param>
        /// <param name="did">设备ID</param>
        /// <param name="firmwareType">固件类型</param>
        /// <returns>配置信息和配置列表</returns>
        public static OTAConfig GetOTAConfig(string uid, string did, string firmwareType)
        {
            try
            {
                if (File.Exists(VersionFileName))
                {
                    string json = ReadFileContent(VersionFileName);
                    if (!string.IsNullOrEmpty(json))
                    {
                        // nanoFramework.Json 反序列化
                        var configs = (OTAConfig[])JsonConvert.DeserializeObject(json, typeof(OTAConfig[]));
                        if (configs != null)
                        {
                            foreach (var config in configs)
                            {
                                if (config.FirmwareType == firmwareType &&
                                    config.DID == did &&
                                    config.UID == uid)
                                {
                                    return config;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetOTAConfig 错误: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// 保存OTA配置
        /// </summary>
        /// <param name="config">配置信息</param>
        public static void SaveOTAConfig(OTAConfig config)
        {
            try
            {
                // 读取现有配置
                OTAConfig[] existingConfigs = null;
                if (File.Exists(VersionFileName))
                {
                    string json = ReadFileContent(VersionFileName);
                    if (!string.IsNullOrEmpty(json))
                    {
                        existingConfigs = (OTAConfig[])JsonConvert.DeserializeObject(json, typeof(OTAConfig[]));
                    }
                }

                // 更新或添加配置
                bool found = false;
                if (existingConfigs != null)
                {
                    for (int i = 0; i < existingConfigs.Length; i++)
                    {
                        if (existingConfigs[i].FirmwareType == config.FirmwareType &&
                            existingConfigs[i].DID == config.DID &&
                            existingConfigs[i].UID == config.UID)
                        {
                            existingConfigs[i] = config;
                            found = true;
                            break;
                        }
                    }
                }

                OTAConfig[] newConfigs;
                if (found)
                {
                    newConfigs = existingConfigs;
                }
                else
                {
                    int oldLength = existingConfigs?.Length ?? 0;
                    newConfigs = new OTAConfig[oldLength + 1];
                    if (existingConfigs != null)
                    {
                        Array.Copy(existingConfigs, newConfigs, oldLength);
                    }
                    newConfigs[oldLength] = config;
                }

                // 保存到文件
                string newJson = JsonConvert.SerializeObject(newConfigs);
                WriteFileContent(VersionFileName, newJson);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SaveOTAConfig 错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取远程版本信息
        /// </summary>
        /// <param name="url">服务器URL</param>
        /// <param name="api">API路径</param>
        /// <param name="req">请求参数</param>
        /// <param name="token">认证令牌</param>
        /// <returns>响应结果</returns>
        public static OTAStringResponse GetRemoteVersionInfo(string url, string api, GetRemoteVersionInfoRequest req, string token)
        {
            try
            {
                // 构建请求URL
                url = url.TrimEnd('/');
                if (!api.StartsWith("/"))
                {
                    api = "/" + api;
                }

                string queryString = $"did={UrlEncode(req.DID)}&uid={UrlEncode(req.UID)}&firmwareType={UrlEncode(req.FirmwareType)}&appKey={UrlEncode(req.AppKey)}&appSecret={UrlEncode(req.AppSecret)}";
                string requestUrl = $"{url}{api}?{queryString}";

                Debug.WriteLine($"请求更新包: {requestUrl}");

                // 创建HTTP请求
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(requestUrl);
                request.Method = "GET";
                request.Timeout = HttpTimeout;

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Add("Authorization", $"Bearer {token}");
                }

                // 获取响应
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        Debug.WriteLine($"服务器返回错误: {(int)response.StatusCode}");
                        return new OTAStringResponse(false, $"服务器返回错误: {(int)response.StatusCode}");
                    }

                    using (Stream stream = response.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string content = reader.ReadToEnd();
                        
                        // 解析响应
                        var resOTAResponse = (OTARemoteResponse)JsonConvert.DeserializeObject(content, typeof(OTARemoteResponse));

                        if (resOTAResponse == null)
                        {
                            return new OTAStringResponse(false, "无法获取远程版本信息");
                        }

                        if (!resOTAResponse.Success)
                        {
                            return new OTAStringResponse(false, resOTAResponse.Message);
                        }

                        if (resOTAResponse.Data == null)
                        {
                            return new OTAStringResponse(false, "远程固件版本为空");
                        }

                        // 更新本地配置
                        var findOTAConfig = GetOTAConfig(req.UID, req.DID, req.FirmwareType);
                        if (findOTAConfig == null)
                        {
                            findOTAConfig = new OTAConfig
                            {
                                FirmwareType = req.FirmwareType,
                                DID = req.DID,
                                UID = req.UID,
                                CurrentVersion = DefaultRemoteVersion,
                                RemoteVersion = string.Empty,
                                RemoteFilePath = string.Empty,
                                IgnoreVersion = string.Empty,
                                FilePath = string.Empty
                            };
                        }

                        if (findOTAConfig.RemoteVersion != resOTAResponse.Data.FirmwareVersion)
                        {
                            findOTAConfig.RemoteVersion = resOTAResponse.Data.FirmwareVersion;
                            findOTAConfig.RemoteFilePath = resOTAResponse.Data.FirmwarePackage;
                            SaveOTAConfig(findOTAConfig);
                        }

                        return new OTAStringResponse(true, string.Empty, findOTAConfig.RemoteVersion);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"获取远程版本信息失败: {ex.Message}");
                return new OTAStringResponse(false, ex.Message);
            }
        }

        /// <summary>
        /// 检查是否需要更新
        /// </summary>
        /// <param name="req">请求参数</param>
        /// <returns>检查结果</returns>
        public static CheckForUpdateOTAResponse CheckForUpdate(CheckForUpdateRequest req)
        {
            try
            {
                var findOTAConfig = GetOTAConfig(req.UID, req.DID, req.FirmwareType);
                
                if (findOTAConfig == null)
                {
                    return new CheckForUpdateOTAResponse(false, "版本信息不存在");
                }

                if (string.IsNullOrEmpty(findOTAConfig.RemoteVersion))
                {
                    return new CheckForUpdateOTAResponse(false, "远程版本号为空");
                }

                var checkResult = new CheckForUpdateResponse
                {
                    CurrentVersion = findOTAConfig.CurrentVersion,
                    RemoteVersion = findOTAConfig.RemoteVersion
                };

                if (findOTAConfig.IgnoreVersion != findOTAConfig.RemoteVersion &&
                    findOTAConfig.CurrentVersion != findOTAConfig.RemoteVersion)
                {
                    checkResult.IsNeedUpdate = true;
                    return new CheckForUpdateOTAResponse(true, "有新版本", checkResult);
                }
                else
                {
                    checkResult.IsNeedUpdate = false;
                    return new CheckForUpdateOTAResponse(true, "没有新版本", checkResult);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"检查更新失败: {ex.Message}");
                return new CheckForUpdateOTAResponse(false, ex.Message);
            }
        }

        /// <summary>
        /// 下载更新包
        /// </summary>
        /// <param name="req">下载请求</param>
        /// <param name="token">认证令牌</param>
        /// <returns>下载结果</returns>
        public static OTAStringResponse DownloadUpdate(DownloadUpdateRequest req, string token)
        {
            try
            {
                req.BaseUrl = req.BaseUrl.TrimEnd('/');

                var findOTAConfig = GetOTAConfig(req.UID, req.DID, req.FirmwareType);
                if (findOTAConfig == null)
                {
                    return new OTAStringResponse(false, "版本信息不存在");
                }

                if (string.IsNullOrEmpty(findOTAConfig.RemoteFilePath))
                {
                    return new OTAStringResponse(false, "更新包下载地址为空");
                }

                string remotePackUrl = req.BaseUrl + findOTAConfig.RemoteFilePath;
                string fileName = GetFileName(remotePackUrl);
                string downloadPath = VersionDownloadDir + "\\" + fileName;

                Debug.WriteLine($"开始下载更新包: {remotePackUrl}");

                // 确保下载目录存在
                EnsureDirectoryExists(VersionDownloadDir);

                // 检查文件是否已存在
                if (File.Exists(downloadPath))
                {
                    Debug.WriteLine($"更新包已存在，跳过下载: {downloadPath}");
                    return new OTAStringResponse(true, "更新包已存在", downloadPath);
                }

                // 下载文件
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(remotePackUrl);
                request.Method = "GET";
                request.Timeout = HttpTimeout * 5; // 下载文件需要更长时间

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Add("Authorization", $"Bearer {token}");
                }

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        return new OTAStringResponse(false, $"下载失败: {(int)response.StatusCode}");
                    }

                    using (Stream responseStream = response.GetResponseStream())
                    using (FileStream fileStream = new FileStream(downloadPath, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buffer = new byte[4096];
                        int bytesRead;
                        while ((bytesRead = responseStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            fileStream.Write(buffer, 0, bytesRead);
                        }
                    }
                }

                Debug.WriteLine($"更新包下载完成: {downloadPath}");
                return new OTAStringResponse(true, "下载成功", downloadPath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"下载更新包失败: {ex.Message}");
                return new OTAStringResponse(false, ex.Message);
            }
        }

        #region 辅助方法

        /// <summary>
        /// URL编码
        /// </summary>
        private static string UrlEncode(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            StringBuilder result = new StringBuilder();
            foreach (char c in value)
            {
                if ((c >= 'a' && c <= 'z') ||
                    (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') ||
                    c == '-' || c == '_' || c == '.' || c == '~')
                {
                    result.Append(c);
                }
                else
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(c.ToString());
                    foreach (byte b in bytes)
                    {
                        result.Append('%');
                        result.Append(b.ToString("X2"));
                    }
                }
            }
            return result.ToString();
        }

        /// <summary>
        /// 从URL获取文件名
        /// </summary>
        private static string GetFileName(string url)
        {
            int lastSlash = url.LastIndexOf('/');
            if (lastSlash >= 0 && lastSlash < url.Length - 1)
            {
                string fileName = url.Substring(lastSlash + 1);
                int queryIndex = fileName.IndexOf('?');
                if (queryIndex > 0)
                {
                    fileName = fileName.Substring(0, queryIndex);
                }
                return fileName;
            }
            return "firmware.bin";
        }

        /// <summary>
        /// 确保目录存在
        /// </summary>
        private static void EnsureDirectoryExists(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }

        /// <summary>
        /// 读取文件内容
        /// </summary>
        private static string ReadFileContent(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
            using (StreamReader reader = new StreamReader(fs))
            {
                return reader.ReadToEnd();
            }
        }

        /// <summary>
        /// 写入文件内容
        /// </summary>
        private static void WriteFileContent(string path, string content)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new StreamWriter(fs))
            {
                writer.Write(content);
            }
        }

        #endregion
    }

    /// <summary>
    /// 远程服务器响应包装类（用于JSON反序列化）
    /// </summary>
    public class OTARemoteResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public OTAResponse Data { get; set; }
    }
}
