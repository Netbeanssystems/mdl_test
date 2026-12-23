using Application.ServiceInterfaces;
using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IOFile = System.IO.File;
namespace WebSite.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientService _httpClient;
        private readonly INotyfService _notyf;
        private readonly IWebHostEnvironment _env;

        private const int MaxPopupImages = 3;
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };

        public IndexModel(IHttpClientService httpClient, INotyfService notyf, IWebHostEnvironment env)
        {
            _httpClient = httpClient;
            _notyf = notyf;
            _env = env;
        }

        public List<string> PopupImages { get; private set; } = new();

        public IActionResult OnGetAsync()
        {
            if (HttpContext.Session.GetString("Lang") == null)
            {
                HttpContext.Session.SetString("Lang", "English");
            }

            LoadPopupImages();
            return Page();
        }

        private void LoadPopupImages()
        {
            try
            {
                var dir = Path.Combine(_env.WebRootPath, "assets", "images", "popup");
                if (!Directory.Exists(dir)) return;

                PopupImages = Directory.EnumerateFiles(dir)
                    .Where(f => AllowedExt.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                    .Take(MaxPopupImages)
                    .Select(f => "/assets/images/popup/"
                                 + Uri.EscapeDataString(Path.GetFileName(f))
                                 + "?v=" + IOFile.GetLastWriteTimeUtc(f).Ticks)
                    .ToList();
            }
            catch
            {
                PopupImages = new(); // popup is optional; never break the home page
            }
        }

        public async Task<IActionResult> OnGetChatBotData()
        {
            var modelResponse = await _httpClient.GetAsync("ChatBot/GetData/", false).ConfigureAwait(false);
            if (modelResponse == "unauthorized") return RedirectToPage("/Index");
            var result = !string.IsNullOrEmpty(modelResponse) ? JsonConvert.DeserializeObject<string>(modelResponse) : null;
            return new JsonResult(result);
        }

        public async Task<IActionResult> OnGetChatBotChildData(int id)
        {
            var modelResponse = await _httpClient.GetAsync("ChatBot/GetChildData/" + id + "", false).ConfigureAwait(false);
            if (modelResponse == "unauthorized") return RedirectToPage("/Index");
            var result = !string.IsNullOrEmpty(modelResponse) ? JsonConvert.DeserializeObject<string>(modelResponse) : null;
            return new JsonResult(result);
        }

        public async Task<IActionResult> OnGetChatBotQuestionsData(int id)
        {
            var modelResponse = await _httpClient.GetAsync("ChatBot/GetQuestionsData/" + id + "", false).ConfigureAwait(false);
            if (modelResponse == "unauthorized") return RedirectToPage("/Index");
            var result = !string.IsNullOrEmpty(modelResponse) ? JsonConvert.DeserializeObject<string>(modelResponse) : null;
            return new JsonResult(result);
        }

        public async Task<IActionResult> OnGetChatBotAnswersData(int id)
        {
            var modelResponse = await _httpClient.GetAsync("ChatBot/GetAnswersData/" + id + "", false).ConfigureAwait(false);
            if (modelResponse == "unauthorized") return RedirectToPage("/Index");
            var result = !string.IsNullOrEmpty(modelResponse) ? JsonConvert.DeserializeObject<string>(modelResponse) : null;
            return new JsonResult(result);
        }
    }
}