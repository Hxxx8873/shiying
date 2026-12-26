using System.Text;

namespace ShiYing.Tests;

internal static class Program
{
    private static int Main()
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        Console.WriteLine("== 拾影 Windows 核心离线测试 ==");
        VectorTests.Run();
        LinkAndNamingTests.Run();
        VideoParsingTests.Run();
        QualityTests.Run();
        Console.WriteLine($"通过 {Check.Passed}，失败 {Check.Failed}");
        return Check.Failed == 0 ? 0 : 1;
    }
}
