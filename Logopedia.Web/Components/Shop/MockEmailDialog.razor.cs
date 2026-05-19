using System.Net;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services.Email;
using Logopedia.Infrastructure.Services.Email.Templates;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using MudBlazor;

namespace Logopedia.Web.Components.Shop;

public partial class MockEmailDialog : ComponentBase
{
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = default!;

    [Inject] private IConfiguration Configuration { get; set; } = default!;
    [Inject] private IOptions<EmailSettings> EmailSettings { get; set; } = default!;
    [Inject] private IEmailAssetProvider AssetProvider { get; set; } = default!;

    [Parameter] public Order Order { get; set; } = default!;
    [Parameter] public List<FileAccessToken> ProductTokens { get; set; } = [];

    protected MarkupString PreviewHtml { get; private set; }

    protected override void OnParametersSet()
    {
        var baseUrl = Configuration["App:BaseUrl"] ?? "http://localhost:5085";
        var msg = OrderCompletionEmailTemplate.Build(Order, ProductTokens, baseUrl, AssetProvider.GetLogo());
        PreviewHtml = new MarkupString(
            $"<iframe srcdoc=\"{WebUtility.HtmlEncode(msg.HtmlBody)}\" class=\"mock-email-iframe\"></iframe>");
    }

    protected void Close() => MudDialog.Close();
}
