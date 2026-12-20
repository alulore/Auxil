namespace Auxil.Tests.CodeGeneration.Samples;

public static class TryCatchSample
{
    public static void Run()
    {
        try
        {
            throw new System.InvalidOperationException();
        }
        catch (System.InvalidOperationException error)
        {
            System.Console.WriteLine(error);
        }
        catch
        {
            System.Console.WriteLine("fallback");
        }
        finally
        {
            System.GC.KeepAlive("cleanup");
        }
    }
}
