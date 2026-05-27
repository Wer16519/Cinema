using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Cinema.Helpers
{
    public static class ImageHelper
    {
        private static readonly HttpClient _http = CreateHttpClient();
        private static readonly ConcurrentDictionary<string, BitmapImage> _cache = new();
        private static readonly SemaphoreSlim _gate = new(6, 6);
        private static readonly string _logPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "image_errors.log");

        private static HttpClient CreateHttpClient()
        {
            // Разрешаем все версии TLS - на всякий случай
            System.Net.ServicePointManager.SecurityProtocol =
                System.Net.SecurityProtocolType.Tls12 | System.Net.SecurityProtocolType.Tls13;

            var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
                AllowAutoRedirect = true
            };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36");
            client.DefaultRequestHeaders.Accept.ParseAdd("image/avif,image/webp,image/apng,image/*,*/*;q=0.8");
            return client;
        }

        private static void LogError(string url, string error)
        {
            try
            {
                File.AppendAllText(_logPath,
                    $"[{DateTime.Now:H:mm:ss}] {url}{Environment.NewLine}    -> {error}{Environment.NewLine}");
            }
            catch { }
            System.Diagnostics.Debug.WriteLine($"[ImageHelper] {url} -> {error}");
        }

        // <summary>
        // Загружает картинку асинхронно. Если url пустой/битый - target.Source останется null.
        /// </summary>
        public static async void SetImage(Image target, string? url, int decodePixelWidth = 400)
        {
            if (target == null) return;
            target.Source = null;

            if (string.IsNullOrWhiteSpace(url)) return;
            url = url.Trim();

            if (_cache.TryGetValue(url, out var cached))
            {
                target.Source = cached;
                return;
            }

            try
            {
                await _gate.WaitAsync();
                try
                {
                    if (_cache.TryGetValue(url, out cached))
                    {
                        target.Source = cached;
                        return;
                    }

                    var bmp = await DownloadAsync(url, decodePixelWidth);
                    if (bmp != null)
                    {
                        _cache[url] = bmp;
                        if (target.Dispatcher.CheckAccess())
                            target.Source = bmp;
                        else
                            await target.Dispatcher.InvokeAsync(() => target.Source = bmp);
                    }
                }
                finally
                {
                    _gate.Release();
                }
            }
            catch (Exception ex)
            {
                LogError(url, ex.Message);
            }
        }

        private static async Task<BitmapImage?> DownloadAsync(string url, int decodePixelWidth)
        {
            // СПОСОБ 1: HttpClient (чаще всего работает)
            try
            {
                using var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseContentRead);
                if (!resp.IsSuccessStatusCode)
                {
                    LogError(url, $"HTP {(int)resp.StatusCode} {resp.ReasonPhrase}");
                }
                else
                {
                    var bytes = await resp.Content.ReadAsByteArrayAsync();
                    return DecodeBytes(bytes, decodePixelWidth);
                }
            }
            catch (Exception ex)
            {
                LogError(url, "HttpClient: " + ex.Message);
            }

            // СПОСОБ 2: WebClient как fallback (старый, но иногда работает там где HttpClient нет)
            try
            {
                using var wc = new System.Net.WebClient();
                wc.Headers.Add("User-Agent",
                    "Mozila/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36");
                var bytes = await wc.DownloadDataTaskAsync(url);
                return DecodeBytes(bytes, decodePixelWidth);
            }
            catch (Exception ex)
            {
                LogError(url, "WebClient: " + ex.Message);
            }

            return null;
        }

        private static BitmapImage? DecodeBytes(byte[] bytes, int decodePixelWidth)
        {
            try
            {
                var bmp = new BitmapImage();
                using var ms = new MemoryStream(bytes);
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                if (decodePixelWidth > 0) bmp.DecodePixelWidth = decodePixelWidth;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[ImageHelper] decode failed: " + ex.Message);
                return null;
            }
        }
    }
}