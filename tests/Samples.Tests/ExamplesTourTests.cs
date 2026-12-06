using Examples;
using MicroEngine.Core;

namespace Samples.Tests;

/// <summary>The examples' tour script against the list of examples it walks.</summary>
[TestClass]
public sealed class ExamplesTourTests
{
    /// <summary>
    /// The tour moves down the list one entry at a time and leaves each example with one "press pause", so an example
    /// added to the list without its block makes every later capture show the example before the one its name says.
    /// </summary>
    [TestMethod]
    public void TheTourOpensEveryExampleOfTheList()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "scripts", "examples-tour.script"));
        int visits = lines.Count(line => line.TrimEnd().EndsWith(" press pause", StringComparison.Ordinal));
        Assert.AreEqual(ExamplesGame.All.Length, visits,
            "samples/Examples/scripts/tour.script needs one block (open, capture, press pause) per entry of ExamplesGame.All, in the list's order.");
    }

    /// <summary>Plays the tour up to the saving example's capture on the CPU reference rasterizer; each capture's bytes, by name.</summary>
    private static Dictionary<string, byte[]> PlayToTheSavingExample()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "scripts", "examples-tour.script"));
        int saving = Array.FindIndex(lines, line => line.EndsWith(" capture 08-saving.png", StringComparison.Ordinal));
        Assert.IsGreaterThanOrEqualTo(0, saving, "the tour captures 08-saving.png");
        long end = long.Parse(lines[saving].Split(' ')[0]) + 1;
        var directory = Directory.CreateTempSubdirectory("examples-tour-");
        try
        {
            var game = new ExamplesGame();
            var platform = HeadlessPlatform.For(game.Settings, rasterize: true);
            var script = InputScript.Parse(string.Join('\n', lines[..(saving + 1)])).QuitAfter(end);
            var result = GameRunner.Run(game, platform, new RunOptions { Script = script, CaptureDirectory = directory.FullName });
            Assert.IsNull(result.Error, result.Error?.ToString());
            return result.Captures.ToDictionary(path => Path.GetFileName(path), File.ReadAllBytes);
        }
        finally { directory.Delete(recursive: true); }
    }

    /// <summary>
    /// The saving example draws what its slot holds and where the slot lives. A scripted run keeps its saves in a store
    /// of its own, empty at the start, so the second run of the tour does not find the first one's save (two coins,
    /// two rooms and the player's save folder on screen, as the tour showed when it used that folder).
    /// </summary>
    [TestMethod]
    public void Two_runs_of_the_tour_capture_the_same_saving_example()
    {
        var first = PlayToTheSavingExample();
        var second = PlayToTheSavingExample();
        Assert.IsTrue(first.ContainsKey("08-saving.png"), string.Join(", ", first.Keys));
        CollectionAssert.AreEquivalent(first.Keys.ToArray(), second.Keys.ToArray());
        foreach (var (name, bytes) in first)
            CollectionAssert.AreEqual(bytes, second[name], $"{name} differs between two scripted runs");
    }
}
