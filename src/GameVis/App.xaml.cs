using System.Windows;

namespace GameVis;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Automated smoke-test hook: --smoke-test <output.json>
        // Writes a result file and exits, so CI can verify the app really launches.
        for (int i = 0; i < e.Args.Length; i++)
        {
            if (e.Args[i] == "--smoke-test" && i + 1 < e.Args.Length)
            {
                RunSmokeTest(e.Args[i + 1]);
                return;
            }
        }

        new MainWindow().Show();
    }

    private void RunSmokeTest(string outPath)
    {
        try
        {
            var w = new MainWindow();
            w.Show();

            Dispatcher.BeginInvoke(new Action(() =>
            {
                string json;
                int code = 0;
                try
                {
                    bool ok = w.Players.Count == 12 && w.Camera is not null && w.Settings is not null;
                    json = $"{{\"ok\":{(ok ? "true" : "false")},\"players\":{w.Players.Count}," +
                           $"\"menuKey\":\"{w.Settings.MenuKey}\",\"mode\":\"sim\"}}";
                    if (!ok) code = 1;
                }
                catch (Exception ex)
                {
                    json = "{\"ok\":false,\"error\":\"" + ex.Message.Replace("\"", "'") + "\"}";
                    code = 1;
                }

                try { System.IO.File.WriteAllText(outPath, json); } catch { }
                Shutdown(code);
            }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
        catch (Exception ex)
        {
            string result = "{\"ok\":false,\"error\":\"" + ex.Message.Replace("\"", "'") + "\"}";
            try { System.IO.File.WriteAllText(outPath, result); } catch { }
            Shutdown(1);
        }
    }
}
