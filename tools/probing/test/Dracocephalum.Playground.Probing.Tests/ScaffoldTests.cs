using Shouldly;

namespace Dracocephalum.Playground.Probing.Tests;

public class ScaffoldTests
{
    [Fact]
    public void ComponentName_WhenRead_ShouldBeTheFolderName()
    {
        // Act
        var name = Scaffold.ComponentName;

        // Assert
        name.ShouldBe("probing");
    }
}
