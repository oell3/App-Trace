using System.Diagnostics;

namespace AppTrace.Helpers
{
    class Uninstall
    {
        public static int UninstallProgram(string uninstallPath, string[]? param)
        {
            var arguments = "";

            if (param != null)
            {
                arguments = string.Join(" ", param);
            }

            var process = new ProcessStartInfo
            {
                FileName = uninstallPath,
                Arguments = arguments,
                UseShellExecute = false,      // Muss false sein für StandardOutput/StandardError
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true

            };
            try
            {
                var test = System.Diagnostics.Process.Start(process);
                if (test != null)
                {
                    return -1;
                }
                test.WaitForExit();

                if (test.ExitCode != 0)
                {
                    return -1;
                }

            }
            catch (Exception ex)
            {
                // Handle exceptions (e.g., log the error, show a message to the user, etc.)
                Console.WriteLine($"Error starting uninstaller: {ex.Message}");
                return -1;
            }

            return 0;

        }
    }
}
