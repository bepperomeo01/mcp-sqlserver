// Tests for the rules in coding-rules.yml, run with `semgrep --test`.
// "ruleid: <id>" marks a line the rule must report; "ok: <id>" a line it must not report.
// This file is not part of any project: it is never compiled.

using System.Data.Common;
using System.Threading.Tasks;

public class CodingRulesSamples
{
    public async Task<int> Blocking(Task<int> task)
    {
        // ruleid: no-blocking-result
        var a = task.Result;

        // ruleid: no-blocking-wait
        task.Wait();

        // ok: no-blocking-result
        var b = await task;

        return a + b;
    }

    public void Exceptions()
    {
        // ruleid: no-empty-catch
        try { DoWork(); } catch { }

        // ruleid: no-empty-catch
        try { DoWork(); } catch (System.Exception ex) { }

        // ok: no-empty-catch
        try { DoWork(); } catch (System.Exception ex) { Log(ex); throw; }
    }

    public async Task Database(DbCommand command, int[] ids)
    {
        foreach (var id in ids)
        {
            // ruleid: no-database-call-in-loop
            await command.ExecuteNonQueryAsync();
        }

        for (var i = 0; i < ids.Length; i++)
        {
            // ruleid: no-database-call-in-loop
            command.ExecuteScalar();
        }

        // ok: no-database-call-in-loop
        await command.ExecuteNonQueryAsync();
    }

    private void DoWork() { }

    private void Log(System.Exception ex) { }
}
