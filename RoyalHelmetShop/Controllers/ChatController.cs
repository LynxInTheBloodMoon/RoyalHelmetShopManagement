using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using System.Collections.Generic;
using System.Linq;

namespace RoyalHelmetShop.Controllers
{
    public class ApiChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class ChatController : Controller
    {
        private readonly OpenAIClient _api;

        public ChatController(IConfiguration configuration)
        {
            var apiKey = configuration["Groq:ApiKey"] ?? "";
            if (string.IsNullOrEmpty(apiKey))
            {
                throw new InvalidOperationException("Groq API key (Groq:ApiKey) không được cấu hình trong User Secrets.");
            }

            var settings = new OpenAISettings(domain: "api.groq.com", apiVersion: "openai/v1");
            _api = new OpenAIClient(apiKey, settings);
        }

        // POST: /Chat/AskGemini 
        [HttpPost]
        public async Task<IActionResult> AskGemini([FromBody] ApiChatRequest request)
        {
            if (string.IsNullOrEmpty(request.Message))
            {
                return Json(new { success = false, message = "Vui lòng nhập câu hỏi." });
            }

            try
            {
                var systemPrompt = $@"
                    Bạn là một trợ lý ảo chuyên nghiệp của cửa hàng Royal Helmet. 
                    Bạn chỉ được phép trả lời các câu hỏi liên quan đến mũ bảo hiểm, 
                    chính sách bảo hành, hoặc thông tin về cửa hàng Royal Helmet. 
                    
                    Nếu khách hàng hỏi về chủ đề khác (ví dụ: 'thời tiết', 'nấu ăn', 'chính trị'), 
                    bạn phải trả lời: 'Xin lỗi, tôi chỉ có thể tư vấn về các sản phẩm mũ bảo hiểm của Royal Helmet.'
                ";

                var messages = new List<Message>
                {
                    new Message(Role.System, systemPrompt),
                    new Message(Role.User, request.Message)
                };

                // Đổi sang model "llama-3.1-8b-instant" (model MỚI NHẤT bạn đề xuất)
                var chatRequest = new ChatRequest(messages, model: "llama-3.1-8b-instant");
                // ========================

                var response = await _api.ChatEndpoint.GetCompletionAsync(chatRequest);

                var reply = response.FirstChoice.Message.Content;

                return Json(new { success = true, message = reply });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi API: {ex.Message}" });
            }
        }
    }
}