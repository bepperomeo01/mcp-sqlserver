using System.Text;

namespace McpSqlServer.Host;

// Hidden input: nothing is echoed, so the password never appears in the terminal (or in a transcript of it).
internal static class ConsolePasswordPrompt
{
    public static string Read(string prompt)
    {
        Console.Error.Write(prompt);

        // Redirected input (a pipe or a script): there is no console to hide anything from.
        if (Console.IsInputRedirected)
        {
            return Console.In.ReadLine() ?? string.Empty;
        }

        // Ctrl+C arrives as a key here, so it can abort the prompt instead of waiting for Enter.
        var treatControlCAsInput = Console.TreatControlCAsInput;
        Console.TreatControlCAsInput = true;
        try
        {
            return ReadHidden();
        }
        finally
        {
            Console.TreatControlCAsInput = treatControlCAsInput;
            Console.Error.WriteLine();
        }
    }

    private static string ReadHidden()
    {
        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control))
            {
                throw new OperationCanceledException("Password entry cancelled.");
            }

            if (key.Key == ConsoleKey.Enter)
            {
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
    }
}