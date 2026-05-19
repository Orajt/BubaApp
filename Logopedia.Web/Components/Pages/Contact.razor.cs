using Microsoft.AspNetCore.Components;

namespace Logopedia.Web.Components.Pages;

public partial class Contact : ComponentBase
{
    private const string GoogleMapsDirectionsUrl =
        "https://www.google.com/maps/dir/?api=1&destination=ul.+Zwyci%C4%99stwa+11+lok.+325%2C+11-040+Dobre+Miasto";

    private const string GoogleMapsEmbedUrl =
        "https://maps.google.com/maps?q=ul.+Zwyci%C4%99stwa+11+lok.+325%2C+11-040+Dobre+Miasto&hl=pl&z=15&output=embed";
}
