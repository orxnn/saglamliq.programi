using System.Globalization;

namespace SaglamliqProqrami;

static class Program
{
    [STAThread]
    static void Main()
    {
        try { CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = new CultureInfo("az-Latn-AZ"); } catch { }
        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
    }
}
