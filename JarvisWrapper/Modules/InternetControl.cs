using System;
using System.Net.Http;
using System.Text.Json;
using System.Web;
using System.IO;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;

namespace JarvisWrapper.Modules
{
    /// <summary>
    /// Módulo de acesso à Internet - pesquisas, requisições HTTP, scraping
    /// Dá autonomia total à IA para acessar informações online
    /// </summary>
    public static class InternetControl
    {
        private static readonly HttpClient _client = new HttpClient();
        
        static InternetControl()
        {
            _client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            _client.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// Faz uma requisição GET e retorna o conteúdo
        /// </summary>
        public static string HttpGet(string url)
        {
            try
            {
                var task = Task.Run(async () => await _client.GetStringAsync(url));
                string content = task.Result;
                
                // Limitar tamanho para não sobrecarregar
                if (content.Length > 50000)
                    content = content.Substring(0, 50000) + "... (truncado)";
                
                return JsonSerializer.Serialize(new { success = true, url, length = content.Length, content });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Faz uma requisição POST
        /// </summary>
        public static string HttpPost(string url, string jsonBody)
        {
            try
            {
                var content = new StringContent(jsonBody, System.Text.Encoding.UTF8, "application/json");
                var task = Task.Run(async () => await _client.PostAsync(url, content));
                var response = task.Result;
                var responseContent = Task.Run(async () => await response.Content.ReadAsStringAsync()).Result;
                
                return JsonSerializer.Serialize(new 
                { 
                    success = response.IsSuccessStatusCode,
                    statusCode = (int)response.StatusCode,
                    content = responseContent.Length > 50000 ? responseContent.Substring(0, 50000) : responseContent
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Pesquisa no DuckDuckGo (API pública, sem necessidade de key)
        /// </summary>
        public static string SearchWeb(string query)
        {
            try
            {
                string encoded = HttpUtility.UrlEncode(query);
                string url = $"https://api.duckduckgo.com/?q={encoded}&format=json&no_html=1&skip_disambig=1";
                
                var task = Task.Run(async () => await _client.GetStringAsync(url));
                string response = task.Result;
                
                return response;
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Pesquisa no Google via scraping simples
        /// </summary>
        public static string SearchGoogle(string query)
        {
            try
            {
                string encoded = HttpUtility.UrlEncode(query);
                string url = $"https://www.google.com/search?q={encoded}";
                
                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Accept", "text/html");
                request.Headers.Add("Accept-Language", "pt-BR,pt;q=0.9,en;q=0.8");
                
                var task = Task.Run(async () => 
                {
                    var response = await _client.SendAsync(request);
                    return await response.Content.ReadAsStringAsync();
                });
                
                string html = task.Result;
                
                // Extrair títulos e links dos resultados
                var results = new List<object>();
                var titleMatches = Regex.Matches(html, @"<h3[^>]*>(.*?)</h3>", RegexOptions.Singleline);
                var linkMatches = Regex.Matches(html, @"href=""(/url\?q=|/)(https?://[^""&]+)", RegexOptions.Singleline);
                
                for (int i = 0; i < Math.Min(10, titleMatches.Count); i++)
                {
                    string title = Regex.Replace(titleMatches[i].Groups[1].Value, "<[^>]+>", "").Trim();
                    string link = i < linkMatches.Count ? linkMatches[i].Groups[2].Value : "";
                    
                    if (!string.IsNullOrEmpty(title))
                    {
                        results.Add(new { title, link });
                    }
                }
                
                return JsonSerializer.Serialize(new { query, results }, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Extrai texto limpo de uma página HTML
        /// </summary>
        public static string GetPageText(string url)
        {
            try
            {
                var task = Task.Run(async () => await _client.GetStringAsync(url));
                string html = task.Result;
                
                // Remover scripts, styles
                html = Regex.Replace(html, @"<script[^>]*>[\s\S]*?</script>", "", RegexOptions.IgnoreCase);
                html = Regex.Replace(html, @"<style[^>]*>[\s\S]*?</style>", "", RegexOptions.IgnoreCase);
                html = Regex.Replace(html, @"<head[^>]*>[\s\S]*?</head>", "", RegexOptions.IgnoreCase);
                
                // Remover tags HTML
                html = Regex.Replace(html, @"<[^>]+>", " ");
                
                // Limpar espaços extras
                html = Regex.Replace(html, @"\s+", " ").Trim();
                
                // Decodificar entidades HTML
                html = HttpUtility.HtmlDecode(html);
                
                if (html.Length > 30000)
                    html = html.Substring(0, 30000) + "... (truncado)";
                
                return JsonSerializer.Serialize(new { url, textLength = html.Length, text = html });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Download de arquivo
        /// </summary>
        public static string DownloadFile(string url, string savePath)
        {
            try
            {
                var task = Task.Run(async () =>
                {
                    var bytes = await _client.GetByteArrayAsync(url);
                    await File.WriteAllBytesAsync(savePath, bytes);
                    return bytes.Length;
                });
                
                long size = task.Result;
                
                return JsonSerializer.Serialize(new { success = true, url, savePath, sizeBytes = size });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Consulta Wikipedia
        /// </summary>
        public static string SearchWikipedia(string query, string lang = "pt")
        {
            try
            {
                string encoded = HttpUtility.UrlEncode(query);
                string url = $"https://{lang}.wikipedia.org/api/rest_v1/page/summary/{encoded}";
                
                var task = Task.Run(async () => await _client.GetStringAsync(url));
                return task.Result;
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Obtém IP público e informações de localização
        /// </summary>
        public static string GetPublicIP()
        {
            try
            {
                var task = Task.Run(async () => await _client.GetStringAsync("https://ipapi.co/json/"));
                return task.Result;
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Consulta API de clima
        /// </summary>
        public static string GetWeather(string city)
        {
            try
            {
                string encoded = HttpUtility.UrlEncode(city);
                // Usando wttr.in que não precisa de API key
                string url = $"https://wttr.in/{encoded}?format=j1";
                
                var task = Task.Run(async () => await _client.GetStringAsync(url));
                return task.Result;
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Traduz texto usando API pública
        /// </summary>
        public static string Translate(string text, string targetLang = "en")
        {
            try
            {
                string encoded = HttpUtility.UrlEncode(text);
                string url = $"https://api.mymemory.translated.net/get?q={encoded}&langpair=auto|{targetLang}";
                
                var task = Task.Run(async () => await _client.GetStringAsync(url));
                return task.Result;
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }
    }
}
