using Microsoft.AspNetCore.Components;

namespace Logopedia.Web.Components.Pages;

public partial class TooManyRequests : ComponentBase
{
    [SupplyParameterFromQuery(Name = "retry")]
    public int? RetrySeconds { get; set; }

    protected override void OnParametersSet()
    {
        if (RetrySeconds is > 3600)
            RetrySeconds = 3600;
        if (RetrySeconds is < 0)
            RetrySeconds = null;
    }
}
