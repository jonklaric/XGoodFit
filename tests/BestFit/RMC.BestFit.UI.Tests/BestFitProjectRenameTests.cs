using System.IO;
using RMC.BestFit.UI.Tests.Elements;

namespace RMC.BestFit.UI.Tests;

/// <summary>
/// XGoodFit addition: the first save after a project is renamed renames its file. When that fails, the project keeps
/// its own file (XGoodFit fix). Upstream goes on with the file that has the new name.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class BestFitProjectRenameTests
{
    [STATestMethod]
    public void Save_KeepsTheProjectsOwnFile_WhenTheNewNameIsTaken()
    {
        using var scope = new SQLitePersistenceTestScope();
        var inputs = scope.Collections[1];
        inputs.Add(new UI.InputData("Flow", inputs));
        scope.Project.Save();
        string taken = Path.Combine(scope.DirectoryPath, "Taken.bestfit");
        File.WriteAllText(taken, "another project");

        scope.Project.Name = "Taken";
        Assert.ThrowsException<IOException>(scope.Project.Save);
        Assert.AreEqual(scope.FilePath, scope.Project.FullFileName);
        Assert.AreEqual("another project", File.ReadAllText(taken));

        File.Delete(taken);
        scope.Project.Save();
        Assert.AreEqual(taken, scope.Project.FullFileName);
        Assert.AreEqual("Flow", scope.Scalar($"SELECT Name FROM [{inputs.Name}]"), "with everything saved before");
    }
}
