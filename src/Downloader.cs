using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace ObsAppearanceStudio
{
    internal sealed class DownloadProgress
    {
        public long Total;
        public long Done;
        public string Status = "";
    }

    internal sealed class Downloader
    {
        public const string DownloadDirName = "downloads";
        /// <summary>仅 QA 构建使用：覆盖默认缓存目录（免去测试时写入真实用户数据目录）。正式版始终为 null。</summary>
        public static string OverrideCacheDir;
        private readonly string _cacheDir;

        /// <param name="cacheDir">缓存目录；为空时使用 %LOCALAPPDATA%\OBSAppearanceStudio\downloads（或 QA 覆盖目录）。</param>
        public Downloader(string cacheDir = null)
        {
            if (string.IsNullOrEmpty(cacheDir)) cacheDir = OverrideCacheDir;
            _cacheDir = string.IsNullOrEmpty(cacheDir) ? Path.Combine(Util.DataDir, DownloadDirName) : cacheDir;
            if (!Directory.Exists(_cacheDir)) Directory.CreateDirectory(_cacheDir);
        }

        public string CacheDir { get { return _cacheDir; } }

        public sealed class Result
        {
            public bool Ok;
            public string FilePath = "";
            public string Error = "";
        }

        /// <summary>
        /// 下载到缓存目录；支持 Range 续传、镜像回退与 SHA256 校验。
        /// 返回前会做一次完整校验；失败时删除 .part。
        /// </summary>
        public Result Fetch(string url, string mirrorUrl, string fileName, long expectedSize,
            string expectedSha256, Action<DownloadProgress> progress, Func<bool> cancelled)
        {
            Result r = new Result();
            // 部分 Windows 10 机器的 .NET 默认不启用 TLS 1.2；显式开启（3072）以兼容 CDN。
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
            string dest = Path.Combine(_cacheDir, fileName);
            string part = dest + ".part";

            if (File.Exists(dest) && expectedSize > 0 && new FileInfo(dest).Length == expectedSize)
            {
                if (string.IsNullOrEmpty(expectedSha256) ||
                    string.Equals(Util.Sha256File(dest), expectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    if (progress != null)
                    {
                        DownloadProgress cp = new DownloadProgress();
                        cp.Done = expectedSize; cp.Total = expectedSize; cp.Status = fileName + "（使用本地缓存）";
                        progress(cp);
                    }
                    r.Ok = true;
                    r.FilePath = dest;
                    r.Error = "";
                    return r;
                }
                try { File.Delete(dest); } catch { }
            }

            List<string> urls = new List<string>();
            if (!string.IsNullOrEmpty(url)) urls.Add(url);
            if (!string.IsNullOrEmpty(mirrorUrl) && !string.Equals(mirrorUrl, url, StringComparison.OrdinalIgnoreCase))
                urls.Add(mirrorUrl);

            string lastError = "";
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (cancelled != null && cancelled()) { r.Error = "已取消"; return r; }
                for (int ui = 0; ui < urls.Count; ui++)
                {
                    try
                    {
                        DownloadOne(urls[ui], part, fileName, expectedSize, progress, cancelled);
                        if (expectedSize > 0)
                        {
                            long len = new FileInfo(part).Length;
                            if (len != expectedSize)
                                throw new IOException("大小不符：" + len + " / " + expectedSize);
                        }
                        if (!string.IsNullOrEmpty(expectedSha256))
                        {
                            string sha = Util.Sha256File(part);
                            if (!string.Equals(sha, expectedSha256, StringComparison.OrdinalIgnoreCase))
                                throw new IOException("SHA256 校验失败");
                        }
                        if (File.Exists(dest)) File.Delete(dest);
                        File.Move(part, dest);
                        r.Ok = true;
                        r.FilePath = dest;
                        return r;
                    }
                    catch (Exception ex)
                    {
                        lastError = ex.Message;
                        Util.Log("下载失败 " + urls[ui] + " : " + ex.Message);
                    }
                }
                System.Threading.Thread.Sleep(600);
            }

            try { if (File.Exists(part)) File.Delete(part); } catch { }
            r.Error = lastError.Length == 0 ? "下载失败" : lastError;
            return r;
        }

        private void DownloadOne(string url, string part, string fileName, long expectedSize,
            Action<DownloadProgress> progress, Func<bool> cancelled)
        {
            long have = 0;
            if (File.Exists(part)) have = new FileInfo(part).Length;
            if (expectedSize > 0 && have >= expectedSize) have = 0;
            if (have > 0 && expectedSize > 0 && have > expectedSize) { try { File.Delete(part); } catch { } have = 0; }

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "OBSAppearanceStudio/1.0";
            req.Timeout = 20000;
            req.ReadWriteTimeout = 30000;
            req.AllowAutoRedirect = true;
            req.KeepAlive = false;
            req.Proxy = null;
            if (have > 0) req.AddRange(have);

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                long total = expectedSize;
                if (total <= 0 && resp.ContentLength > 0) total = resp.ContentLength + have;

                if (resp.StatusCode == HttpStatusCode.OK && have > 0)
                {
                    // 服务器忽略 Range：从头写
                    have = 0;
                    try { if (File.Exists(part)) File.Delete(part); } catch { }
                }
                else if (resp.StatusCode != HttpStatusCode.OK &&
                         resp.StatusCode != HttpStatusCode.PartialContent)
                {
                    throw new IOException("HTTP " + (int)resp.StatusCode);
                }

                using (Stream s = resp.GetResponseStream())
                using (FileStream fs = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create,
                    FileAccess.Write, FileShare.None))
                {
                    byte[] buf = new byte[64 * 1024];
                    long done = have;
                    DateTime last = DateTime.UtcNow;
                    while (true)
                    {
                        if (cancelled != null && cancelled()) throw new IOException("已取消");
                        int n = s.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        fs.Write(buf, 0, n);
                        done += n;
                        if (progress != null && (DateTime.UtcNow - last).TotalMilliseconds > 120)
                        {
                            last = DateTime.UtcNow;
                            DownloadProgress p = new DownloadProgress();
                            p.Done = done;
                            p.Total = total;
                            p.Status = fileName;
                            progress(p);
                        }
                    }
                    if (progress != null)
                    {
                        DownloadProgress p = new DownloadProgress();
                        p.Done = done;
                        p.Total = total;
                        p.Status = fileName;
                        progress(p);
                    }
                }
            }
        }
    }
}
