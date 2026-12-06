using System.Diagnostics;

namespace AppTrace.Autostart
{
    internal class ListAutoruns
    {
        private void Shell_excecute()
        {


            var AutoRun = new ProcessStartInfo
            {
                FileName = "autorunsc64.exe",
                Arguments = "-m -accepteula",
                UseShellExecute = false,      // Muss false sein für StandardOutput/StandardError
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true

            };

            using var psi = Process.Start(AutoRun)!;

            var outpout = psi.StandardOutput.ReadToEnd();
            var error = psi.StandardError.ReadToEnd();
            psi.WaitForExit();
            Debug.WriteLine($"Output: {outpout}");
        }
    }
}
