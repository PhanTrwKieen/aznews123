using System.Text.RegularExpressions;
using aznews.Models;
using aznews.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace aznews.Services
{
    public class AgentChatService
    {
        private const string SystemPrompt =
            "Bạn là trợ lý ảo của tòa soạn và cửa hàng ấn phẩm AZ News, trả lời bằng tiếng Việt, ngắn gọn, lịch sự. " +
            "Bạn có 3 nhóm công cụ: " +
            "(1) Shop: CHỈ dùng để tìm các ấn phẩm do AZ News bán (tạp chí, gói đọc...), kiểm tra giá và tồn kho; " +
            "(2) Order: tra cứu trạng thái đơn hàng và thanh toán (bắt buộc có mã đơn và số điện thoại); " +
            "(3) Article: tìm thông tin trong các bài viết tin tức của tòa soạn (bao gồm sự kiện, lễ hội, giá vé tham quan, dự án, học bổng...). " +
            "QUY TẮC BẮT BUỘC: " +
            "(1) Luôn gọi công cụ phù hợp trước khi trả lời; KHÔNG tự bịa số liệu. " +
            "(2) Nếu câu hỏi có nhiều ý, phải tra cứu đầy đủ từng ý bằng đúng công cụ tương ứng. " +
            "Nếu tìm trong Shop không thấy (ví dụ vé lễ hội, sự kiện), BẮT BUỘC gọi thêm Article.search_articles để kiểm tra trong bài viết trước khi kết luận không có thông tin. " +
            "(3) Khi tra cứu đơn hàng, nếu thiếu mã đơn hàng hoặc số điện thoại, hãy hỏi lại khách. " +
            "(4) Khi dùng thông tin từ Article, ghi nguồn ngay sau ý đó dạng [Bài 1], [Bài 2]. " +
            "(5) Nếu cả công cụ liên quan đều không có dữ liệu hoặc câu hỏi ngoài phạm vi AZ News, hãy lịch sự từ chối.";

        private readonly Kernel _kernel;
        private readonly ShopPlugin _shop;
        private readonly OrderPlugin _order;
        private readonly ArticlePlugin _article;

        public AgentChatService(
            Kernel kernel,
            ShopPlugin shop,
            OrderPlugin order,
            ArticlePlugin article)
        {
            _kernel = kernel;
            _shop = shop;
            _order = order;
            _article = article;
        }

        public async Task<RagAnswer> AnswerAsync(string question, IReadOnlyList<ChatTurn> history, CancellationToken ct)
        {
            _article.CollectedSources.Clear();

            if (!_kernel.Plugins.Contains("Shop"))
                _kernel.Plugins.AddFromObject(_shop, "Shop");
            if (!_kernel.Plugins.Contains("Order"))
                _kernel.Plugins.AddFromObject(_order, "Order");
            if (!_kernel.Plugins.Contains("Article"))
                _kernel.Plugins.AddFromObject(_article, "Article");

            var chatHistory = new ChatHistory(SystemPrompt);
            foreach (var t in history.TakeLast(6))
            {
                if (t.Role == "user") chatHistory.AddUserMessage(t.Content);
                else chatHistory.AddAssistantMessage(t.Content);
            }
            chatHistory.AddUserMessage(question);

#pragma warning disable SKEXP0001
            var settings = new OpenAIPromptExecutionSettings
            {
                Temperature = 0.2,
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            };
#pragma warning restore SKEXP0001

            var chat = _kernel.GetRequiredService<IChatCompletionService>();
            var result = await chat.GetChatMessageContentAsync(chatHistory, settings, _kernel, ct);

            string text = (result.Content ?? string.Empty).Trim();
            if (text.Length == 0)
                text = "Xin lỗi, mình chưa thể xử lý yêu cầu này. Bạn vui lòng thử diễn đạt lại.";

            var sources = FilterCitedSources(text, _article.CollectedSources);
            return new RagAnswer { Text = text, Sources = sources };
        }

        private static List<SourceDto> FilterCitedSources(string text, List<SourceDto> collected)
        {
            if (collected.Count == 0) return new List<SourceDto>();

            bool refused = text.Contains("không tìm thấy", StringComparison.OrdinalIgnoreCase);
            if (refused) return new List<SourceDto>();

            var citedNums = Regex.Matches(text, @"\[Bài\s*(\d+)\]")
                .Select(m => int.Parse(m.Groups[1].Value))
                .ToHashSet();

            if (citedNums.Count == 0) return collected.ToList();

            return collected
                .Where(s =>
                {
                    var match = Regex.Match(s.Label, @"\d+");
                    return match.Success && citedNums.Contains(int.Parse(match.Value));
                })
                .ToList();
        }
    }
}