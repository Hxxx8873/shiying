namespace ShiYing.Tests;

internal static class Check
{
    public static int Passed;
    public static int Failed;

    public static void True(bool condition, string name)
    {
        if (condition)
        {
            Passed++;
            return;
        }
        Failed++;
        Console.WriteLine($"FAIL: {name}");
    }

    public static void Equal<T>(T expected, T actual, string name)
    {
        if (EqualityComparer<T>.Default.Equals(expected, actual))
        {
            Passed++;
            return;
        }
        Failed++;
        Console.WriteLine($"FAIL: {name}\n  期望: {expected}\n  实际: {actual}");
    }

    public static void SeqEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual, string name)
    {
        var e = expected.ToList();
        var a = actual.ToList();
        if (e.Count == a.Count && e.Zip(a).All(p => EqualityComparer<T>.Default.Equals(p.First, p.Second)))
        {
            Passed++;
            return;
        }
        Failed++;
        Console.WriteLine($"FAIL: {name}\n  期望: [{string.Join(", ", e)}]\n  实际: [{string.Join(", ", a)}]");
    }

    public static void Throws(ShiYing.Core.ShiYingErrorKind kind, Action action, string name)
    {
        try
        {
            action();
            Failed++;
            Console.WriteLine($"FAIL: {name}\n  期望抛出 {kind}，实际没有异常");
        }
        catch (ShiYing.Core.ShiYingException ex)
        {
            Equal(kind, ex.Kind, name);
        }
        catch (Exception ex)
        {
            Failed++;
            Console.WriteLine($"FAIL: {name}\n  期望抛出 {kind}，实际抛出 {ex.GetType().Name}: {ex.Message}");
        }
    }
}
