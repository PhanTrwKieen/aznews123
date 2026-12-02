using aznew.Models;
using aznews.Helpers;
using aznews.Models;
using aznews.Plugins;
using aznews.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.SemanticKernel;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình VnPayOptions từ appsettings.json
builder.Services.Configure<VnPayOptions>(
    builder.Configuration.GetSection("VnPay"));

// ===== TH12: Đăng ký các dịch vụ VNPay & Tác vụ nền (BackgroundService) =====
builder.Services.AddScoped<VnPayService>();
builder.Services.AddScoped<PaymentResultService>();
builder.Services.AddHostedService<PendingPaymentCleanupService>();

// ===== TH13: Chatbot & RAG =====
#pragma warning disable SKEXP0010
builder.Services.AddTransient<Kernel>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    string modelId = cfg["AI:Model"]
        ?? cfg["AI:ModelId"]
        ?? throw new InvalidOperationException("Thiếu AI:Model trong appsettings.json");
    string apiKey = cfg["AI:ApiKey"]
        ?? throw new InvalidOperationException("Thiếu AI:ApiKey (User Secrets)");
    string endpoint = cfg["AI:Endpoint"] ?? "";

    var kb = Kernel.CreateBuilder();
    if (string.IsNullOrWhiteSpace(endpoint))
        kb.AddOpenAIChatCompletion(modelId: modelId, apiKey: apiKey);
    else
        kb.AddOpenAIChatCompletion(modelId: modelId, endpoint: new Uri(endpoint), apiKey: apiKey);

    return kb.Build();
});
#pragma warning restore SKEXP0010

builder.Services.Configure<RagOptions>(builder.Configuration.GetSection("Rag"));
builder.Services.AddHttpClient<EmbeddingClient>();
builder.Services.AddScoped<PostIndexer>();
builder.Services.AddScoped<PostRetriever>();
builder.Services.AddScoped<RagChatService>();

// ===== TH14: Function Calling & Hybrid Agent =====
builder.Services.AddScoped<ShopPlugin>();
builder.Services.AddScoped<OrderPlugin>();
builder.Services.AddScoped<ArticlePlugin>();
builder.Services.AddScoped<AgentChatService>();

// Lấy chuỗi kết nối từ appsettings.json
var connection = builder.Configuration.GetConnectionString("DefaultConnection");

// Đăng ký DataContext
builder.Services.AddDbContext<DataContext>(options => options.UseSqlServer(connection));

// Add services to the container.
builder.Services.AddControllersWithViews();

// Cấu hình Session cho giỏ hàng & lịch sử chat
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(Directory.GetCurrentDirectory(), "uploads")
    ),
    RequestPath = "/files"
});

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();